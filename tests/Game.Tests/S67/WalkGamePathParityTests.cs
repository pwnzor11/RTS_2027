// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.AI;
using Rts.Game.Host;
using Rts.Game.Sandbox;
using Rts.Game.Tests.Saves;
using Rts.Scripting;
using Rts.Sim;
using Rts.Sim.Core;
using Xunit.Abstractions;

namespace Rts.Game.Tests.S67;

/// <summary>
/// S67 parity guard: the session the campaign walks build (MissionSession.Create + SetDifficulty + MissionAi.CreateWithHooks, stepped with
/// Sim.Step as MissionBot does) and the one the game builds (MissionGame.CreateStarted, stepped by SimHost) must reach the same state, tick
/// for tick, from the same orders. Both orders land on the same tick here, so any difference is in how the session is built or stepped.
/// </summary>
public sealed class WalkGamePathParityTests
{
    private const int Ticks = 2400;
    private const int Period = 20;   // the walk's re-issue period (MissionBot.OrderAll + Idle(19)); the outcome depends on it, see NOTES in the commit

    private readonly ITestOutputHelper _out;
    public WalkGamePathParityTests(ITestOutputHelper output) => _out = output;

    private static List<Command> AttackMoveAll(Simulation s, int execTick)
    {
        var cmds = new List<Command>();
        for (int i = 1; i < s.Units.Capacity; i++)
            if (s.Units.Slots.IsIndexAlive(i) && s.Units.Player[i] == 0)
                cmds.Add(new Command(execTick, 0, 0, CommandKind.AttackMove, s.Units.Slots.IdOf(i), default, new CellCoord(27, 3), (int)ActorKind.Vehicle));
        for (int i = 1; i < s.Infantry.Capacity; i++)
            if (s.Infantry.Slots.IsIndexAlive(i) && s.Infantry.Player[i] == 0)
                cmds.Add(new Command(execTick, 0, 0, CommandKind.AttackMove, s.Infantry.Slots.IdOf(i), default, new CellCoord(27, 3), (int)ActorKind.Infantry));
        return cmds;
    }

    private static (int Count, long Hp) Mine(Simulation s)
    {
        int n = 0; long hp = 0;
        for (int i = 1; i < s.Infantry.Capacity; i++)
            if (s.Infantry.Slots.IsIndexAlive(i) && s.Infantry.Player[i] == 0) { n++; hp += s.Infantry.Health[i]; }
        for (int i = 1; i < s.Units.Capacity; i++)
            if (s.Units.Slots.IsIndexAlive(i) && s.Units.Player[i] == 0) { n++; hp += s.Units.Health[i]; }
        return (n, hp);
    }

    [Theory]
    [InlineData("drill_raid", 3, false)]
    [InlineData("drill_raid", 3, true)]
    public void The_walk_session_and_the_game_session_reach_the_same_state_tick_for_tick(string id, int tier, bool withAi)
    {
        using var t = new SaveTestSupport();
        string dataDir = Path.GetFullPath(Path.Combine(t.RulesDir, ".."));

        // Walk path: as AiWalkSupport.Start does.
        MissionSession walk = MissionSession.Create(dataDir, id);
        walk.Host.SetDifficulty(tier);
        AiDriver? walkAi = withAi ? MissionAi.CreateWithHooks(walk, t.RulesDir, tier, AiRegistry.RecruitId) : null;
        Simulation a = walk.Sim;
        var pendingA = new List<Command>();
        var scratch = new List<Command>();

        // Game path: as the campaign starts a mission, stepped by SimHost.
        MissionGame game = MissionGame.CreateStarted(t.RulesDir, id, tier, Array.Empty<string>(), null);
        var host = new SimHost(game.Sim) { Ai = withAi ? game.Ai : null };
        Simulation b = game.Sim;

        var ha = new List<(string Part, ulong Hash)>();
        var hb = new List<(string Part, ulong Hash)>();
        for (int tick = 0; tick < Ticks; tick++)
        {
            ulong fa = a.ComputeHashes(ha), fb = b.ComputeHashes(hb);
            if (fa != fb)
                Assert.Fail($"first difference at tick {tick}: part {Simulation.FirstDifferentPart(ha, hb)}; walk {Mine(a)} game {Mine(b)}");

            if (tick % Period == 0)
            {
                // SimHost runs a command one tick after it is issued; give the walk path the same exec tick.
                foreach (Command c in AttackMoveAll(a, a.Tick + SimHost.CommandDelayTicks)) pendingA.Add(c);
                foreach (Command c in AttackMoveAll(b, 0)) host.Issue(c);
            }

            if (walkAi is not null)
            {
                scratch.Clear();
                walkAi.Collect(a, scratch);
                pendingA.AddRange(scratch);
            }

            int ran = a.Tick;
            a.Step(pendingA);
            pendingA.RemoveAll(c => c.ExecTick <= ran);
            host.StepOnce();
        }

        Assert.Equal(a.ComputeStateHash(), b.ComputeStateHash());
        _out.WriteLine($"{id} tier {tier} ai {withAi}: identical for {Ticks} ticks, units {Mine(a)}");
    }
}
