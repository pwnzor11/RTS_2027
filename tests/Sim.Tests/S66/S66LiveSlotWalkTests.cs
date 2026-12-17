// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Data;
using Rts.Sim.Combat;
using Rts.Sim.Core;
using Rts.Sim.Map;
using Rts.Sim.Numerics;
using Rts.Sim.Pathing;
using Rts.Sim.Rules;
using Rts.Sim.World;

namespace Rts.Sim.Tests.S66;

/// <summary>
/// M-28 (s66): the live-slot walks (SlotArray.NextAlive) and the spawn-rebuild of the start-of-tick target index. These guard the
/// facts the speed-up relies on: NextAlive visits exactly the live slots in ascending order; a free slot's CombatEntry is all-default
/// and a free projectile has no target (so OnCombatActorRemoving and RunCombat may skip free slots); the index-on and index-off games
/// agree tick by tick with spawns, kills, building sales and a save/load in the middle.
/// </summary>
public class S66LiveSlotWalkTests
{
    [Theory]
    [InlineData(1UL, 2)]
    [InlineData(2UL, 64)]
    [InlineData(3UL, 65)]
    [InlineData(4UL, 513)]
    [InlineData(5UL, 4096)]
    public void NextAlive_VisitsExactlyTheLiveSlotsInAscendingOrder(ulong seed, int capacity)
    {
        var rng = new SimRandom(seed);
        var slots = new SlotArray(capacity);
        for (int round = 0; round < 60; round++)
        {
            int ops = 1 + rng.Next(Math.Max(1, capacity / 2));
            for (int n = 0; n < ops; n++)
            {
                if (rng.Next(3) != 0) slots.TryAllocate(out _);
                else
                {
                    int i = 1 + rng.Next(capacity - 1);
                    if (slots.IsIndexAlive(i)) slots.Free(slots.IdOf(i));
                }
            }
            var expected = new List<int>();
            for (int i = 1; i < capacity; i++) if (slots.IsIndexAlive(i)) expected.Add(i);
            var got = new List<int>();
            for (int i = slots.NextAlive(1); i < capacity; i = slots.NextAlive(i + 1)) got.Add(i);
            Assert.Equal(expected, got);
            Assert.Equal(expected, slots.AliveIndexes().ToList());
            // arbitrary start points, including 0, past the end and negative
            for (int q = 0; q < 20; q++)
            {
                int from = rng.Next(capacity + 70) - 3;
                int want = int.MaxValue;
                for (int i = Math.Max(1, from); i < capacity; i++) if (slots.IsIndexAlive(i)) { want = i; break; }
                Assert.Equal(want, slots.NextAlive(from));
            }
        }
    }

    [Fact]
    public void NextAlive_LoopMatchesTheCheckedLoop_WhenTheBodyFreesAndAllocates()
    {
        // The two loop shapes must agree even when the body changes the slot set (RunMissions spawns, RunCleanup frees).
        for (ulong seed = 1; seed <= 20; seed++)
        {
            var a = new SlotArray(300); var b = new SlotArray(300);
            var ra = new SimRandom(seed); var rb = new SimRandom(seed);
            for (int n = 0; n < 200; n++) { a.TryAllocate(out _); b.TryAllocate(out _); }
            for (int i = 1; i < 300; i += 3) { if (a.IsIndexAlive(i)) a.Free(a.IdOf(i)); if (b.IsIndexAlive(i)) b.Free(b.IdOf(i)); }
            var va = new List<int>(); var vb = new List<int>();
            for (int i = 1; i < a.Capacity; i++)
            {
                if (!a.IsIndexAlive(i)) continue;
                va.Add(i); Mutate(a, ra);
            }
            for (int i = b.NextAlive(1); i < b.Capacity; i = b.NextAlive(i + 1)) { vb.Add(i); Mutate(b, rb); }
            Assert.Equal(va, vb);
        }

        static void Mutate(SlotArray s, SimRandom r)
        {
            int k = r.Next(4);
            if (k == 0) s.TryAllocate(out _);
            else if (k == 1) { int j = 1 + r.Next(s.Capacity - 1); if (s.IsIndexAlive(j)) s.Free(s.IdOf(j)); }
        }
    }

    // ---- a real fight ---------------------------------------------------------------------------------

    private sealed record Kit(int Tank, int Jeep, int Artillery, int Rifle, int Turret, int Hq);

