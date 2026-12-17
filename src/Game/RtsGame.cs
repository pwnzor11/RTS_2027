// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Rts.Data;
using Rts.Game.Audio;
using Rts.Game.Controls;
using Rts.Game.Input;
using Rts.Game.Menu;
using Rts.Game.Render;
using Rts.Game.Screens;
using Rts.Game.Sprites;

namespace Rts.Game;

/// <summary>
/// The window shell: loads settings and shared content, collects input into an <see cref="InputFrame"/> each Update,
/// and hands update and draw to the <see cref="ScreenStack"/>. Everything the player sees lives in the screens
/// (main menu, skirmish setup, game, pause, game over).
/// </summary>
public sealed class RtsGame : Microsoft.Xna.Framework.Game
{
    private const string TankSheetFile = "tank_v2.sprite.toml";
    private static readonly Color BackgroundColour = new(0x14, 0x16, 0x11);

    private readonly GraphicsDeviceManager _graphics;
    private readonly string _dataDir;
    private readonly string _rulesDir;
    private readonly Settings _settings;
    private bool _mutedInBackground;
    private bool _screenshotRequested;
    private TimeSpan _titleResetAt = TimeSpan.MaxValue;
    private readonly bool _demo;
    private readonly bool _direct;
    private readonly bool _empty;
    private readonly ScreenStack _screens = new();
    private readonly FocusPause _focusPause = new();
    private readonly List<char> _typed = new();
    private SpriteBatch _spriteBatch = null!;
    private Texture2D _pixel = null!;
    private GameServices _services = null!;
    private KeyboardState _previousKeys;
    private KeyboardState _previousSeen;   // S56: last frame's keyboard as the game saw it (sticky Shift)
    private readonly StickyShift _stickyShift = new();
#if DEBUG
    private readonly Rts.Game.DevNotes.DevNoteHost _devNotes = new();   // S66-DEVCHAT: Debug builds only
#endif
    private readonly StickyCtrl _stickyCtrl = new();   // S57 modern X7 (follow-up)
    private bool _muteKey;   // S56: Alt+M has sound switched off (this run only)
    private MouseState _previousMouse;
    private int _framesCounted;
    private double _fpsWindowSeconds;
    private bool _sizeDirty;                  // U-07: a resized window that is not yet written to settings.toml
    private TimeSpan _sizeChangedAt;
    private TimeSpan _elapsed;
    private AudioDeviceWatch? _audioWatch;   // U-13 (S66): the no-sound-device notice and its retries

    /// <summary>
    /// Creates the window. With <paramref name="demo"/> it opens the fabricated demo source instead of the sim. With
    /// <paramref name="empty"/> the sandbox uses the legacy 3-tank setup. With <paramref name="direct"/> (or demo) it
    /// starts in the game and skips the main menu.
    /// </summary>
    public RtsGame(bool demo, bool empty, bool direct = false)
    {
        _demo = demo;
        _empty = empty;
        _direct = direct;
        _settings = Settings.Load();
        _graphics = new GraphicsDeviceManager(this)
        {
            PreferredBackBufferWidth = _settings.WindowWidth,
            PreferredBackBufferHeight = _settings.WindowHeight,
            SynchronizeWithVerticalRetrace = _settings.VSync,   // S47 cnc#41
            HardwareModeSwitch = DisplayPlan.HardwareModeSwitch,   // S18 GAMEREND-07: borderless, not a real mode switch
        };
        ApplyDisplayPlan(_settings);

        _rulesDir = RulesLocator.FindRulesDir(AppContext.BaseDirectory)
            ?? throw new InvalidOperationException($"data/rules not found above {AppContext.BaseDirectory}");
        _dataDir = Path.GetDirectoryName(_rulesDir)!;
        Rts.Game.Ui.DisplayNames.DataDir = _dataDir;
    }

