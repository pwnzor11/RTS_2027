// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Rts.Game.Input;
using Rts.Game.Lan;
using Rts.Game.Screens;

namespace Rts.Game.DevNotes;

/// <summary>
/// S66-DEVCHAT: the window-level part of the developer note (Debug builds only). Key: Ctrl+F1, Pause/Break or Scroll Lock (the last two: neither is bound by the game;
/// Scroll Lock cannot be bound at all, Backquote is the game's "cycle subtype" key). The order of events is the same as the screenshot key's:
/// <list type="number">
/// <item>Update: the key is pressed; the context (scene, camera, selection) is read and a grab is requested.</item>
/// <item>Draw: the frame is finished, so <see cref="AfterDraw"/> reads the back buffer (the note window is not on the stack yet, so not in it).</item>
/// <item>The next Update: the note window is pushed over everything.</item>
/// </list>
/// </summary>
public sealed class DevNoteHost
{
    private DevNoteContext? _context;
    private bool _lan;
    private bool _grabRequested;
    private DevNoteCapture? _capture;

    /// <summary>True when <paramref name="key"/> opens the note window.</summary>
    public static bool IsDevKey(Keys key) => key is Keys.Pause or Keys.Scroll;

    /// <summary>Called once per Update after the input frame is built and before the screens are updated.</summary>
    public void Update(InputFrame input, ScreenStack screens, GameServices? services, Action<string> notify)
    {
        if (services is null) return;
        if (_capture is not null && _context is not null)
        {
            var window = new DevNoteScreen(services, _capture, _context, notify);
            screens.Push(_lan ? new LanCover(window) : window);
            _capture = null;
            _context = null;
            return;
        }

        if (_grabRequested) return;
        if (IsOpen(screens)) return;
        bool ctrl = input.Keyboard.IsKeyDown(Keys.LeftControl) || input.Keyboard.IsKeyDown(Keys.RightControl);
        bool pressed = input.ConsumePressed(Keys.Pause) | input.ConsumePressed(Keys.Scroll);   // both consumed on purpose
        if (ctrl && input.ConsumePressed(Keys.F1)) pressed = true;   // Ctrl+F1 for keyboards without Pause / Scroll Lock; consumed here, so the controls list (plain F1) does not open
        if (!pressed) return;
        (_context, _lan) = Describe(screens);
        _grabRequested = true;
    }

    /// <summary>Called at the end of Draw, after the screens are drawn and before the frame is presented.</summary>
    public void AfterDraw(GraphicsDevice device, Action<string> notify)
    {
        if (!_grabRequested) return;
        _grabRequested = false;
        _capture = DevNoteCapture.Grab(device);
        if (_capture is null)
        {
            _context = null;
            notify("dev note: the screenshot could not be taken (see the log)");
        }
    }

    private static bool IsOpen(ScreenStack screens) =>
        screens.Top is DevNoteScreen or LanCover { Inner: DevNoteScreen };

    // What the game knows now: the screen on top, and the topmost game screen (or replay viewer) under it.
    private static (DevNoteContext Context, bool Lan) Describe(ScreenStack screens)
    {
        IScreen? top = screens.Top;
        string name = top is LanCover cover ? "LanCover/" + cover.Inner.GetType().Name : top?.GetType().Name ?? "none";
        for (int i = screens.Screens.Count - 1; i >= 0; i--)
        {
            if (screens.Screens[i] is GameScreen game)
            {
                DevNoteContext fromGame = game.DescribeForDevNote();
                return (fromGame with { Screen = name }, game.IsLanMatch);
            }

            if (screens.Screens[i] is ReplayViewerScreen)
                return (new DevNoteContext(name, new DevNoteScene("replay"), null, Array.Empty<DevNoteUnit>(), null), false);
        }

        return (DevNoteContext.ForScreen(name), false);
    }
}