    private static (Simulation Sim, Kit Kit) NewSim(bool indexOn, ulong seed, int count)
    {
        RuleSet rules = RulesLoader.Load(TestData.RulesDir);
        MapData map = MapFile.Load(Path.Combine(TestData.MapsDir, "test_64.map.toml"));
        var kit = new Kit(
            SimRules.IndexOf(rules.Sim.Vehicles, "test_tank", v => v.Id),
            SimRules.IndexOf(rules.Sim.Vehicles, "test_jeep", v => v.Id),
            SimRules.IndexOf(rules.Sim.Vehicles, "test_artillery_truck", v => v.Id),
            SimRules.IndexOf(rules.Sim.Infantry, "test_rifleman", i => i.Id),
            SimRules.IndexOf(rules.Sim.Buildings, "test_turret", b => b.Id),
            SimRules.IndexOf(rules.Sim.Buildings, "test_hq", b => b.Id));
        var sim = new Simulation(new SimSetup(seed, map, 2, rules.Sim, rules.RulesHash) { AllowDebug = true })
        { SpatialIndexEnabled = indexOn, LiveIndexEnabled = indexOn };
        // a few buildings per side: turrets shoot (RunBuildingCombat), an HQ gets sold mid-fight
        sim.PlaceBuilding(0, kit.Hq, new CellCoord(3, 3));
        sim.PlaceBuilding(1, kit.Hq, new CellCoord(56, 56));
        for (int t = 0; t < 4; t++)
        {
            sim.PlaceBuilding(0, kit.Turret, new CellCoord(18 + 3 * t, 20));
            sim.PlaceBuilding(1, kit.Turret, new CellCoord(18 + 3 * t, 40));
        }
        var rng = new SimRandom(seed);
        for (int n = 0; n < count; n++)
        {
            byte p = (byte)(n & 1);
            var cell = new CellCoord(4 + rng.Next(40), p == 0 ? 8 + rng.Next(8) : 46 + rng.Next(8));
            switch (n % 4)
            {
                case 0: sim.SpawnVehicle(p, kit.Tank, cell); break;
                case 1: sim.SpawnVehicle(p, kit.Artillery, cell); break;
                case 2: sim.SpawnVehicle(p, kit.Jeep, cell); break;
                default: sim.SpawnInfantry(p, kit.Rifle, cell, rng.Next(5)); break;
            }
        }
        return (sim, kit);
    }

    private static List<Command> Script(Simulation sim, Kit kit, SimRandom rng, ref ushort seq, int t)
    {
        var cmds = new List<Command>();
        if (t == 2 || t % 60 == 0)
            foreach (ActorKind kind in new[] { ActorKind.Vehicle, ActorKind.Infantry })
                for (int i = 1; i < sim.CapacityOf(kind); i++)
                    if (sim.IsLive(kind, i) && (t == 2 || rng.Next(4) == 0))
                    {
                        byte p = sim.PlayerAt(kind, i);
                        cmds.Add(new Command(sim.Tick, p, seq++, CommandKind.AttackMove, sim.IdAt(kind, i), EntityId.None,
                            p == 0 ? new CellCoord(20 + rng.Next(20), 50) : new CellCoord(20 + rng.Next(20), 12), (int)kind));
                    }
        if (t % 9 == 0)   // mid-tick spawns (the debug command spawns inside the tick, after the target index may have been built)
            cmds.Add(new Command(sim.Tick, (byte)rng.Next(2), seq++, CommandKind.Debug, EntityId.None, default, new CellCoord(6 + rng.Next(50), 20 + rng.Next(24)),
                rng.Next(2) == 0 ? (int)DebugOp.SpawnVehicle : (int)DebugOp.SpawnInfantry, rng.Next(2) == 0 ? kit.Tank : kit.Rifle));
        if (t % 11 == 0)   // scripted deaths
        {
            ActorKind kind = rng.Next(2) == 0 ? ActorKind.Vehicle : ActorKind.Infantry;
            int i = 1 + rng.Next(sim.CapacityOf(kind) - 1);
            if (sim.IsLive(kind, i)) cmds.Add(new Command(sim.Tick, 0, seq++, CommandKind.Debug, sim.IdAt(kind, i), default, default, (int)DebugOp.Kill, (int)kind));
        }
        if (t == 120)   // a building sold mid-fight (RemoveBuilding -> OnCombatActorRemoving)
            for (int b = 1; b < sim.CapacityOf(ActorKind.Building); b++)
                if (sim.IsLive(ActorKind.Building, b) && sim.PlayerAt(ActorKind.Building, b) == 1)
                {
                    cmds.Add(new Command(sim.Tick, 1, seq++, CommandKind.Sell, sim.IdAt(ActorKind.Building, b), default, default, 0));
                    break;
                }
        return cmds;
    }

