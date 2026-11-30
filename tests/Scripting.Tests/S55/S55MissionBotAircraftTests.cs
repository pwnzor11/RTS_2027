// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Data;
using Rts.Sim;
using Rts.Sim.Core;
using Rts.Sim.Rules;

namespace Rts.Scripting.Tests.S55;

/// <summary>S55 C-12: MissionBot.Train sends aircraft to the Aircraft queue (they are vehicle entries with locomotion air), so a scripted player can train one per faction.</summary>
public sealed class S55MissionBotAircraftTests
{
    public static IEnumerable<object[]> Factions() => new[]
    {
        new object[] { "authority", "auth_airfield", "auth_interceptor", new[] { "auth_conyard", "auth_ration_hall", "auth_ration_hall", "auth_power", "auth_factory", "auth_engineering", "auth_airfield" } },
        new object[] { "directorate", "dir_mooring", "dir_dirigible", new[] { "dir_shaft", "dir_isotope_works", "dir_mooring" } },
        new object[] { "left_behind", "lb_rotor_pad", "lb_rotor", new[] { "lb_mother_rig", "lb_bench", "lb_rotor_pad" } },
        new object[] { "expedition", "exp_flight_deck", "exp_gyro", new[] { "exp_landing_depot", "exp_provision_store", "exp_provision_store", "exp_hover_yard", "exp_plotting_room", "exp_flight_deck" } },
    };

    [Theory]
    [MemberData(nameof(Factions))]
    public void Train_builds_an_aircraft_for_every_faction(string faction, string producer, string aircraft, string[] chain)
    {
        MissionDef real = MissionLoader.Load(MissionLoader.FolderOf(TestData.DataDir, "auth_01"));
        var def = new MissionDef
        {
            Id = "test", Title = "t", MapFile = real.MapFile, ScriptFile = "x.lua", BriefingFile = "x.md", Seed = 7,
            Players = new[]
            {
                new MissionPlayer(0, "a", "human", 0, 20000, null, faction),
                new MissionPlayer(1, "b", "ai", 1, 5000, null),
            },
            Zones = new[] { new KeyValuePair<string, MissionZone>("z", new MissionZone(10, 10, 14, 14)) },
            Actors = Array.Empty<MissionActor>(),
        };
        RuleSet rules = RulesLoader.Load(Path.Combine(TestData.DataDir, "rules"));
        var map = MapFile.Load(Path.Combine(TestData.DataDir, "maps", def.MapFile));
        var host = new MissionHost(def, "function OnInit() end");
        var sim = new Simulation(MissionSession.MakeSetup(def, map, rules, host));
        host.PlaceInitialActors(sim);

        SimRules r = sim.Setup.Rules;
        foreach (string id in chain)
        {
            int type = SimRules.IndexOf(r.Buildings, id, b => b.Id);
            Assert.True(type >= 0, id);
            bool placed = false;
            for (int y = 16; y < 60 && !placed; y += 4)
                for (int x = 16; x < 60 && !placed; x += 4)
                    placed = !sim.PlaceBuilding(0, type, new CellCoord(x, y)).IsNone;
            Assert.True(placed, "no room for " + id);
        }

        var bot = new MissionBot(sim, host);
        bot.Idle(2);
        Assert.Equal(0, bot.Count(aircraft));
        int ai = SimRules.IndexOf(r.Vehicles, aircraft, v => v.Id);
        QueueBlockReason before = sim.QueueBlockReason(0, ProductionCategory.Aircraft, ai);
        bot.Train(aircraft);
        Assert.True(sim.Production.QueueLength(0, ProductionCategory.Aircraft) == 1, $"queue empty; block reason before: {before}, unlocked {sim.IsUnlocked(0, ProductionCategory.Aircraft, ai)}, supply {sim.SupplyUsed(0)}/{sim.SupplyCap(0)}");   // it went to the Aircraft queue, not the Vehicle one
        Assert.True(bot.RunUntil(() => bot.Count(aircraft) >= 1, sim.Tick + 4000, 10), producer + " did not deliver " + aircraft);
    }
}
