// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Data;
using Rts.Sim.Core;
using Rts.Sim.Map;
using Rts.Sim.Rules;

namespace AI.Tests.S73;

public class EngineerRoleTests(Xunit.Abstractions.ITestOutputHelper log)
{
    /// <summary>A real game in which the Directorate brings Assessors and at least one of them repairs or takes a structure.</summary>
    [Fact]
    public void Assessors_AreBuilt_AtMostTwo_AndDoTheirJob()
    {
        var r = SupportHarness.Play(SupportHarness.Side(4, Faction.Directorate, 10, "engineer"), SupportHarness.Side(2, Faction.Authority, 0), Biome.GlassCoast, 3, 24000, ["dir_assessor"], ["engineer"]);
        log.WriteLine($"most {r.Most["dir_assessor"]}, jobs {r.Jobs["engineer"]}, ticks {r.Ticks}");
        Assert.InRange(r.Most["dir_assessor"], 1, 2);
        Assert.True(r.Jobs["engineer"] > 0);
    }

    [Fact]
    public void AGameWithEngineers_ContinuesTheSame_AfterSaveAndLoad() =>
        Assert.True(SupportHarness.SameAfterSaveAndLoad(SupportHarness.Side(4, Faction.Directorate, 10, "engineer"), SupportHarness.Side(2, Faction.Authority, 0), Biome.GlassCoast, 3, 6500, 1500));
}