    /// <inheritdoc />
    protected override void Initialize()
    {
        Window.Title = "40 Years After";
        Window.AllowUserResizing = true;
        IsMouseVisible = true;
        Window.TextInput += (_, e) => _typed.Add(e.Character);
        Window.ClientSizeChanged += (_, _) => RememberWindowSize();   // U-07: the size the player leaves the window at is kept
        Activated += (_, _) => _audioWatch?.FocusRegained();   // U-13 (S66): a focus change retries a missing sound device

        IsFixedTimeStep = true;
        TargetElapsedTime = TimeSpan.FromTicks(PlayChoices.FrameTicks(_settings.FrameRateLimit)); // 60 Hz draw unless Settings > Play options > Frame rate limit says otherwise

        _graphics.ApplyChanges();
        base.Initialize();
    }

    /// <inheritdoc />
    protected override void LoadContent()
    {
        // No content pipeline: shapes use one runtime-made white pixel; the vehicle sheet is read from data/sprites.
        _spriteBatch = new SpriteBatch(GraphicsDevice);
        _pixel = new Texture2D(GraphicsDevice, 1, 1);
        _pixel.SetData(new[] { Color.White });

        // Sprites by rules id from data/sprites (M2-17); fall back to the tank sheet for every vehicle if the library fails.
        SceneRenderer scene;
        SpriteLibrary? spriteLibrary = null;
        try
        {
            // S18 GAMEREND-02: a bad manifest or sheet is skipped and logged, the rest still load.
            SpriteLibrary library = SpriteLibrary.ScanTolerant(Path.Combine(_dataDir, "sprites"), Console.Error.WriteLine);
            library.LoadAll(GraphicsDevice, Console.Error.WriteLine);
            spriteLibrary = library;
            scene = new SceneRenderer(library);
        }
        catch (Exception ex) when (ex is IOException or InvalidDataException or FormatException or InvalidOperationException)
        {
            Console.Error.WriteLine($"sprite library failed, using the legacy tank sheet: {ex.Message}");
            scene = new SceneRenderer(SpriteSheet.Load(GraphicsDevice, Path.Combine(_dataDir, "sprites", "vehicles", TankSheetFile)));
        }
        IAudio audio = AudioBootstrap.Create(this, _dataDir, _settings, _screens);
        AudioSettings.Apply(audio, _settings);
        _audioWatch = new AudioDeviceWatch(audio is NullAudio, ProbeAudioDevice);   // U-13 (S66): no device at start shows the notice
        _services = new GameServices(GraphicsDevice, _pixel, scene, _rulesDir, audio, _settings, _screens, Exit)
        {
            LegacyEmptySandbox = _empty,
            Sprites = spriteLibrary,
            ApplyDisplay = ApplyDisplay,
            WindowActive = () => IsActive,
            ClientSize = () => new Point(Window.ClientBounds.Width, Window.ClientBounds.Height),
            AudioWatch = _audioWatch,
        };
        // The animated menu background (M3-16). It is optional: if it cannot be built the menus use a plain colour.
        try
        {
            _services.Background = new MenuBackground(GraphicsDevice, _pixel, spriteLibrary, _dataDir);
        }
        catch (Exception ex) when (ex is IOException or InvalidDataException or InvalidOperationException)
        {
            Console.Error.WriteLine($"menu background disabled: {ex.Message}");
        }

        _services.Updates.Start(_settings.CheckForUpdates, BuildInfo.Version);   // M10-23: once, in the background, never blocks
        if (_demo) _screens.Push(GameScreen.CreateDemo(_services));
        else if (_direct) _screens.Push(GameScreen.CreateSandbox(_services, _empty, null));
        else
        {
            _screens.Push(new MainMenuScreen(_services));
            FirstRunOffer.Show(_services, new SaveCatalog(SaveCatalog.DefaultRoot).Newest() is not null);   // QOL-13: once, for a new player
        }
    }

    // U-13 (S66): opening the sound device again. True when SoundEffect can use it; the game keeps its silent backend until a restart.
    private static bool ProbeAudioDevice()
    {
        try
        {
            _ = Microsoft.Xna.Framework.Audio.SoundEffect.MasterVolume;
            Console.Error.WriteLine("audio: sound device found on retry; restart the game to hear sound");
            return true;
        }
        catch (Exception e) when (e is Microsoft.Xna.Framework.Audio.NoAudioHardwareException or InvalidOperationException)
        {
            return false;
        }
    }

