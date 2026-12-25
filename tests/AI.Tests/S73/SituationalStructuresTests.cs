// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Data;
using Rts.Sim.Core;
using Rts.Sim.Map;
using Rts.Sim.Rules;

namespace AI.Tests.S73;

/// <summary>S73 (M23-02): with support crews on, the AI also builds the structures no AI ever built, when the game calls for them.</summary>
public class SituationalStructuresTests(Xunit.Abstractions.ITestOutputHelper log)
{
    [Theory]
    [InlineData(Faction.Authority, Faction.Directorate, "auth_seismograph")]   // the enemy digs
    [InlineData(Faction.LeftBehind, Faction.Authority, "lb_refinery_rig")]     // a third field
    public void TheStructureTheGameCallsFor_IsBuilt_OnlyWithTheCrewsOn(Faction self, Faction enemy, string id)
    {
        int most = 0;
        for (ulong seed = 700; seed < 703 && most == 0; seed++)
        {
            var r = SupportHarness.Play(SupportHarness.Side(4, self, 8), SupportHarness.Side(2, enemy, 0), Biome.RustBelt, seed, 16000, [id]);
            log.WriteLine($"{self} seed {seed}: {id} {r.Most[id]}, ticks {r.Ticks}");
            most = r.Most[id];
        }
        Assert.True(most > 0);
        Assert.Equal(0, SupportHarness.Play(SupportHarness.Side(4, self, 0), SupportHarness.Side(2, enemy, 0), Biome.RustBelt, 700, 9000, [id]).Most[id]);
    }

    [Fact]
    public void AllRolesTogether_ContinueTheSame_AfterSaveAndLoad() =>
        Assert.True(SupportHarness.SameAfterSaveAndLoad(SupportHarness.Side(5, Faction.Expedition, 10), SupportHarness.Side(5, Faction.Directorate, 10), Biome.GlassCoast, 701, 7000, 2000));
}
