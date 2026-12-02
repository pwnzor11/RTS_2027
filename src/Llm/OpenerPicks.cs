// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Sim.Core;

namespace Rts.Llm;

/// <summary>S56 A-09: which plan pick is open to a commander right now.</summary>
public enum PlanOffer : byte { None = 0, First = 1, Repick = 2 }

/// <summary>
/// S56 A-09 (owner decisions s56): when a commander may pick its opener. The first pick is offered once, at the first call (tick 0).
/// One re-pick is offered once, at the first call after the first lost fight or at <see cref="RepickTick"/>, whichever comes first, and only
/// if the first plan command was sent. Shared by <see cref="Commander"/> and the random-opener control so both follow the same rule.
/// Game thread only.
/// </summary>
public sealed class OpenerPicks
{
    /// <summary>Minute 6 at 20 ticks per second.</summary>
    public const int RepickTick = 7200;

    private bool _firstOffered;
    private bool _repickOffered;

    /// <summary>Plan commands sent so far (at most <see cref="BuildPlanCodec.MaxPicks"/>).</summary>
    public int Sent { get; private set; }

    /// <summary>The offer for the call at <paramref name="tick"/>; it is spent by asking. <paramref name="history"/> must already hold this
    /// call's observation. <see cref="PlanOffer.None"/> when the faction has no openers (never ask).</summary>
    public PlanOffer Next(int tick, SummaryHistory history, bool hasOpeners)
    {
        if (!hasOpeners) return PlanOffer.None;
        if (!_firstOffered)
        {
            _firstOffered = true;
            return PlanOffer.First;
        }
        if (Sent == 1 && !_repickOffered && (tick >= RepickTick || LostFight(history)))
        {
            _repickOffered = true;
            return PlanOffer.Repick;
        }
        return PlanOffer.None;
    }

    /// <summary>Counts a plan command that was sent.</summary>
    public void Record() { if (Sent < BuildPlanCodec.MaxPicks) Sent++; }

    /// <summary>True when an observed interval lost ground with army units lost (the summary's "lost ground" signal).</summary>
    public static bool LostFight(SummaryHistory history)
    {
        foreach (SummaryHistory.FightInterval f in history.Fights)
            if (f.LostGround && f.OwnLost > 0) return true;
        return false;
    }
}
