// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Sim;
using Rts.Sim.Core;
using Rts.Sim.Rules;

namespace Rts.Scripting.Tests.S73;

/// <summary>S73 [M23-04b]: in exp_12 the landing window starts when the beach is clear; when it closes the Command Ship lands by itself.</summary>
public sealed class S73Exp12LandingTests
{
    private const int Window = 3600, Grace = 1200;

    [Fact]
    public void Once_the_beach_is_clear_a_player_who_does_nothing_is_landed_by_the_clock()
    {
        var (m, bot) = Cleared();
        int start = m.Sim.Tick;
        Assert.Contains(m.Host.Timers, t => t.Id == "landing" && m.Host.Label(t.Text) == "Landing window");
        bot.Idle(1300);
        Assert.Contains(m.Host.Dialogue, d => d.Key == "e12.radio.remind");
        bot.Idle(1500);
        Assert.Contains(m.Host.Dialogue, d => d.Key == "e12.radio.last");
        Assert.Equal(0, bot.Count("exp_landing_depot"));

        Assert.True(bot.RunUntil(() => bot.Count("exp_landing_depot") == 1, start + Window + Grace, every: 5), bot.Diagnostics());
        Assert.True(m.Sim.Tick >= start + Window - 20, bot.Diagnostics());
        CellCoord depot = ExpeditionMissionTestKit.BuildingCell(m.Sim, "exp_landing_depot");
        Assert.InRange(Math.Max(Math.Abs(depot.X - 49), Math.Abs(depot.Y - 89)), 0, 10);
        bot.Idle(40);
        Assert.DoesNotContain(m.Host.Timers, t => t.Id == "landing");
        Assert.Contains(m.Host.Messages, x => x.Text == m.Def.Locale.Resolve("e12.landed"));
        Assert.Empty(m.Host.Errors);
        Assert.Empty(m.Def.Locale.Warnings);
    }

    [Fact]
    public void A_player_who_deploys_early_sees_no_clock_and_no_reminder()
    {
        var (m, bot) = Cleared();
        Simulation s = m.Sim;
        EntityId ship = Ship(s);
        bot.Send(CommandKind.Move, ship, new CellCoord(49, 89), (int)ActorKind.Vehicle);
        for (int i = 0; i < 100 && bot.Count("exp_landing_depot") == 0; i++)
        {
            bot.Idle(20);
            if (s.Units.Slots.IsAlive(ship)) bot.Send(CommandKind.Deploy, ship, new CellCoord(49, 89), (int)ActorKind.Vehicle);
        }

        Assert.Equal(1, bot.Count("exp_landing_depot"));
        bot.Idle(40);
        Assert.DoesNotContain(m.Host.Timers, t => t.Id == "landing");
        var said = new List<string>();
        for (int i = 0; i < 40; i++)
        {
            bot.Idle(100);
            said.AddRange(m.Host.Dialogue.Select(d => d.Key));
        }

        Assert.DoesNotContain(said, k => k is "e12.radio.remind" or "e12.radio.last" or "e12.radio.auto");
        Assert.Empty(m.Host.Errors);
    }

    [Fact]
    public void A_fleet_that_never_clears_the_beach_gets_one_line_after_five_minutes_and_no_clock()
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, "exp_12");
        var bot = new MissionBot(m);
        string line = m.Def.Locale.Resolve("e12.waiting");
        bot.Idle(5900);
        Assert.DoesNotContain(m.Host.Messages, x => x.Text == line);
        bot.Idle(200);
        Assert.Single(m.Host.Messages, x => x.Text == line);
        bot.Idle(6200);
        Assert.True(m.Host.Messages.Count(x => x.Text == line) <= 1);
        Assert.DoesNotContain(m.Host.Timers, t => t.Id == "landing");
        Assert.Empty(m.Host.Errors);
    }

    // Guns and garrison removed by hand: the script completes both objectives and sends the landing craft.
    private static (MissionSession, MissionBot) Cleared()
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, "exp_12");
        var bot = new MissionBot(m);
        bot.Idle(5);
        Simulation s = m.Sim;
        for (int i = 1; i < s.Buildings.Capacity; i++)
            if (s.Buildings.Slots.IsIndexAlive(i) && s.Buildings.Player[i] == 1) s.Buildings.Health[i] = 0;   // test-only direct kill
        for (int i = 1; i < s.Infantry.Capacity; i++)
            if (s.Infantry.Slots.IsIndexAlive(i) && s.Infantry.Player[i] == 1) s.Infantry.Health[i] = 0;
        Assert.True(bot.RunUntilObjective("garrison", 400), bot.Diagnostics());
        return (m, bot);
    }

    private static EntityId Ship(Simulation s)
    {
        int t = SimRules.IndexOf(s.Setup.Rules.Vehicles, "exp_command_ship", v => v.Id);
        for (int i = 1; i < s.Units.Capacity; i++)
            if (s.Units.Slots.IsIndexAlive(i) && s.Units.Player[i] == 0 && s.Units.TypeIndex[i] == t) return s.Units.Slots.IdOf(i);
        throw new InvalidOperationException("no Command Ship");
    }
}
