// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.AI.Recruit.Support;
using Rts.Data;
using Rts.Sim.Core;
using Rts.Sim.Map;
using Rts.Sim.Rules;

namespace AI.Tests.S73;

public class TowRoleTests(Xunit.Abstractions.ITestOutputHelper log)
{
    /// <summary>A real game in which the Left Behind has a siege gun, buys a Tow and hauls a journey with it.</summary>
    [Fact]
    public void ATow_IsBuilt_AtMostOne_AndHaulsAJourney()
    {
        var r = SupportHarness.Play(SupportHarness.Side(5, Faction.LeftBehind, 10, "tow"), SupportHarness.Side(2, Faction.Expedition, 0), Biome.GlassCoast, 5, 24000, ["lb_tow"], ["tow"]);
        log.WriteLine($"most {r.Most["lb_tow"]}, jobs {r.Jobs["tow"]}, ticks {r.Ticks}");
        Assert.Equal(1, r.Most["lb_tow"]);
        Assert.True(r.Jobs["tow"] > 0);
    }

    [Fact]
    public void AGameWithATow_ContinuesTheSame_AfterSaveAndLoad() =>
        Assert.True(SupportHarness.SameAfterSaveAndLoad(SupportHarness.Side(5, Faction.LeftBehind, 10, "tow"), SupportHarness.Side(2, Faction.Expedition, 0), Biome.GlassCoast, 5, 15500, 1500));

    [Theory]
    [InlineData(10, 10, 30, 12, 8, 18, 12)]   // eight cells on the far axis, all the way on the near one
    [InlineData(10, 10, 4, 10, 8, 4, 10)]
    public void SteppingBack_StopsAtTheGoal(int x, int y, int toX, int toY, int cells, int wantX, int wantY) =>
        Assert.Equal(new CellCoord(wantX, wantY), TowRole.Toward(new CellCoord(x, y), new CellCoord(toX, toY), cells));
}
