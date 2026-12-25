// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.AI;
using Rts.Sim.Core;

namespace AI.Tests.M8;

/// <summary>S73 (M23-06): every scripted wave goes to its own zone, in the order called.</summary>
public class S73WaveListTests
{
    private static readonly CellCoord A = new(50, 12), B = new(12, 50), C = new(50, 50);

    /// <summary>Keeps all but the first two soldiers out of the AI's hands until the test lets go (as AI.Release does).</summary>
    private sealed class Later : IHeldActors
    {
        private readonly HashSet<EntityId> _ids = new();
        public bool Holding = true;
        public Later(HookRig rig)
        {
            var inf = rig.Sim.Infantry;
            for (int i = 0, seen = 0; i < inf.Capacity; i++)
                if (inf.Slots.IsIndexAlive(i) && inf.Player[i] == 0 && seen++ >= 2) _ids.Add(inf.Slots.IdOf(i));
        }
        public bool IsHeld(ActorKind kind, EntityId id) => Holding && kind == ActorKind.Infantry && _ids.Contains(id);
    }

    private sealed class HeldAll : IHeldActors { public bool IsHeld(ActorKind kind, EntityId id) => kind != ActorKind.Building; }

    private static AiHooks Waves(params CellCoord[] zones)
    {
        var list = new AiWave[zones.Length];
        for (int i = 0; i < zones.Length; i++) list[i] = new AiWave(i + 1, zones[i]);
        return AiHooks.None with { WaveSeq = zones.Length, WaveId = "w", WaveCell = zones[^1], PendingWaves = list };
    }

    [Theory]
    [InlineData(2)]
    [InlineData(3)]
    public void Each_wave_goes_to_its_own_zone_in_the_order_called(int calls)
    {
        CellCoord[] zones = new[] { A, B, C }[..calls];
        var rig = new HookRig(2, tier: 3);
        rig.Hooks.Current = Waves(zones);
        for (int i = 0; i < 40 && rig.Ai.ServedWaveSeq < calls; i++) rig.Run(500);
        rig.Run(3000);   // the last wave stages before it moves on to its zone
        Assert.Equal(calls, rig.Ai.ServedWaveSeq);
        int[] first = zones.Select(z => rig.AttackMoves.IndexOf(z)).ToArray();
        Assert.DoesNotContain(-1, first);
        Assert.Equal(first.OrderBy(i => i), first);
    }

    [Fact]
    public void A_second_wave_leaves_at_once_when_enough_units_wait_at_home()
    {
        var rig = new HookRig(8);   // tier 1: a scripted wave never ends while its units live
        var held = new Later(rig);
        rig.Hooks.Current = Waves(A) with { Held = held };
        rig.Run(600);
        held.Holding = false;
        rig.Hooks.Current = Waves(A, B) with { Held = held };
        rig.Run(300);
        Assert.Equal(2, rig.Ai.ServedWaveSeq);
        Assert.Equal(2, rig.Ai.Waves);
        Assert.Contains(B, rig.AttackMoves);
    }

    [Fact]
    public void A_second_wave_for_the_same_zone_waits()
    {
        var rig = new HookRig(8);
        var held = new Later(rig);
        rig.Hooks.Current = Waves(A) with { Held = held };
        rig.Run(600);
        held.Holding = false;
        rig.Hooks.Current = Waves(A, A) with { Held = held };
        rig.Run(300);
        Assert.Equal(1, rig.Ai.ServedWaveSeq);
    }

    [Fact]
    public void A_save_between_the_calls_keeps_the_pending_wave_and_the_second_group()
    {
        ulong Final(bool resume, out int served)
        {
            var rig = new HookRig(8, seed: 7);
            var held = new Later(rig);
            rig.Hooks.Current = Waves(A, B) with { Held = held };
            rig.Run(600);   // the first wave is out, the second pending
            held.Holding = false;
            rig.Run(120);   // the second group is out
            ulong hash = resume ? rig.ResumeWithBlob(rig.Capture()!, 900) : Run(rig);
            served = rig.Ai.ServedWaveSeq;
            return hash;
        }
        static ulong Run(HookRig rig) { rig.Run(900); return rig.Sim.ComputeStateHash(); }
        ulong straight = Final(false, out int a), resumed = Final(true, out int b);
        Assert.Equal(straight, resumed);
        Assert.Equal((2, 2), (a, b));
    }

    [Fact]
    public void Clear_drops_waves_that_have_not_launched()
    {
        var rig = new HookRig(8);
        var none = new HeldAll();
        rig.Hooks.Current = Waves(A, B) with { Held = none };
        rig.Run(300);   // no army: the first is requested, not launched
        rig.Hooks.Current = AiHooks.None with { WaveSeq = 2, PendingWaves = Array.Empty<AiWave>(), Held = none };
        rig.Run(120);
        rig.Hooks.Current = AiHooks.None with { WaveSeq = 2, PendingWaves = Array.Empty<AiWave>() };
        rig.Run(4000);   // long enough to stage and reach a zone, had a wave leaked
        Assert.Equal(2, rig.Ai.ServedWaveSeq);
        Assert.DoesNotContain(A, rig.AttackMoves);
        Assert.DoesNotContain(B, rig.AttackMoves);
    }
}
