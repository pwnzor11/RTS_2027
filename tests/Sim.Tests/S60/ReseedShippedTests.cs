// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Data;
using Rts.Sim.Rules;

namespace Rts.Sim.Tests.S60;

/// <summary>S60 (Q-s59-1 b, D-391): the shipped data/rules reseed mined-out ashfall cells once every 24 000 ticks.</summary>
public class ReseedShippedTests
{
    [Fact]
    public void ShippedRules_ReseedEvery24000Ticks()
    {
        string? dir = RulesLocator.FindRulesDir(AppContext.BaseDirectory);
        Assert.NotNull(dir);
        EconomyRules e = RulesLoader.Load(dir!).Sim.Economy;
        Assert.Equal(24000, e.ReseedMinedTicks);
        Assert.Equal(0, e.ReseedMinedTicks % e.RegrowthIntervalTicks);
    }
}
