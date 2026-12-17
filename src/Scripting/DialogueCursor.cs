// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
namespace Rts.Scripting;

/// <summary>
/// Which queued dialogue line is on screen (M8-05), decided once per sim tick by the host so that a saved game resumes the same line
/// (S67 PT-72). It reads only the queue and the tick, so it is deterministic and part of the saved mission state. The current line ends
/// when its time is up or when the queue no longer holds it (the queue overflowed). The oldest line not yet shown then starts.
/// </summary>
public sealed class DialogueCursor
{
    /// <summary>How long a line stays on screen, in sim ticks (6 seconds at 20 ticks per second).</summary>
    public const int ShowTicks = 120;

    /// <summary>Sequence number after the last line that started (lines with a lower number are never started again).</summary>
    public int NextSeq { get; private set; }

    /// <summary>Sequence number of the line on screen, or 0 when none is up.</summary>
    public int ShownSeq { get; private set; }

    /// <summary>Tick at which the line on screen ends.</summary>
    public int Until { get; private set; }

    /// <summary>True when the last <see cref="Advance"/> started a new line.</summary>
    public bool Started { get; private set; }

    /// <summary>Restores the saved cursor (used by the mission state loader).</summary>
    public void Restore(int nextSeq, int shownSeq, int until)
    {
        NextSeq = nextSeq;
        ShownSeq = shownSeq;
        Until = until;
        Started = false;
    }

    /// <summary>Moves the cursor on to tick <paramref name="tick"/>.</summary>
    public void Advance(IReadOnlyList<MissionDialogue> queue, int tick)
    {
        Started = false;
        if (ShownSeq != 0 && (tick >= Until || !Holds(queue, ShownSeq))) ShownSeq = 0;
        if (ShownSeq != 0) return;
        foreach (MissionDialogue line in queue)
        {
            if (line.Seq < NextSeq) continue;
            ShownSeq = line.Seq;
            Until = tick + ShowTicks;
            NextSeq = line.Seq + 1;
            Started = true;
            return;
        }
    }

    /// <summary>The line on screen, or null.</summary>
    public static MissionDialogue? CurrentOf(IReadOnlyList<MissionDialogue> queue, int shownSeq)
    {
        if (shownSeq == 0) return null;
        foreach (MissionDialogue line in queue) if (line.Seq == shownSeq) return line;
        return null;
    }

    private static bool Holds(IReadOnlyList<MissionDialogue> queue, int seq)
    {
        foreach (MissionDialogue line in queue) if (line.Seq == seq) return true;
        return false;
    }
}
