// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Rts.Game.Input;
using Rts.Game.Menu;

namespace Rts.Game.Screens;

/// <summary>
/// S47 U-13: Settings > Play options. The on/off and step rows of the quality-of-life features (selection, sidebar, camera, sound in the
/// background, window). Changes apply at once and are saved when the screen closes.
/// </summary>
public sealed class PlaySettingsScreen : IScreen
{
    private readonly GameServices _s;
    private readonly MenuPanel _panel;
    private readonly string? _path;
    private Point _mouse;

    /// <summary>Creates the screen. <paramref name="settingsPath"/> overrides where settings are saved (tests); null = the default file.</summary>
    /// <param name="services">The game services.</param>
    /// <param name="settingsPath">Where settings are saved (tests); null = the default file.</param>
    /// <param name="more">S57: true for the second page, "More play options" (the wave-3 rows).</param>
    public PlaySettingsScreen(GameServices services, string? settingsPath = null, bool more = false)
    {
        _s = services;
        _path = settingsPath;
        var rows = new List<MenuItem>();
        if (!more) AddFirstPage(rows);
        else AddMorePage(rows);
        rows.Add(new MenuItem(() => "Back", Back));
        _panel = new MenuPanel(more ? "More play options" : "Play options", rows);
    }

    private void AddFirstPage(List<MenuItem> rows)
    {
        Toggle(rows, "Sidebar follows selection", s => s.SidebarFollowsSelection, (s, v) => s with { SidebarFollowsSelection = v });
        Toggle(rows, "Box select favours fighters", s => s.BoxSelectFightersFirst, (s, v) => s with { BoxSelectFightersFirst = v });   // S47 cnc#8
        Toggle(rows, "Mute sound in the background", s => s.MuteInBackground, (s, v) => s with { MuteInBackground = v });   // S47 cnc#35
        Toggle(rows, "Pause when the window loses focus", s => s.PauseOnFocusLoss, (s, v) => s with { PauseOnFocusLoss = v });   // S47 X8
        Toggle(rows, "VSync", s => s.VSync, (s, v) => s with { VSync = v });   // S47 cnc#41
        rows.Add(new MenuItem(() => $"Start zoom: {ZoomText(_s.Settings.StartZoomPercent)}", () => StepZoom(1), StepZoom,   // S47 cnc#42
            new MenuButton("<", () => StepZoom(-1)), new MenuButton(">", () => StepZoom(1))));
        Toggle(rows, "Ready marker on tabs", st => st.ReadyMarkers, (st, v) => st with { ReadyMarkers = v });   // S56 cnc#33
        Toggle(rows, "Classic mouse (left click orders)", st => st.ClassicMouse, (st, v) => st with { ClassicMouse = v });   // S56 cnc#43
        Toggle(rows, "Smooth camera jumps", st => st.SmoothCamera, (st, v) => st with { SmoothCamera = v });   // S56 modern C3
        Toggle(rows, "Sticky Shift (tap to hold)", st => st.StickyShift, (st, v) => st with { StickyShift = v });   // S56 modern X7
        Toggle(rows, "Range of hovered enemy defence", st => st.HoverEnemyRange, (st, v) => st with { HoverEnemyRange = v });   // S56 modern I1
        Toggle(rows, "Reverse wheel zoom", st => st.ReverseWheelZoom, (st, v) => st with { ReverseWheelZoom = v });   // S56
        Choice(rows, "Hover info delay", PlayChoices.HoverDelays, st => st.HoverDelayMs, (st, v) => st with { HoverDelayMs = v }, PlayChoices.HoverDelayText);   // S56 QOL-06
        Toggle(rows, "Show match clock", st => st.ShowMatchClock, (st, v) => st with { ShowMatchClock = v });   // S56
        Choice(rows, "Edge scroll band", PlayChoices.EdgeBands, st => st.EdgeScrollBand, (st, v) => st with { EdgeScrollBand = v }, PlayChoices.EdgeBandText);   // S56 cnc#41
        Choice(rows, "Double-click speed", PlayChoices.DoubleClickMs, st => st.DoubleClickMs, (st, v) => st with { DoubleClickMs = v }, PlayChoices.DoubleClickText);   // S56 cnc#42
        rows.Add(new MenuItem(() => "More play options...", () => _s.Screens.Push(new PlaySettingsScreen(_s, _path, true))));   // S57
    }

