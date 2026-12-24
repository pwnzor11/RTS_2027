// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Data;
using Rts.Sim.Core;
using Rts.Sim.Map;
using Rts.Sim.Rules;

namespace AI.Tests.S73;

public class DiverRoleTests(Xunit.Abstractions.ITestOutputHelper log)
{
    /// <summary>A real game in which the Expedition builds Combat Divers that swim to the enemy and damage a structure or ship.</summary>
    [Fact]
    public void Divers_AreBuilt_AtMostTwo_AndDamageATarget()
    {
        var r = SupportHarness.Play(SupportHarness.Side(4, Faction.Expedition, 10, "diver"), SupportHarness.Side(2, Faction.Authority, 0), Biome.GlassCoast, 1, 24000, ["exp_diver"], ["diver"]);
        log.WriteLine($"most {r.Most["exp_diver"]}, jobs {r.Jobs["diver"]}, ticks {r.Ticks}");
        Assert.InRange(r.Most["exp_diver"], 1, 2);
        Assert.True(r.Jobs["diver"] > 0);
    }

    /// <summary>Saved while the pair is swimming its way points.</summary>
    [Fact]
    public void AGameWithDivers_ContinuesTheSame_AfterSaveAndLoad() =>
        Assert.True(SupportHarness.SameAfterSaveAndLoad(SupportHarness.Side(4, Faction.Expedition, 10, "diver"), SupportHarness.Side(2, Faction.Authority, 0), Biome.GlassCoast, 1, 10000, 2000));
}
