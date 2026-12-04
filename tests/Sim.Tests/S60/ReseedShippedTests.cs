// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using static Rts.Sim.Tests.Combat.CombatFixture;

namespace Rts.Sim.Tests.S60;

/// <summary>S60 (Q-s59-1 b, D-391): the shipped rules reseed mined-out ashfall cells once every 24 000 ticks.</summary>
public class ReseedShippedTests
{
    [Fact]
    public void ShippedRules_ReseedEvery24000Ticks()
    {
        Assert.Equal(24000, Loaded.Sim.Economy.ReseedMinedTicks);
        Assert.Equal(0, Loaded.Sim.Economy.ReseedMinedTicks % Loaded.Sim.Economy.RegrowthIntervalTicks);
    }
}
