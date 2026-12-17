// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Sim;
using Rts.Sim.Core;
using Rts.Sim.Rules;

namespace Rts.Scripting.Tests;

/// <summary>The pilot mission can be won by a simple scripted player, and lost by an idle one.</summary>
public sealed class PilotMissionTests
{
    private sealed class Bot
    {
        private readonly MissionSession _m;
        private ushort _seq;
        public Bot(MissionSession m) => _m = m;

        public void Send(CommandKind kind, EntityId subject, CellCoord cell, int arg, int arg2 = 0) =>
            _m.Sim.Step(new[] { new Command(_m.Sim.Tick, 0, _seq++, kind, subject, default, cell, arg, arg2) });

        public void Idle() => _m.Sim.Step(TestData.NoCommands);

        public void OrderAll(CommandKind kind, CellCoord cell)
        {
            Simulation s = _m.Sim;
            var cmds = new List<Command>();
            for (int i = 1; i < s.Units.Capacity; i++)
                if (s.Units.Slots.IsIndexAlive(i) && s.Units.Player[i] == 0) cmds.Add(new Command(s.Tick, 0, _seq++, kind, s.Units.Slots.IdOf(i), default, cell, (int)ActorKind.Vehicle));
            for (int i = 1; i < s.Infantry.Capacity; i++)
                if (s.Infantry.Slots.IsIndexAlive(i) && s.Infantry.Player[i] == 0) cmds.Add(new Command(s.Tick, 0, _seq++, kind, s.Infantry.Slots.IdOf(i), default, cell, (int)ActorKind.Infantry));
            s.Step(cmds);
        }
    }

    private static int OwnBuildings(Simulation sim)
    {
        int n = 0;
        for (int i = 1; i < sim.Buildings.Capacity; i++)
            if (sim.Buildings.Slots.IsIndexAlive(i) && sim.Buildings.Player[i] == 0) n++;
        return n;
    }

