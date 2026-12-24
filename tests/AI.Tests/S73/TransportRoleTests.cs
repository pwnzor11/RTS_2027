// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Data;
using Rts.Sim.Core;
using Rts.Sim.Map;
using Rts.Sim.Rules;

namespace AI.Tests.S73;

public class TransportRoleTests(Xunit.Abstractions.ITestOutputHelper log)
{
    /// <summary>Real games in which each faction with a transport brings one and lands a squad at the enemy.</summary>
    [Theory]
    [InlineData("auth_carrier", Faction.Authority, Faction.Directorate, 4, 1)]
    [InlineData("dir_mole", Faction.Directorate, Faction.Authority, 4, 1)]
    [InlineData("exp_hoverlander", Faction.Expedition, Faction.Authority, 3, 9)]
    [InlineData("exp_skyhook", Faction.Expedition, Faction.Authority, 5, 1)]
    public void ATransport_IsBuilt_OneAtATime_AndLandsASquad(string unit, Faction side, Faction enemy, int tier, int seed)
    {
        var r = SupportHarness.Play(SupportHarness.Side(tier, side, 15, "transport"), SupportHarness.Side(2, enemy, 0), Biome.GlassCoast, (ulong)seed, 30000, [unit], ["transport"]);
        log.WriteLine($"most {r.Most[unit]}, jobs {r.Jobs["transport"]}, ticks {r.Ticks}");
        Assert.Equal(1, r.Most[unit]);
        Assert.True(r.Jobs["transport"] > 0);
    }

    [Fact]
    public void AGameWithARaidOnTheWay_ContinuesTheSame_AfterSaveAndLoad() =>
        Assert.True(SupportHarness.SameAfterSaveAndLoad(SupportHarness.Side(4, Faction.Directorate, 15, "transport"), SupportHarness.Side(2, Faction.Authority, 0), Biome.GlassCoast, 1, 9000, 1500));
}
