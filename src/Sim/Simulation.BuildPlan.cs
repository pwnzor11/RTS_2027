// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Sim.Core;
using Rts.Sim.Directives;

namespace Rts.Sim;

// S56 A-09 (docs/design/23_llm_build_plan.md): the LLM build plan. The sim stores the latest pick per player and never acts on it.
public sealed partial class Simulation
{
    /// <summary>The "build_plan" part (S56 A-09).</summary>
    public BuildPlanState BuildPlans => _buildPlans;

    /// <summary>The build plan of <paramref name="player"/>, or <see cref="BuildPlan.None"/>.</summary>
    public BuildPlan BuildPlanOf(byte player) => _buildPlans.Of(player);

    /// <summary>CommandKind.BuildPlan: Arg = <see cref="BuildPlanCodec.Pack"/>. Dropped for a neutral slot, an unknown tempo, or when the player
    /// already has <see cref="BuildPlanCodec.MaxPicks"/> picks. Otherwise stores opener and tempo, IssuedTick = now, Picks + 1.</summary>
    private void ApplyBuildPlan(Command c)
    {
        if (c.Player >= Setup.PlayerCount || _players.IsNeutral(c.Player)) return;
        var (opener, tempo) = BuildPlanCodec.Unpack(c.Arg);
        if (!BuildPlanCodec.IsValid(tempo)) return;
        BuildPlan cur = _buildPlans.Of(c.Player);
        if (cur.Picks >= BuildPlanCodec.MaxPicks) return;
        _buildPlans.Store(c.Player, new BuildPlan((byte)opener, tempo, Tick, (byte)(cur.Picks + 1)));
    }
}
