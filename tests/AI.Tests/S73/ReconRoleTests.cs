// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Data;
using Rts.Sim.Core;
using Rts.Sim.Map;
using Rts.Sim.Rules;

namespace AI.Tests.S73;

public class ReconRoleTests(Xunit.Abstractions.ITestOutputHelper log)
{
    /// <summary>Real games in which each scout is built (never two of a kind) and reaches places with the enemy in view.</summary>
    [Theory]
    [InlineData(Faction.Directorate, 3, "dir_informant")]
    [InlineData(Faction.Expedition, 5, "exp_survey_hover")]
    [InlineData(Faction.Expedition, 5, "exp_gyro")]
    public void Scouts_AreBuilt_OneOfAKind_AndSeeTheEnemy(Faction faction, int seed, string unit)
    {
        var r = SupportHarness.Play(SupportHarness.Side(4, faction, 10, "recon"), SupportHarness.Side(2, Faction.Authority, 0), Biome.GlassCoast, (ulong)seed, 24000, [unit], ["recon"]);
        log.WriteLine($"most {r.Most[unit]}, jobs {r.Jobs["recon"]}, ticks {r.Ticks}");
        Assert.Equal(1, r.Most[unit]);
        Assert.True(r.Jobs["recon"] > 0);
    }

    [Theory]
    [InlineData(Faction.Directorate, 3, 4500)]
    [InlineData(Faction.Expedition, 5, 8000)]
    public void AGameWithScouts_ContinuesTheSame_AfterSaveAndLoad(Faction faction, int seed, int before) =>
        Assert.True(SupportHarness.SameAfterSaveAndLoad(SupportHarness.Side(4, faction, 10, "recon"), SupportHarness.Side(2, Faction.Authority, 0), Biome.GlassCoast, (ulong)seed, before, 1500));
}
