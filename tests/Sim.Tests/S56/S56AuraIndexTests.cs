// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Data;
using Rts.Sim.Core;
using Rts.Sim.Map;
using Rts.Sim.Rules;
using Rts.Sim.World;

namespace Rts.Sim.Tests.S56;

/// <summary>M-28 finish: the aura recompute reads candidates from the live spatial index. The game must not change: every state hash is
/// the same with the index on and off (off = the old walk over every slot).</summary>
public sealed class S56AuraIndexTests
{
    private static readonly string[] AuraVehicles = { "dir_agitprop", "lb_tow", "exp_repair_hover", "lb_mother_rig_packed" };
    private static readonly string[] AuraInfantry = { "dir_commissar", "lb_tinker" };

    private static readonly Lazy<SimRules> Shipped = new(() =>
    {
        string? dir = RulesLocator.FindRulesDir(AppContext.BaseDirectory);
        Assert.NotNull(dir);
        return RulesLoader.Load(dir!).Sim;
    });

    private static SimRules Rules() => Shipped.Value;

    private static Simulation NewSim(bool indexOn, int size, int extraPerPlayer, ulong seed, bool storm)
    {
        SimRules rules = Rules();
        int n = size * size;
        var map = new MapData("s56", "rust_belt", size, size, new ushort[n], new LandType[n], new byte[n], new OverlayKind[n], new byte[n],
            new[] { new CellCoord(5, 5), new CellCoord(size - 6, size - 6) });
        // p0 and p2 are allies (team 1); p1 and p3 stand alone.
        var sim = new Simulation(new SimSetup(seed, map, 4, rules, 0x556UL)
        {
            AllowDebug = true,
            Factions = new[] { Faction.Directorate, Faction.LeftBehind, Faction.Directorate, Faction.Expedition },
            Teams = new byte[] { 1, 2, 1, 3 },
            NoRebuildDefeat = true,
        }) { LiveIndexEnabled = indexOn };
        var rng = new SimRandom(seed);
        int V(string id) { int i = SimRules.IndexOf(rules.Vehicles, id, x => x.Id); Assert.True(i >= 0, id); return i; }
        int I(string id) { int i = SimRules.IndexOf(rules.Infantry!, id, x => x.Id); Assert.True(i >= 0, id); return i; }
        var groundVeh = new List<int>();
        for (int v = 0; v < rules.Vehicles.Count; v++)
            if (rules.Vehicles[v].Locomotion is Locomotion.Tracked or Locomotion.Wheeled) groundVeh.Add(v);
        var groundInf = new List<int>();
        for (int v = 0; v < rules.Infantry!.Count; v++) groundInf.Add(v);
        CellCoord Near(int cx, int cy, int spread) => new(Math.Clamp(cx + rng.Next(spread) - spread / 2, 2, size - 3), Math.Clamp(cy + rng.Next(spread) - spread / 2, 2, size - 3));
        for (byte p = 0; p < 4; p++)
        {
            int cx = p % 2 == 0 ? size / 3 : 2 * size / 3, cy = p < 2 ? size / 3 : 2 * size / 3;
            if (p == 2) { cx = size / 3 + 3; cy = size / 3 + 2; }   // the ally sits among player 0
            foreach (string id in AuraVehicles) for (int k = 0; k < 3; k++) sim.SpawnVehicle(p, V(id), Near(cx, cy, 14));
            foreach (string id in AuraInfantry) for (int k = 0; k < 3; k++) sim.SpawnInfantry(p, I(id), Near(cx, cy, 14), rng.Next(5));
            for (int k = 0; k < extraPerPlayer; k++)
            {
                sim.SpawnVehicle(p, groundVeh[rng.Next(groundVeh.Count)], Near(cx, cy, 20));
                sim.SpawnInfantry(p, groundInf[rng.Next(groundInf.Count)], Near(cx, cy, 20), rng.Next(5));
            }
        }
        if (storm)
        {
            sim.Effects.StormX[0] = size / 3; sim.Effects.StormY[0] = size / 3; sim.Effects.StormRadius[0] = 6;
            sim.Effects.StormTicks[0] = 100000; sim.Effects.StormOwner[0] = 3;   // an enemy storm over players 0 and 2
        }
        // wound a few so the repair auras have work to do
        for (int i = 1; i < sim.CapacityOf(ActorKind.Vehicle); i += 3) if (sim.IsLive(ActorKind.Vehicle, i)) sim.Units.Health[i] = Math.Max(1, sim.Units.Health[i] / 2);
        return sim;
    }

