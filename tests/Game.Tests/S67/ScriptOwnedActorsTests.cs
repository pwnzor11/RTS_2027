// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using System.Reflection;
using Rts.Game.Host;
using Rts.Game.Sandbox;
using Rts.Game.Tests.Saves;
using Rts.Scripting;
using Rts.Sim;
using Rts.Sim.Core;

namespace Rts.Game.Tests.S67;

/// <summary>S67 (D-419): what a mission script places or tags is the script's. The computer player (on, as in the game) never sells a script
/// building, never orders a script unit, never sells a superweapon; a neutral player's scrapers do not start harvesting by themselves.
/// Each test plays the mission with an idle human and checks the set piece the playtest report found undone (PT-2, 3, 11, 12, 14, 15, 17, 18).</summary>
public sealed class ScriptOwnedActorsTests
{
    private sealed class Run : IDisposable
    {
        private readonly SaveTestSupport _t = new();
        public readonly MissionGame Game;
        public readonly SimHost Host;
        public Simulation Sim => Game.Sim;
        public Run(string id, int tier)
        {
            Game = MissionGame.CreateStarted(_t.RulesDir, id, tier, Array.Empty<string>(), null);
            Host = new SimHost(Game.Sim) { Ai = Game.Ai };
        }
        public void Step(int ticks) { for (int i = 0; i < ticks && !Game.IsOver; i += 10) Host.StepTicks(Math.Min(10, ticks - i)); }
        public void Dispose() => _t.Dispose();

        public List<KeyValuePair<string, ActorRef>> Tags() =>
            new((List<KeyValuePair<string, ActorRef>>)typeof(MissionHost).GetField("_tags", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(Game.Host)!);

        public ActorRef Tag(string tag) => Tags().First(k => k.Key == tag).Value;

        public bool Alive(ActorRef r) => Sim.TryResolve(r) && HealthOf(r) > 0;
        public int HealthOf(ActorRef r) => r.Kind switch { ActorKind.Vehicle => Sim.Units.Health[r.Id.Index], ActorKind.Infantry => Sim.Infantry.Health[r.Id.Index], _ => Sim.Buildings.Health[r.Id.Index] };
        public byte OwnerOf(ActorRef r) => r.Kind switch { ActorKind.Vehicle => Sim.Units.Player[r.Id.Index], ActorKind.Infantry => Sim.Infantry.Player[r.Id.Index], _ => Sim.Buildings.Player[r.Id.Index] };
        public CellCoord CellOf(ActorRef r) => r.Kind switch { ActorKind.Vehicle => Sim.Units.Position[r.Id.Index].ToCell(), ActorKind.Infantry => Sim.Infantry.Position[r.Id.Index].ToCell(), _ => Sim.Buildings.Cell[r.Id.Index] };
        public string TypeOf(ActorRef r) => r.Kind switch { ActorKind.Vehicle => Sim.Setup.Rules.Vehicles[Sim.Units.TypeIndex[r.Id.Index]].Id, ActorKind.Infantry => Sim.Setup.Rules.Infantry[Sim.Infantry.TypeIndex[r.Id.Index]].Id, _ => Sim.Setup.Rules.Buildings[Sim.Buildings.TypeIndex[r.Id.Index]].Id };

        /// <summary>Script-placed mobile actors of a player, with where they stand now.</summary>
        public List<(string Tag, ActorRef R, CellCoord Cell)> Mobile(byte player) =>
            Tags().Where(k => k.Value.Kind != ActorKind.Building && Alive(k.Value) && OwnerOf(k.Value) == player).Select(k => (k.Key, k.Value, CellOf(k.Value))).ToList();
    }

    private static int Dist(CellCoord a, CellCoord b) => Math.Max(Math.Abs(a.X - b.X), Math.Abs(a.Y - b.Y));

