// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Scripting;

namespace Rts.Game.Screens;

/// <summary>
/// Chooses the voice file for a dialogue line (M8-05). Which line is on screen and for how long is decided by the host
/// (<see cref="DialogueCursor"/>, S67 PT-72), so a saved game resumes the same line.
/// </summary>
public static class DialogueVoice
{
    /// <summary>
    /// The voice file to play for <paramref name="line"/>: its voice path when the line has one and <paramref name="exists"/> says the file is
    /// there; null otherwise, so the line shows as text only.
    /// </summary>
    public static string? VoiceToPlay(MissionDialogue line, Func<string, bool> exists) =>
        !string.IsNullOrEmpty(line.Voice) && exists(line.Voice) ? line.Voice : null;
}