    private static void AssertFreeSlotsClean(Simulation sim)
    {
        foreach (ActorKind kind in new[] { ActorKind.Vehicle, ActorKind.Infantry, ActorKind.Building })
        {
            SlotArray slots = sim.SlotsOf(kind);
            for (int i = 1; i < slots.Capacity; i++)
                if (!slots.IsIndexAlive(i))
                    Assert.True(sim.CombatData.At(kind, i).IsDefault, $"free {kind} slot {i} has a non-default CombatEntry at tick {sim.Tick}");
        }
        ProjectileStore p = sim.Projectiles;
        for (int i = 1; i < p.Capacity; i++)
            if (!p.Slots.IsIndexAlive(i)) Assert.True(p.Target[i].Id.IsNone, $"free projectile {i} keeps a target at tick {sim.Tick}");
    }

    [Fact]
    public void FreeSlots_StayDefault_AndIndexOnOff_AndLoad_AgreeEveryTick()
    {
        var (on, kit) = NewSim(true, 66UL, 160);
        var (off, _) = NewSim(false, 66UL, 160);
        var rng = new SimRandom(661);
        ushort seq = 0;
        Simulation? loaded = null;
        int deadSeen = 0;
        for (int t = 0; t < 700; t++)
        {
            List<Command> cmds = Script(on, kit, rng, ref seq, t);
            int before = on.Units.Slots.Count + on.Infantry.Slots.Count;
            on.Step(cmds); off.Step(cmds);
            deadSeen += Math.Max(0, before - on.Units.Slots.Count - on.Infantry.Slots.Count);
            ulong h = on.ComputeStateHash();
            Assert.Equal(off.ComputeStateHash(), h);
            AssertFreeSlotsClean(on);
            if (t == 250)
            {
                var ms = new MemoryStream(); on.Save(ms); ms.Position = 0;
                loaded = Simulation.Load(ms, on.Setup);   // derived indexes start empty and are rebuilt on first use
                AssertFreeSlotsClean(loaded);
            }
            else if (loaded != null)
            {
                loaded.Step(cmds);
                Assert.Equal(h, loaded.ComputeStateHash());
            }
        }
        Assert.True(deadSeen > 20, $"the fight should free many mobile slots (net drops seen {deadSeen})");
        Assert.NotNull(loaded);
    }
}


/// <summary>M-28 (s66, FOLLOWUP-10): the binary-searched path queue answers exactly as the old linear scan, through a save/load.</summary>
public class S66PathQueueTests
{
    private static string Trace(bool linear, ulong seed)
    {
        var map = Pathing.PathServiceTests.Flat(40, 40);
        var table = Pathing.PathServiceTests.Table();
        var svc = new Rts.Sim.Pathing.PathService(map, table, 300) { ForceLinearQueueSearch = linear };
        var rng = new SimRandom(seed);
        var ids = new List<(int Id, int N)>();
        var sb = new System.Text.StringBuilder();
        for (int step = 0; step < 400; step++)
        {
            int ops = rng.Next(12);
            for (int o = 0; o < ops; o++)
            {
                int k = rng.Next(10);
                if (k < 3) ids.Add((svc.Request(new CellCoord(rng.Next(40), rng.Next(40)), new CellCoord(rng.Next(40), rng.Next(40)), Locomotion.Foot), 1));
                else if (k < 5)
                {
                    int n = 1 + rng.Next(5);
                    var froms = new List<CellCoord>();
                    for (int f = 0; f < n; f++) froms.Add(new CellCoord(rng.Next(40), rng.Next(40)));
                    ids.Add((svc.RequestGroup(froms, new CellCoord(rng.Next(40), rng.Next(40)), Locomotion.Wheeled), n));
                }
                else if (ids.Count > 0)
                {
                    var (id, n) = ids[rng.Next(ids.Count)];
                    int idx = rng.Next(n + 1) - (rng.Next(8) == 0 ? 1 : 0);
                    if (k < 8) { PathStatus st = svc.Poll(id, idx, out var path); sb.Append($"P{id}.{idx}:{st}:{path.Count};"); }
                    else if (k < 9) { svc.ReleaseMember(id, idx); sb.Append($"R{id}.{idx};"); }
                    else { svc.Cancel(id); sb.Append($"C{id};"); }
                }
            }
            if (rng.Next(3) == 0) svc.Process();
            if (step == 200)
            {
                var ms = new MemoryStream(); var w = new BinaryWriter(ms); svc.Write(w); w.Flush(); ms.Position = 0;
                svc = new Rts.Sim.Pathing.PathService(map, table, 300) { ForceLinearQueueSearch = linear };
                svc.Read(new BinaryReader(ms));
                Assert.True(svc.QueueSortedById);
            }
        }
        var end = new MemoryStream(); var bw = new BinaryWriter(end); svc.Write(bw); bw.Flush();
        sb.Append(Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(end.ToArray())));
        return sb.ToString();
    }

    [Theory]
    [InlineData(1UL)]
    [InlineData(2UL)]
    [InlineData(3UL)]
    public void BinarySearchedQueue_MatchesTheLinearScan(ulong seed) => Assert.Equal(Trace(true, seed), Trace(false, seed));
}