    [Fact]
    public void Auth04_idle_at_tier_2_is_not_won_by_the_AI_selling_the_Sunrise_Device()   // PT-2
    {
        using var r = new Run("auth_04", 2);
        r.Step(8200);   // the old code was "won" at tick 7883
        Assert.False(r.Game.LocalWon, "an idle player must not win auth_04");
        Assert.True(r.Alive(r.Tag("device")), "the Directorate must not sell the Sunrise Device");
    }

    [Fact]
    public void Dir02_idle_keeps_the_road_posts_and_the_depot_for_five_minutes()   // PT-11
    {
        using var r = new Run("dir_02", 2);
        r.Step(6000);
        foreach (string t in new[] { "post_n", "post_w", "post_e", "depot_silo" })
            Assert.True(r.Alive(r.Tag(t)), t + " must still stand at 5:00 (the old AI sold them near 3:00)");
    }

    [Fact]
    public void Dir02_convoy_escort_stays_on_its_road_and_does_not_go_to_the_enemy_base()   // PT-12
    {
        using var r = new Run("dir_02", 2);
        r.Step(900 + 20 * 60 * 2);   // convoy one leaves its edge at tick 900; two minutes later (convoy two comes at 2400)
        var jeeps = r.Mobile(1).Where(m => r.TypeOf(m.R) == "auth_jeep").ToList();
        Assert.NotEmpty(jeeps);
        foreach (var j in jeeps)
            Assert.True(Dist(j.Cell, new CellCoord(38, 14)) <= 12 || Dist(j.Cell, new CellCoord(57, 30)) <= 12 || j.Cell.Y <= 2 || j.Cell.X >= 61,
                $"{j.Tag} is at ({j.Cell.X},{j.Cell.Y}), away from its convoy road");
    }

    [Fact]
    public void Dir01_picket_stays_at_its_post_for_two_minutes()   // PT-14
    {
        using var r = new Run("dir_01", 2);
        r.Step(5);
        CellCoord a1 = r.CellOf(r.Tag("pk1")), a2 = r.CellOf(r.Tag("pk2"));
        r.Step(2400);
        Assert.True(r.Alive(r.Tag("pk1")) && r.Alive(r.Tag("pk2")));
        Assert.True(Dist(a1, r.CellOf(r.Tag("pk1"))) <= 6, "pk1 left the picket");
        Assert.True(Dist(a2, r.CellOf(r.Tag("pk2"))) <= 6, "pk2 left the picket");
    }

    [Fact]
    public void Dir05_script_placed_guards_stay_near_their_start_for_two_minutes()   // PT-14
    {
        using var r = new Run("dir_05", 3);
        r.Step(5);
        var start = r.Mobile(1).ToDictionary(m => m.Tag, m => m.Cell);
        Assert.NotEmpty(start);
        r.Step(2400);
        int checkedOne = 0;
        foreach (var m in r.Mobile(1))
        {
            if (!start.TryGetValue(m.Tag, out CellCoord s)) continue;
            checkedOne++;
            Assert.True(Dist(s, m.Cell) <= 8, $"{m.Tag} walked from ({s.X},{s.Y}) to ({m.Cell.X},{m.Cell.Y})");
        }
        Assert.True(checkedOne > 0);
    }