    [Fact]
    public void Idle_player_runs_without_script_errors_and_does_not_win()
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, "auth_01");
        TestData.Run(m.Sim, 6000);
        Assert.Empty(m.Host.Errors);
        Assert.NotEqual(MissionOutcome.Won, m.Host.Outcome);
        Assert.Equal(2, m.Host.VisibleObjectives.Count());
        Assert.Equal(3, m.Host.Objectives.Count);   // plus the hidden "surveyors" secondary
    }

    [Fact]
    public void Starting_tech_is_restricted_to_the_mission_list()
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, "auth_01");
        Assert.Equal(3500, m.Sim.Players.Cash[0]);
        var rules = m.Sim.Setup.Rules;
        int tank = SimRules.IndexOf(rules.Vehicles, "auth_tank", v => v.Id);
        int turret = SimRules.IndexOf(rules.Buildings, "auth_turret", b => b.Id);
        Assert.False(m.Sim.IsUnlocked(0, ProductionCategory.Vehicle, tank));
        Assert.False(m.Sim.IsUnlocked(0, ProductionCategory.Defence, turret));
    }

    [Theory]
    [InlineData(3)]
    public void A_simple_player_can_win(int tier)
    {
        (MissionSession m, string diag) = Play(tier);
        Simulation sim = m.Sim;
        Assert.True(m.Host.Errors.Count == 0, diag);
        Assert.True(m.Host.Outcome == MissionOutcome.Won, diag);
        Assert.True(sim.GameOver);
        Assert.True(sim.Tick < 14000, diag);
        Assert.Equal(0, sim.WinningTeam);
        Assert.All(m.Host.Objectives.Where(o => o.Primary), o => Assert.Equal(ObjectiveStatus.Completed, o.Status));
    }

    // S21 (D-217, Q-71 (a)): with ash on the tier-5 bot wins auth_01; MIS-03's loss rule stays in the script (losing both scrapers loses).
    [Fact]
    public void A_simple_player_wins_at_tier_5()
    {
        (MissionSession m, string diag) = Play(5);
        Assert.True(m.Host.Errors.Count == 0, diag);
        Assert.True(m.Host.Outcome == MissionOutcome.Won, diag);
    }

    /// <summary>PT-34: at tiers 4-5 the raiders can stop the scrapers without a fight. With no armed unit left, the survey is lost, not stuck.</summary>
    [Fact]
    public void With_no_armed_unit_left_the_survey_ends_once_the_raiders_arrive()
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, "auth_01");
        m.Host.SetDifficulty(5);
        var bot = new Bot(m);
        Simulation sim = m.Sim;
        var site = new CellCoord(56, 6);
        for (int guard = 0; guard < 9000 && !m.Host.Objectives.Any(o => o.Id == "hold"); guard++)
        {
            if (guard % 100 == 0) bot.OrderAll(CommandKind.AttackMove, site);
            bot.Idle();
        }
        Assert.Contains(m.Host.Objectives, o => o.Id == "hold");

        var rules = sim.Setup.Rules;
        int jeep = SimRules.IndexOf(rules.Vehicles, "auth_jeep", v => v.Id);
        for (int i = 1; i < sim.Infantry.Capacity; i++)
            if (sim.Infantry.Slots.IsIndexAlive(i) && sim.Infantry.Player[i] == 0) sim.Infantry.Health[i] = 0;
        for (int i = 1; i < sim.Units.Capacity; i++)
            if (sim.Units.Slots.IsIndexAlive(i) && sim.Units.Player[i] == 0 && sim.Units.TypeIndex[i] == jeep) sim.Units.Health[i] = 0;
        for (int guard = 0; guard < 6000 && m.Host.Outcome == MissionOutcome.None; guard++) bot.Idle();

        Assert.Empty(m.Host.Errors);
        Assert.Equal(MissionOutcome.Lost, m.Host.Outcome);
    }

    private static (MissionSession M, string Diag) Play(int tier)
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, "auth_01");
        m.Host.SetDifficulty(tier);
        var bot = new Bot(m);
        Simulation sim = m.Sim;
        var rules = sim.Setup.Rules;
        int power = SimRules.IndexOf(rules.Buildings, "auth_power", b => b.Id);
        int refinery = SimRules.IndexOf(rules.Buildings, "auth_refinery", b => b.Id);
        var site = new CellCoord(56, 6);
        bot.OrderAll(CommandKind.AttackMove, site);
        int queuedPower = -1, queuedRefinery = -1;
        for (int guard = 0; guard < 14000 && !sim.GameOver && m.Host.Outcome == MissionOutcome.None; guard++)
        {
            bool build = m.Host.Objectives.Any(o => o.Id == "refinery");
            if (build && queuedPower < 0) { bot.Send(CommandKind.Build, default, default, (int)ProductionCategory.Structure, power); queuedPower = sim.Tick; continue; }
            if (build && sim.Tick % 20 == 0 && queuedPower >= 0 && OwnBuildings(sim) < 2)
            {
                bot.Send(CommandKind.Place, default, new CellCoord(27, 25), power);
                continue;
            }

            if (build && OwnBuildings(sim) >= 2 && queuedRefinery < 0) { bot.Send(CommandKind.Build, default, default, (int)ProductionCategory.Structure, refinery); queuedRefinery = sim.Tick; continue; }
            if (build && queuedRefinery >= 0 && sim.Tick % 20 == 0) { bot.Send(CommandKind.Place, default, new CellCoord(23, 29), refinery); continue; }
            if (guard % 100 == 0 && !build) { bot.OrderAll(CommandKind.AttackMove, site); continue; }
            bot.Idle();
        }

        string diag = $"tick {sim.Tick} objectives [{string.Join("; ", m.Host.Objectives.Select(o => o.Id + "=" + o.Status))}] units {sim.Units.Slots.Count} inf {sim.Infantry.Slots.Count} bld {sim.Buildings.Slots.Count} msgs [{string.Join(" | ", m.Host.Messages.Select(x => x.Tick + ":" + x.Text))}] errors [{string.Join("; ", m.Host.Errors)}] cash {sim.Players.Cash[0]}";
        return (m, diag);
    }
}