    // Settings > Full screen / Window size: apply to the live window.
    private void ApplyDisplay(Settings settings)
    {
        ApplyDisplayPlan(settings);
        _graphics.ApplyChanges();
    }

    // Fullscreen is borderless at the desktop size (the UI scale is then worked out for the real screen); windowed uses the saved size.
    private void ApplyDisplayPlan(Settings settings)
    {
        DisplayMode desktop = GraphicsAdapter.DefaultAdapter.CurrentDisplayMode;
        DisplayPlan plan = DisplayPlan.For(settings, desktop.Width, desktop.Height);
        _graphics.HardwareModeSwitch = DisplayPlan.HardwareModeSwitch;
        _graphics.IsFullScreen = plan.Fullscreen;
        _graphics.PreferredBackBufferWidth = plan.Width;
        _graphics.PreferredBackBufferHeight = plan.Height;
    }

    // U-07: a windowed resize is kept in the settings at once and written to settings.toml about a second after the last change
    // (a drag fires many events), and at exit.
    private void RememberWindowSize()
    {
        if (_services is null) return;
        Settings updated = WindowSizeRule.Remember(_services.Settings, _graphics.IsFullScreen, Window.ClientBounds.Width, Window.ClientBounds.Height);
        if (ReferenceEquals(updated, _services.Settings)) return;
        _services.Settings = updated;
        _sizeDirty = true;
        _sizeChangedAt = _elapsed;
    }

    private void SaveWindowSize()
    {
        if (_services is null || !_sizeDirty) return;
        _services.Settings.Save();
        _sizeDirty = false;
    }

    /// <inheritdoc />
    protected override void Update(GameTime gameTime)
    {
        _elapsed = gameTime.TotalGameTime;
        if (_elapsed >= _titleResetAt)
        {
            Window.Title = "40 Years After";
            _titleResetAt = TimeSpan.MaxValue;
        }

        if (_sizeDirty && _elapsed - _sizeChangedAt >= TimeSpan.FromSeconds(1)) SaveWindowSize();
        _audioWatch?.Update((float)gameTime.ElapsedGameTime.TotalSeconds, !_screens.Screens.Any(s => s is GameScreen));   // U-13 (S66): menus retry every 30 s

        KeyboardState keys = Keyboard.GetState();
        MouseState mouse = Mouse.GetState();
        KeyboardState seen = keys;   // S56 modern X7: sticky Shift adds a held Shift to what the game sees
        if (_services?.Settings.StickyShift == true) seen = _stickyShift.Apply(keys, _previousKeys, mouse, _previousMouse);
        else if (_stickyShift.Latched) _stickyShift.Reset();
        if (_services?.Settings.StickyCtrl == true) seen = _stickyCtrl.Apply(keys, _previousKeys, mouse, _previousMouse, seen);   // S57 modern X7 (follow-up)
        else if (_stickyCtrl.Latched) _stickyCtrl.Reset();
        var input = new InputFrame(seen, _previousSeen, mouse, _previousMouse, _typed);
        _previousSeen = seen;
        _typed.Clear();

        if (input.ConsumePressed(GameAction.ToggleFullscreen) && _services is not null)   // S47: Alt + Enter, as in most Windows games
        {
            _services.Settings = _services.Settings with { Fullscreen = !_services.Settings.Fullscreen };
            ApplyDisplay(_services.Settings);
            _services.Settings.Save();
        }

        if (input.ConsumePressed(GameAction.MuteSound))   // S56: Alt + M
        {
            _muteKey = !_muteKey;
            Window.Title = _muteKey ? "40 Years After - sound off (Alt+M)" : "40 Years After - sound on";
            _titleResetAt = _elapsed + TimeSpan.FromSeconds(3);
        }

        int volumeStep = input.ConsumePressed(GameAction.VolumeUp) ? 1 : input.ConsumePressed(GameAction.VolumeDown) ? -1 : 0;   // S57 cnc#35 (follow-up): Alt + Page Up / Page Down
        if (volumeStep != 0 && _services is { } vs)
        {
            vs.Settings = vs.Settings with { MasterVolume = AudioSettings.StepMaster(vs.Settings.MasterVolume, volumeStep) };
            AudioSettings.Apply(vs.Audio, vs.Settings, _mutedInBackground);
            vs.Settings.Save();
            Window.Title = "40 Years After - volume " + vs.Settings.MasterVolume + "%";
            _titleResetAt = _elapsed + TimeSpan.FromSeconds(3);
        }

        if (input.ConsumePressed(GameAction.Screenshot)) _screenshotRequested = true;   // S47: taken at the end of this frame's draw
#if DEBUG
        _devNotes.Update(input, _screens, _services, NotifyTitle);   // S66-DEVCHAT: Ctrl+F1 (or Pause/Break, or Scroll Lock) opens the developer note window
#endif

        if (_services is { } svc)
        {
            bool mutedNow = AudioSettings.MutedNow(svc.Settings, IsActive, _muteKey);   // S47 cnc#35: Settings > Play options > Mute in background
            if (mutedNow != _mutedInBackground)
            {
                _mutedInBackground = mutedNow;
                AudioSettings.Apply(svc.Audio, svc.Settings, mutedNow);
            }

            long frameTicks = PlayChoices.FrameTicks(svc.Settings.FrameRateLimit);   // S57 cnc#41 (feel): Settings > Play options > Frame rate limit, at once
            if (TargetElapsedTime.Ticks != frameTicks) TargetElapsedTime = TimeSpan.FromTicks(frameTicks);

            if (svc.Settings.VSync != _graphics.SynchronizeWithVerticalRetrace)   // S47 cnc#41: Settings > Play options > VSync, at once
            {
                _graphics.SynchronizeWithVerticalRetrace = svc.Settings.VSync;
                _graphics.ApplyChanges();
            }

            _focusPause.Update(FocusPause.CountsAsActive(IsActive, svc.Settings), _screens);   // S19: a single-player game pauses while the window is in the background
        }
        else
        {
            _focusPause.Update(IsActive, _screens);
        }

        _screens.Update(input, gameTime);

        _previousKeys = keys;
        _previousMouse = mouse;
        base.Update(gameTime);
    }

