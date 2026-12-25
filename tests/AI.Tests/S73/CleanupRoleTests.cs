// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Data;
using Rts.Sim.Core;
using Rts.Sim.Map;
using Rts.Sim.Rules;

namespace AI.Tests.S73;

public class CleanupRoleTests(Xunit.Abstractions.ITestOutputHelper log)
{
    /// <summary>Real games against the Directorate: the Decon Truck cleans hot cells, the Foam Truck lays foam beside our own structures.</summary>
    [Theory]
    [InlineData(5, "auth_decon_truck")]
    [InlineData(12, "auth_foam_truck")]
    public void CleanupTrucks_AreBuilt_OneAtATime_AndDoTheirJob(int seed, string truck)
    {
        SupportHarness.ShowsUp(log.WriteLine, SupportHarness.Side(4, Faction.Authority, 10, "cleanup"), SupportHarness.Side(2, Faction.Directorate, 0), seed, 24000, truck, "cleanup", 1);
    }

    [Theory]
    [InlineData(5, 9000)]   // decontaminating
    [InlineData(12, 16000)]   // foaming
    public void AGameWithCleanupTrucks_ContinuesTheSame_AfterSaveAndLoad(int seed, int before) =>
        Assert.True(SupportHarness.SameAfterSaveAndLoad(SupportHarness.Side(4, Faction.Authority, 10, "cleanup"), SupportHarness.Side(2, Faction.Directorate, 0), Biome.GlassCoast, (ulong)seed, before, 1500));
}