    [Fact]
    public void Exp06_north_road_columns_do_not_walk_back_into_the_battery()   // PT-15
    {
        using var r = new Run("exp_06", 2);
        r.Step(5);
        int ship = Rts.Sim.Rules.SimRules.IndexOf(r.Sim.Setup.Rules.Vehicles, "exp_command_ship", v => v.Id);
        for (int i = 1; i < r.Sim.Units.Capacity; i++)   // the player lands the fleet and then does nothing
            if (r.Sim.Units.Slots.IsIndexAlive(i) && r.Sim.Units.Player[i] == 0 && r.Sim.Units.TypeIndex[i] == ship)
                r.Host.Issue(new Command(0, 0, 0, CommandKind.Deploy, r.Sim.Units.Slots.IdOf(i), EntityId.None, new CellCoord(16, 48), (int)ActorKind.Vehicle, 0));
        r.Step(700);
        var before = r.Tags().Select(k => k.Key).ToHashSet();
        r.Step(3300 + 1500);   // the first column spawns 3300 ticks after the landing (tier 2) and walks to (22,42)
        var cols = r.Mobile(1).Where(m => !before.Contains(m.Tag)).ToList();
        Assert.True(cols.Count > 0, "no column at tick " + r.Sim.Tick + "; new tags: " + string.Join(",", r.Tags().Where(k => !before.Contains(k.Key)).Select(k => k.Key + ":" + r.Alive(k.Value) + "/" + r.OwnerOf(k.Value))));
        foreach (var c in cols)
            Assert.False(c.Cell.X >= 34 && c.Cell.X <= 43 && c.Cell.Y >= 41 && c.Cell.Y <= 47, $"{c.Tag} is parked in the battery at ({c.Cell.X},{c.Cell.Y})");
    }

    [Fact]
    public void Lb01_convoy_scrapers_wait_at_the_depot_until_the_script_sends_them()   // PT-17
    {
        using var r = new Run("lb_01", 2);
        r.Step(5);
        CellCoord s1 = r.CellOf(r.Tag("scraper1")), s2 = r.CellOf(r.Tag("scraper2"));
        r.Step(300);   // the old code drove them off after 3 seconds
        Assert.True(r.Alive(r.Tag("scraper1")) && r.Alive(r.Tag("scraper2")));
        Assert.True(Dist(s1, r.CellOf(r.Tag("scraper1"))) <= 2, "scraper1 drove off");
        Assert.True(Dist(s2, r.CellOf(r.Tag("scraper2"))) <= 2, "scraper2 drove off");
    }

    [Fact]
    public void Lb06_derailed_cars_stay_on_the_rails()   // PT-18
    {
        using var r = new Run("lb_06", 2);
        r.Step(5);
        var start = new Dictionary<string, CellCoord>();
        for (int i = 1; i <= 6; i++) start["car" + i] = r.CellOf(r.Tag("car" + i));
        r.Step(1200);
        foreach (var kv in start)
            Assert.True(r.Alive(r.Tag(kv.Key)) && Dist(kv.Value, r.CellOf(r.Tag(kv.Key))) <= 2, kv.Key + " drove off the rails");
    }

    [Fact]
    public void Tutorial_lesson_2_attacking_the_practice_plant_keeps_the_squad_alive()   // PT-3
    {
        using var r = new Run("tut_01", 1);
        r.Step(20);
        ActorRef[] squad = Squad(r);
        Assert.Equal(4, squad.Length);
        foreach (ActorRef u in squad) r.Host.Issue(new Command(0, 0, 0, CommandKind.Move, u.Id, EntityId.None, new CellCoord(12, 10), (int)u.Kind, 0));
        for (int i = 0; i < 200 && !Done(r, "move"); i++) r.Step(10);
        ActorRef plant = r.Tag("dummy");
        foreach (ActorRef u in Squad(r))
            r.Host.Issue(new Command(0, 0, 0, CommandKind.Attack, u.Id, plant.Id, r.CellOf(plant), (int)u.Kind | ((int)plant.Kind << 8), 0));
        r.Step(800);
        Assert.Equal(4, Squad(r).Length);   // the old code lost all four within 20 seconds
    }

    private static bool Done(Run r, string objective) => r.Game.Host.Objectives.First(o => o.Id == objective).Status.ToString() == "Completed";

    private static ActorRef[] Squad(Run r)
    {
        var l = new List<ActorRef>();
        for (int i = 1; i < r.Sim.Infantry.Capacity; i++)
            if (r.Sim.Infantry.Slots.IsIndexAlive(i) && r.Sim.Infantry.Player[i] == 0 && r.Sim.Infantry.Health[i] > 0)
                l.Add(new ActorRef(ActorKind.Infantry, r.Sim.Infantry.Slots.IdOf(i)));
        return l.ToArray();
    }
}