    /// <inheritdoc />
    protected override void Draw(GameTime gameTime)
    {
        GraphicsDevice.Clear(BackgroundColour);

        _spriteBatch.Begin(samplerState: SamplerState.PointClamp);
        _screens.Draw(_spriteBatch);
        _spriteBatch.End();

        if (_screenshotRequested)   // S47 U-13: the frame is complete, save it and say so in the window title for a few seconds
        {
            _screenshotRequested = false;
            string? saved = Screenshots.Save(GraphicsDevice);
            Window.Title = saved is null ? "40 Years After - screenshot failed (see the log)" : "40 Years After - screenshot saved: " + Path.GetFileName(saved);
            _titleResetAt = _elapsed + TimeSpan.FromSeconds(4);
        }

#if DEBUG
        _devNotes.AfterDraw(GraphicsDevice, NotifyTitle);   // S66-DEVCHAT: the frame is complete and the note window is not on the stack yet
#endif

        _framesCounted++;
        _fpsWindowSeconds += gameTime.ElapsedGameTime.TotalSeconds;
        if (_fpsWindowSeconds >= 1.0)
        {
            _services.Fps = _framesCounted;
            _framesCounted = 0;
            _fpsWindowSeconds = 0;
        }

        base.Draw(gameTime);
    }

#if DEBUG
    // S66-DEVCHAT: a short result line in the window title, like the screenshot key.
    private void NotifyTitle(string text)
    {
        Window.Title = "40 Years After - " + text;
        _titleResetAt = _elapsed + TimeSpan.FromSeconds(4);
    }
#endif

    /// <inheritdoc />
    protected override void OnExiting(object sender, ExitingEventArgs args)
    {
        _screens.Clear(); // every screen gets its Exit; a running game saves its replay
        SaveWindowSize();
        if (_services?.Audio is IDisposable audio) audio.Dispose();   // V-06: releases the music track at shutdown
        base.OnExiting(sender, args);
    }
}
