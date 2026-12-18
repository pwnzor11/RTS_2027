// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.AI;
using Rts.Sim.Core;

namespace AI.Tests.M8;

/// <summary>M8-06: each AI.* hook changes the Recruit AI as documented in docs/missions/api.md, and Clear restores it.</summary>
public class AiHookTests
{
    private static readonly CellCoord Zone = new(50, 12);
    private const int Army = 13;   // tier 1 attack threshold is 10 (+ seeded bias/jitter, at most +5)

    [Fact]
    public void ControlArmyLaunchesAWaveOnItsOwn()
    {
        var rig = new HookRig(Army);
        rig.Run(2400);
        Assert.True(rig.Ai.Waves >= 1);
        Assert.DoesNotContain(Zone, rig.AttackMoves);
    }

    [Fact]
    public void AttackSendsWavesToTheZoneCentre()
    {
        var rig = new HookRig(Army);
        rig.Hooks.Current = AiHooks.None with { AttackCell = Zone };
        rig.Run(4500);
        Assert.True(rig.Ai.Waves >= 1);
        Assert.Contains(Zone, rig.AttackMoves);
    }

    [Fact]
    public void DefendHoldsWavesAndRalliesAtTheZone()
    {
        var rig = new HookRig(Army);
        CellCoord def = rig.FarCell();
        rig.Hooks.Current = AiHooks.None with { DefendCell = def };
        rig.Run(4500);
        Assert.Equal(0, rig.Ai.Waves);
        Assert.Contains(def, rig.Moves);
    }

    [Fact]
    public void ClearRestoresNormalBehaviour()
    {
        var rig = new HookRig(Army);
        rig.Hooks.Current = AiHooks.None with { DefendCell = rig.Yard() };
        rig.Run(2400);
        Assert.Equal(0, rig.Ai.Waves);
        rig.Hooks.Current = AiHooks.None;   // AI.Clear
        rig.Run(2400);
        Assert.True(rig.Ai.Waves >= 1);
    }

    [Fact]
    public void SetTierSwitchesTheProfileAndClearGoesBack()
    {
        var rig = new HookRig(2, tier: 1);
        rig.Run(120);
        Assert.Equal(1, rig.Ai.ActiveTier);
        rig.Hooks.Current = AiHooks.None with { Tier = 4 };
        rig.Run(120);
        Assert.Equal(4, rig.Ai.ActiveTier);
        rig.Hooks.Current = AiHooks.None;
        rig.Run(120);
        Assert.Equal(1, rig.Ai.ActiveTier);
    }

    [Fact]
    public void WaveLaunchesOnceWithASmallArmyAtTheZone()
    {
        var rig = new HookRig(2);
        rig.Run(1200);
        Assert.Equal(0, rig.Ai.Waves);   // 2 units are far below any wave trigger
        rig.Hooks.Current = AiHooks.None with { WaveSeq = 1, WaveId = "raid_a", WaveCell = Zone };
        rig.Run(4000);
        Assert.Equal(1, rig.Ai.ServedWaveSeq);
        Assert.Equal(1, rig.Ai.Waves);
        Assert.Contains(Zone, rig.AttackMoves);
        rig.Run(1500);
        Assert.Equal(1, rig.Ai.Waves);   // the same WaveSeq is not served twice
    }

    [Fact]
    public void TwoWaveCallsBetweenDecisionsAreServedOneAtATime()
    {
        // S67 #69: WaveSeq jumping 0 -> 2 (two AI.Wave calls in one script tick) used to be served as ONE wave (ServedWaveSeq went straight to 2).
        // Now the first call launches its wave and the second stays pending until that wave has ended (a request waits while a wave is out).
        var rig = new HookRig(2);
        rig.Run(1200);
        rig.Hooks.Current = AiHooks.None with { WaveSeq = 2, WaveId = "second", WaveCell = Zone };
        rig.Run(2000);
        Assert.Equal(1, rig.Ai.Waves);
        Assert.Equal(1, rig.Ai.ServedWaveSeq);   // the second call is not swallowed: it is still waiting
        rig.Run(1500);
        Assert.Equal(1, rig.Ai.ServedWaveSeq);
    }

    [Fact]
    public void WaveHookIgnoresADefendHold()
    {
        var rig = new HookRig(2);
        rig.Hooks.Current = AiHooks.None with { DefendCell = rig.Yard(), WaveSeq = 1, WaveId = "w", WaveCell = Zone };
        rig.Run(600);
        Assert.Equal(1, rig.Ai.Waves);
    }

    [Fact]
    public void SaveMidHookReproducesTheFinalHash()
    {
        const ulong seed = 7;
        ulong Final(bool resume)
        {
            var rig = new HookRig(Army, seed: seed);
            rig.Hooks.Current = AiHooks.None with { AttackCell = Zone, Tier = 3, WaveSeq = 1, WaveId = "w", WaveCell = Zone };
            rig.Run(900);   // the scripted wave is out; its goal and the served sequence are AI memory
            if (resume) return rig.ResumeWithBlob(rig.Capture()!, 1500);
            rig.Run(1500);
            return rig.Sim.ComputeStateHash();
        }
        Assert.Equal(Final(false), Final(true));
    }