    // S57 U-13 wave 3: the settings rows of the third wave.
    private void AddMorePage(List<MenuItem> rows)
    {
        Choice(rows, "Frame rate limit", PlayChoices.FrameRates, st => st.FrameRateLimit, (st, v) => st with { FrameRateLimit = v }, PlayChoices.FrameRateText);   // S57 cnc#41
        Choice(rows, "Alert time on screen", PlayChoices.AlertTimes, st => st.AlertTimePercent, (st, v) => st with { AlertTimePercent = v }, PlayChoices.AlertTimeText);   // S57 cnc#34
        Toggle(rows, "Stalled marker on tabs", st => st.StalledMarkers, (st, v) => st with { StalledMarkers = v });   // S57 modern P7
        Toggle(rows, "Sticky Ctrl (tap to hold)", st => st.StickyCtrl, (st, v) => st with { StickyCtrl = v });   // S57 modern X7
        Toggle(rows, "Show all rally points", st => st.ShowAllRallies, (st, v) => st with { ShowAllRallies = v });   // S57 QOL-10
        Choice(rows, "Bank reminder", PlayChoices.BankReminders, st => st.BankReminderCredits, (st, v) => st with { BankReminderCredits = v }, PlayChoices.BankReminderText);   // S57 modern F3
        Choice(rows, "Camera glide speed", PlayChoices.GlideSpeeds, st => st.GlideSpeedPercent, (st, v) => st with { GlideSpeedPercent = v }, PlayChoices.GlideSpeedText);   // S57 modern C3
        Choice(rows, "Sidebar tooltip delay", PlayChoices.TipDelays, st => st.SidebarTipDelayMs, (st, v) => st with { SidebarTipDelayMs = v }, PlayChoices.TipDelayText);   // S57 QOL-06
        // S58 U-13 wave 4
        Choice(rows, "Shift scroll speed", PlayChoices.ShiftScrolls, st => st.ShiftScrollMultiplier, (st, v) => st with { ShiftScrollMultiplier = v }, PlayChoices.ShiftScrollText);   // S58 cnc#41
        Choice(rows, "Edge scroll delay", PlayChoices.EdgeDelays, st => st.EdgeScrollDelayMs, (st, v) => st with { EdgeScrollDelayMs = v }, PlayChoices.EdgeDelayText);   // S58 cnc#41
        Toggle(rows, "Group key centres the view", st => st.GroupRecallCentres, (st, v) => st with { GroupRecallCentres = v });   // S58 modern
        Toggle(rows, "Time left on cameos", st => st.ShowTimeLeft, (st, v) => st with { ShowTimeLeft = v });   // S58 modern
        Toggle(rows, "Jump to attacks", st => st.JumpToAttack, (st, v) => st with { JumpToAttack = v });   // S58 modern
        Choice(rows, "Alert lines", PlayChoices.AlertLineCounts, st => st.AlertLines, (st, v) => st with { AlertLines = v }, PlayChoices.AlertLinesText);   // S58 cnc#34
        Toggle(rows, "Kills line in the HUD", st => st.ShowKillLine, (st, v) => st with { ShowKillLine = v });   // S58 modern
        // S59 U-13 wave 5
        Toggle(rows, "Big sidebar cameos", st => st.BigCameos, (st, v) => st with { BigCameos = v });   // S59 cnc#41-style icon zoom
        Toggle(rows, "High-contrast HUD", st => st.HighContrastHud, (st, v) => st with { HighContrastHud = v });   // S59 modern
        Toggle(rows, "Easier-tier tip after a defeat", st => st.EasierTierTip, (st, v) => st with { EasierTierTip = v });   // S60 Q-s59-2: off by default
        // S66 U-13 wave 6
        ColourBlindRow(rows);
        Toggle(rows, "Hide the sidebar", st => st.HideSidebar, (st, v) => st with { HideSidebar = v });   // S66 U-13: the map takes the full width
        Toggle(rows, "Idle army button", st => st.IdleArmyButton, (st, v) => st with { IdleArmyButton = v });   // S66 U-13: off by default
    }

