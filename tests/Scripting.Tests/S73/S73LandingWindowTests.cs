// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Sim;
using Rts.Sim.Core;
using Rts.Sim.Rules;

namespace Rts.Scripting.Tests.S73;

/// <summary>S73 [M23-04]: in exp_01 and exp_06 the player cannot leave the Command Ship at sea. A 3 minute landing window shows from the
/// start; when it closes the ship sails to the mission's beach and deploys by itself, and the mission goes on.</summary>
public sealed class S73LandingWindowTests
{
    private const int Window = 3600, Grace = 1200;

    [Theory]
    [InlineData("exp_01", "e1", 86, 82)]
    [InlineData("exp_06", "e6", 16, 48)]
    public void A_player_who_does_nothing_is_landed_by_the_clock_and_the_waves_start(string id, string pre, int x, int y)
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, id);
        var bot = new MissionBot(m);
        bot.Idle(1);
        Assert.InRange(Left(m)!.Value, Window - 2, Window);
        Assert.Contains(m.Host.Timers, t => m.Host.Label(t.Text) == "Landing window");

        bot.Idle(1300 - m.Sim.Tick);
        Assert.Contains(m.Host.Dialogue, d => d.Key == pre + ".radio.remind");
        bot.Idle(2800 - m.Sim.Tick);
        Assert.Contains(m.Host.Dialogue, d => d.Key == pre + ".radio.last");
        Assert.False(bot.Done("landing"));

        Assert.True(bot.RunUntilObjective("landing", Window + Grace), bot.Diagnostics());
        Assert.True(m.Sim.Tick >= Window, bot.Diagnostics());
        CellCoord depot = ExpeditionMissionTestKit.BuildingCell(m.Sim, "exp_landing_depot");
        Assert.InRange(Math.Max(Math.Abs(depot.X - x), Math.Abs(depot.Y - y)), 0, 10);
        Assert.Null(Left(m));
        AssertWaveComes(m, bot, pre);
        Assert.Empty(m.Host.Errors);
        Assert.Empty(m.Def.Locale.Warnings);
    }

    [Theory]
    [InlineData("exp_01", "e1", 86, 82)]
    [InlineData("exp_06", "e6", 16, 48)]
    public void A_player_who_deploys_early_sees_no_clock_and_no_reminder(string id, string pre, int x, int y)
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, id);
        var bot = new MissionBot(m);
        bot.Send(CommandKind.Deploy, Ship(m.Sim)!.Value, new CellCoord(x, y), (int)ActorKind.Vehicle);
        Assert.True(bot.RunUntilObjective("landing", 600), bot.Diagnostics());
        Assert.Null(Left(m));
        var said = new List<string>();
        for (int i = 0; i < 40; i++)
        {
            bot.Idle(100);
            said.AddRange(m.Host.Dialogue.Select(d => d.Key));
        }

        Assert.DoesNotContain(said, k => k == pre + ".radio.remind" || k == pre + ".radio.last" || k == pre + ".radio.auto");
        Assert.Empty(m.Host.Errors);
    }

    [Theory]
    [InlineData("exp_01", 86, 82, 92, 60)]
    [InlineData("exp_06", 16, 48, 40, 60)]
    public void The_ship_lands_from_wherever_it_is_parked_even_while_the_player_keeps_ordering_it_away(string id, int x, int y, int parkX, int parkY)
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, id);
        var bot = new MissionBot(m);
        var park = new CellCoord(parkX, parkY);
        bot.Send(CommandKind.Move, Ship(m.Sim)!.Value, park, (int)ActorKind.Vehicle);
        bot.Idle(1500);
        CellCoord at = m.Sim.Units.Position[Ship(m.Sim)!.Value.Index].ToCell();
        Assert.True(Math.Max(Math.Abs(at.X - x), Math.Abs(at.Y - y)) > 8, $"the ship did not leave: ({at.X},{at.Y})");

        // After the window the script holds the ship: an order away every second does not keep it at sea.
        for (int i = 0; i < 6000 && !bot.Done("landing"); i++)
        {
            if (m.Sim.Tick > Window && m.Sim.Tick % 20 == 7 && Ship(m.Sim) is { } ship) bot.Send(CommandKind.Move, ship, park, (int)ActorKind.Vehicle);
            else bot.Idle();
        }

        Assert.True(bot.Done("landing"), bot.Diagnostics());
        Assert.True(m.Sim.Tick <= Window + Grace, bot.Diagnostics());
        Assert.Empty(m.Host.Errors);
    }

    [Fact]
    public void Own_units_all_over_the_beach_are_said_and_the_ship_lands_once_they_move()
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, "exp_01");
        Simulation s = m.Sim;
        int marine = SimRules.IndexOf(s.Setup.Rules.Infantry, "exp_marine", v => v.Id);
        var blockers = new List<EntityId>();
        for (int y = 70; y <= 94; y++)
            for (int x = 72; x <= 93; x++)
            {
                var c = new CellCoord(x, y);
                if (s.Setup.Map.Contains(c) && s.Setup.Rules.Terrain.Buildable(s.Map.LandAt(c))) blockers.Add(s.SpawnInfantry(0, marine, c));
            }

        var bot = new MissionBot(m);
        bot.Idle(Window + 100);
        Assert.False(bot.Done("landing"), bot.Diagnostics());
        Assert.Contains(m.Host.Messages, x => x.Text.Contains("blocked", StringComparison.Ordinal));
        foreach (EntityId b in blockers)
            if (!b.IsNone) s.Infantry.Health[b.Index] = 0;   // test-only: clear the beach
        Assert.True(bot.RunUntilObjective("landing", m.Sim.Tick + 400), bot.Diagnostics());
        Assert.Empty(m.Host.Errors);
    }

    private static void AssertWaveComes(MissionSession m, MissionBot bot, string pre)
    {
        Assert.True(bot.RunUntil(() => m.Host.Messages.Any(x => x.Text == m.Def.Locale.Resolve(pre + ".wave1")), m.Sim.Tick + 4000, every: 10), bot.Diagnostics());
    }

    private static int? Left(MissionSession m) => m.Host.Timers.Where(t => m.Host.Label(t.Text) == "Landing window")
        .Select(t => (int?)(t.EndTick - m.Sim.Tick)).SingleOrDefault();

    private static EntityId? Ship(Simulation s)
    {
        int t = SimRules.IndexOf(s.Setup.Rules.Vehicles, "exp_command_ship", v => v.Id);
        for (int i = 1; i < s.Units.Capacity; i++)
            if (s.Units.Slots.IsIndexAlive(i) && s.Units.Player[i] == 0 && s.Units.TypeIndex[i] == t) return s.Units.Slots.IdOf(i);
        return null;
    }
}
