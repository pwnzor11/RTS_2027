// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Scripting;
using Xunit;

namespace Rts.Scripting.Tests;

/// <summary>
/// S67 (D-425): every campaign mission's radio lines are voiced. Replaces the older "text only" check: each line that names
/// a voice must point at a file that exists under data/audio, at least one line must be voiced, and no text carries a
/// stage direction in square brackets.
/// </summary>
internal static class VoiceLineAsserts
{
    public static void VoicedWithFiles(IReadOnlyCollection<MissionDialogue> lines)
    {
        Assert.NotEmpty(lines);
        Assert.Contains(lines, d => !string.IsNullOrEmpty(d.Voice));
        string audio = Path.Combine(TestData.DataDir, "audio");
        foreach (MissionDialogue d in lines)
        {
            Assert.DoesNotContain("[", d.Text);
            if (!string.IsNullOrEmpty(d.Voice))
                Assert.True(File.Exists(Path.Combine(audio, d.Voice)), $"{d.Key}: missing voice file {d.Voice}");
        }
    }
}