    // S66 U-13: "Health bar colours: Standard" or "Colour-blind" (the same flip as a toggle, with its own words).
    private void ColourBlindRow(List<MenuItem> rows)
    {
        void Flip()
        {
            _s.Settings = _s.Settings with { ColourBlindHealthBars = !_s.Settings.ColourBlindHealthBars };
            MenuSounds.Play(_s.Audio, MenuSounds.Move);
        }

        rows.Add(new MenuItem(() => $"Health bar colours: {(_s.Settings.ColourBlindHealthBars ? "Colour-blind" : "Standard")}", Flip, _ => Flip(), new MenuButton("Toggle", Flip)));
    }

    /// <summary>The row text of an on/off setting: "Name: On".</summary>
    public static string OnOff(string name, bool on) => $"{name}: {(on ? "On" : "Off")}";

    /// <summary>The start-zoom text: "Wide" (0.5), "Normal" (1) or "Close" (2).</summary>
    public static string ZoomText(int percent) => Settings.SnapStartZoom(percent) switch { 50 => "Wide (0.5)", 200 => "Close (2)", _ => "Normal (1)" };

    /// <summary>The settings with the start zoom stepped by <paramref name="direction"/> (wraps round the three levels).</summary>
    public static Settings StepStartZoom(Settings settings, int direction)
    {
        int at = 0;
        for (int i = 0; i < Settings.StartZooms.Count; i++) if (Settings.StartZooms[i] == Settings.SnapStartZoom(settings.StartZoomPercent)) at = i;
        int n = Settings.StartZooms.Count;
        return settings with { StartZoomPercent = Settings.StartZooms[((at + direction) % n + n) % n] };
    }

    private void StepZoom(int direction)
    {
        _s.Settings = StepStartZoom(_s.Settings, direction);
        MenuSounds.Play(_s.Audio, MenuSounds.Move);
    }

    private void Choice(List<MenuItem> rows, string name, IReadOnlyList<int> choices, Func<Settings, int> get, Func<Settings, int, Settings> set, Func<int, string> text)
    {
        void Step(int direction)
        {
            _s.Settings = set(_s.Settings, PlayChoices.Step(choices, get(_s.Settings), direction));
            MenuSounds.Play(_s.Audio, MenuSounds.Move);
        }

        rows.Add(new MenuItem(() => $"{name}: {text(get(_s.Settings))}", () => Step(1), Step,
            new MenuButton("<", () => Step(-1)), new MenuButton(">", () => Step(1))));
    }

    private void Toggle(List<MenuItem> rows, string name, Func<Settings, bool> get, Func<Settings, bool, Settings> set)
    {
        void Flip()
        {
            _s.Settings = set(_s.Settings, !get(_s.Settings));
            MenuSounds.Play(_s.Audio, MenuSounds.Move);
        }

        rows.Add(new MenuItem(() => OnOff(name, get(_s.Settings)), Flip, _ => Flip(), new MenuButton("Toggle", Flip)));
    }

    /// <inheritdoc />
    public bool BlocksUpdateBelow => true;

    /// <inheritdoc />
    public bool BlocksDrawBelow => true;

    /// <inheritdoc />
    public void Enter()
    {
    }

    /// <inheritdoc />
    public void Exit() => _s.Settings.Save(_path);

    /// <inheritdoc />
    public void Update(InputFrame input, GameTime t)
    {
        _mouse = input.MousePosition;
        if (input.ConsumePressed(Keys.Escape))
        {
            Back();
            return;
        }

        _panel.Update(input, _s.Viewport, _s.UiScale);
    }

    /// <inheritdoc />
    public void Draw(SpriteBatch sb)
    {
        Backdrop.FillOpaque(sb, _s);
        _panel.Draw(sb, _s.Pixel, _s.Viewport, _s.UiScale, _mouse);
    }

    private void Back() => _s.Screens.Pop();
}