    [Fact]
    public void ARestoredAiDoesNotServeTheSameWaveAgain()
    {
        var rig = new HookRig(2);
        rig.Hooks.Current = AiHooks.None with { WaveSeq = 1, WaveId = "w", WaveCell = Zone };
        rig.Run(300);
        byte[] blob = rig.Capture()!;
        rig.ResumeWithBlob(blob, 60);
        Assert.Equal(1, rig.Ai.ServedWaveSeq);
    }

    [Fact]
    public void NoHooksChangeNothing()
    {
        ulong Run(bool attach)
        {
            var rig = new HookRig(Army, attachHooks: attach);
            rig.Run(2400);
            return rig.Sim.ComputeStateHash();
        }
        Assert.Equal(Run(false), Run(true));
    }
}

/// <summary>S67 (D-419): what the mission script owns is never ordered or sold by the built-in AI; a superweapon is never sold.</summary>
public class HeldActorsAiTests
{
    private sealed class AllUnitsHeld : IHeldActors { public bool IsHeld(ActorKind kind, EntityId id) => kind != ActorKind.Building; }
    private sealed class AllHeld : IHeldActors { public bool IsHeld(ActorKind kind, EntityId id) => true; }

    [Fact]
    public void Held_units_get_no_wave_and_no_gather_order()
    {
        var rig = new HookRig(13);
        rig.Hooks.Current = AiHooks.None with { Held = new AllUnitsHeld() };
        rig.Run(2400);
        Assert.Equal(0, rig.Ai.Waves);   // the control run (ControlArmyLaunchesAWaveOnItsOwn) launches one
        Assert.Empty(rig.AttackMoves);
        Assert.Empty(rig.Moves);
    }

    private static int Sunrise(Rts.Sim.Simulation sim, Rts.Sim.Core.CellCoord yard, out Rts.Sim.Core.CellCoord cell)
    {
        int type = Rts.Sim.Rules.SimRules.IndexOf(sim.Setup.Rules.Buildings, "auth_atomic_battery", b => b.Id);
        for (int r = 4; r < 16; r++)
            for (int dy = -r; dy <= r; dy++)
                for (int dx = -r; dx <= r; dx++)
                {
                    var c = new CellCoord(yard.X + dx, yard.Y + dy);
                    if (Math.Max(Math.Abs(dx), Math.Abs(dy)) != r || !sim.Setup.Map.Contains(c)) continue;
                    if (!sim.PlaceBuilding(0, type, c).IsNone) { cell = c; return type; }
                }
        throw new InvalidOperationException("no site");
    }

    private sealed class SellSink : ICommandSink
    {
        public readonly List<EntityId> Sold = new();
        public void Issue(CommandKind kind, EntityId subject, ActorKind subjectKind, CellCoord cell = default, ActorRef target = default, int arg2 = 0) { if (kind == CommandKind.Sell) Sold.Add(subject); }
        public void Build(Rts.Sim.Rules.ProductionCategory category, int typeIndex) { }
        public void Place(int buildingType, CellCoord topLeft) { }
        public void Rally(EntityId factory, CellCoord cell) { }
    }

    private static (SellSink Sink, EntityId Device, bool Sold) Rescue(IHeldActors? held)
    {
        var rig = new HookRig(0, seed: 3);
        Sunrise(rig.Sim, rig.Yard(), out _);
        Rts.Sim.Core.EntityId device = default;
        for (int i = 1; i < rig.Sim.Buildings.Capacity; i++)
            if (rig.Sim.Buildings.Slots.IsIndexAlive(i) && rig.Sim.Setup.Rules.Buildings[rig.Sim.Buildings.TypeIndex[i]].Id == "auth_atomic_battery") device = rig.Sim.Buildings.Slots.IdOf(i);
        var faction = Rts.AI.Recruit.RecruitFaction.For(Rts.Sim.Rules.Faction.Authority);
        var k = new Rts.AI.Recruit.RecruitKnowledge { Held = held };
        k.Refresh(rig.Sim.ViewFor(0), faction.YardId);
        var sink = new SellSink();
        bool sold = new Rts.AI.Recruit.EconomyRescue().SellOne(k, sink, faction, keepProduction: false);
        return (sink, device, sold);
    }

    [Fact]
    public void The_cash_rescue_never_sells_a_superweapon()
    {
        var (sink, device, _) = Rescue(null);
        Assert.False(device.IsNone);
        Assert.DoesNotContain(device, sink.Sold);
    }

    [Fact]
    public void The_cash_rescue_never_sells_a_building_the_script_owns()
    {
        var (sink, _, sold) = Rescue(new AllHeld());
        Assert.False(sold);
        Assert.Empty(sink.Sold);
    }
}
