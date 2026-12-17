// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Rts.Game.Input;

namespace Rts.Game.DevNotes;

/// <summary>What the player asked for in one frame of the note window.</summary>
public enum DevNoteAction
{
    /// <summary>Nothing: keep typing.</summary>
    None,

    /// <summary>Save the note and close.</summary>
    Send,

    /// <summary>Close without saving.</summary>
    Cancel,
}

/// <summary>
/// S66-DEVCHAT: the input rules of the note window, without any drawing. Every frame it takes the typed text, Backspace (with key repeat),
/// Enter and Esc and the two buttons, and then consumes the whole keyboard, the text and every mouse button and the wheel, so nothing below
/// (the game, the pause menu on Esc) reacts while the window is open.
/// </summary>
public sealed class DevNoteController
{
    private readonly KeyRepeat _backspace = new();
    private bool _first = true;

    /// <summary>The note being typed.</summary>
    public DevNoteText Note { get; } = new();

    /// <summary>
    /// Handles one frame. <paramref name="send"/> and <paramref name="cancel"/> are the buttons' areas in window pixels. The text of the very first
    /// frame is dropped, so a character that came with the key that opened the window cannot land in the note.
    /// </summary>
    public DevNoteAction Step(InputFrame input, Rectangle send, Rectangle cancel)
    {
        DevNoteAction action = DevNoteAction.None;
        bool first = _first;
        _first = false;
        if (!first)
        {
            if (input.Pressed(Keys.Escape)) action = DevNoteAction.Cancel;
            else if (input.Pressed(Keys.Enter)) action = DevNoteAction.Send;
            else if (input.LeftPressed && send.Contains(input.MousePosition)) action = DevNoteAction.Send;
            else if (input.LeftPressed && cancel.Contains(input.MousePosition)) action = DevNoteAction.Cancel;

            if (action == DevNoteAction.None)
            {
                Note.Append(input.Text);
                if (_backspace.Step(input.IsDown(Keys.Back))) Note.Backspace();
            }
        }

        input.ConsumeText();
        input.ConsumeKeyboard();
        input.ConsumeMouse();
        return action;
    }
}