    private static List<Command> Orders(Simulation sim, int execTick, ulong seed)
    {
        var rng = new SimRandom(seed);
        var list = new List<Command>();
        ushort seq = 0;
        foreach (ActorKind kind in new[] { ActorKind.Vehicle, ActorKind.Infantry })
            for (int i = 1; i < sim.CapacityOf(kind); i++)
                if (sim.IsLive(kind, i) && rng.Next(3) != 0)
                {
                    byte p = sim.PlayerAt(kind, i);
                    var dest = new CellCoord(4 + rng.Next(sim.Setup.Map.Width - 8), 4 + rng.Next(sim.Setup.Map.Height - 8));
                    list.Add(new Command(execTick, p, seq++, rng.Next(2) == 0 ? CommandKind.Move : CommandKind.AttackMove, sim.IdAt(kind, i), EntityId.None, dest, (int)kind));
                }
        return list;
    }

    private static void RunBoth(Simulation on, Simulation off, int ticks, int orderEvery)
    {
        int checks = 0;
        for (int t = 0; t < ticks; t++)
        {
            var cmds = t % orderEvery == 3 ? Orders(on, on.Tick, (ulong)(1000 + t)) : new List<Command>();
            on.Step(cmds); off.Step(cmds);
            if (on.Tick % Simulation.AuraIntervalTicks == 0 || t == ticks - 1)
            {
                Assert.Equal(off.ComputeStateHash(), on.ComputeStateHash());
                checks++;
            }
        }
        Assert.True(checks >= ticks / Simulation.AuraIntervalTicks);
    }

    [Theory]
    [InlineData(1UL, false)]
    [InlineData(2UL, true)]
    public void CrowdedAuras_AreIdenticalWithAndWithoutTheIndex(ulong seed, bool storm)
    {
        Simulation on = NewSim(true, 64, 12, seed, storm), off = NewSim(false, 64, 12, seed, storm);
        Assert.Equal(off.ComputeStateHash(), on.ComputeStateHash());
        RunBoth(on, off, 600, 50);
        // the scenario really exercised the auras: some slot carries a non-default multiplier
        bool any = false;
        for (int i = 1; i < on.CapacityOf(ActorKind.Vehicle); i++) if (on.Effects.SpeedPermille(ActorKind.Vehicle, i) != 1000 || on.Effects.RofPermille(ActorKind.Vehicle, i) != 1000) any = true;
        for (int i = 1; i < on.CapacityOf(ActorKind.Infantry); i++) if (on.Effects.RofPermille(ActorKind.Infantry, i) != 1000 || on.Effects.SpeedPermille(ActorKind.Infantry, i) != 1000) any = true;
        Assert.True(any, "no aura was active; the scenario proves nothing");
    }

    [Fact]
    public void BigMap_FarApartSourcesAndEdges_AreIdentical()
    {
        Simulation on = NewSim(true, 128, 20, 5UL, true), off = NewSim(false, 128, 20, 5UL, true);
        RunBoth(on, off, 300, 40);
    }

    [Fact]
    public void ScriptedSkirmish_3000Ticks_IsIdenticalWithAndWithoutTheIndex()
    {   // No AI in Sim.Tests (AI.Tests owns it); this is the same crowd fought on a loop of attack-move orders, with deaths and a mid-game load.
        Simulation on = NewSim(true, 64, 25, 9UL, true), off = NewSim(false, 64, 25, 9UL, true);
        RunBoth(on, off, 3000, 150);
        var ms = new MemoryStream(); on.Save(ms); ms.Position = 0;
        Simulation loaded = Simulation.Load(ms, on.Setup);
        for (int t = 0; t < 200; t++)
        {
            on.Step(Array.Empty<Command>()); loaded.Step(Array.Empty<Command>());
            Assert.Equal(on.ComputeStateHash(), loaded.ComputeStateHash());
        }
    }
}
