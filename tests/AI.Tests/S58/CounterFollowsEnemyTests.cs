// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.AI;
using Rts.AI.Recruit;
using Rts.Sim.Core;
using Rts.Sim.Rules;
using Xunit;

namespace AI.Tests.S58;

/// <summary>S58 (D-379): a counter mix is followed in proportion to the seen share of the armour it beats.</summary>
public sealed class CounterFollowsEnemyTests
{
    private static SimRules Rules => TestWorld.Rules.Sim;

    /// <summary>How many of 400 picks take the best anti-infantry unit, with the given seen share of unarmoured enemies.</summary>
    private static int CounterPicks(int sharePct)
    {
        var pm = new ProductionManager(RecruitFaction.For(Faction.Authority), null);
        pm.Start(new AiRandom(7, 0));
        pm.Bias = DirectiveBias.Plain with { Mix = DirectiveCodec.MixAntiInfantry, MixPermille = 1000 };
        pm.CounterSharePct = sharePct;
        var buildable = new List<(ProductionCategory, int)>();
        var types = new List<int>();
        for (int i = 0; i < Rules.Infantry.Count; i++)
            if (Rules.Infantry[i].Faction == Faction.Authority && Rules.Infantry[i].Cost > 0) { buildable.Add((ProductionCategory.Infantry, i)); types.Add(i); }
        var k = new RecruitKnowledge { Rules = Rules, Hud = new PlayerHud(0, 0, 5000, 100, 50, Array.Empty<QueueView>(), buildable, false) };
        int[] bag = types.ToArray();
        int best = pm.PreferMix(k, ProductionCategory.Infantry, bag, -1);   // probe below the threshold is still a draw; find the counter pick at full share
        if (sharePct < ProductionManager.CounterFullSharePct)
        {
            pm.CounterSharePct = -1;
            best = pm.PreferMix(k, ProductionCategory.Infantry, bag, -1);
            pm.CounterSharePct = sharePct;
        }
        int hits = 0;
        for (int i = 0; i < 400; i++) if (pm.PreferMix(k, ProductionCategory.Infantry, bag, -1) == best) hits++;
        return hits;
    }

    [Fact]
    public void NoEnemySeenFollowsTheMixInFull() => Assert.Equal(400, CounterPicks(-1));

    [Fact]
    public void AtOrAboveTheFullShareTheMixIsFollowedInFull() => Assert.Equal(400, CounterPicks(ProductionManager.CounterFullSharePct));

    [Fact]
    public void NoneOfTheCounteredArmourSeenMeansTheBagDecides() => Assert.Equal(0, CounterPicks(0));

    [Fact]
    public void HalfTheFullShareFollowsTheMixAboutHalfTheTime() => Assert.InRange(CounterPicks(ProductionManager.CounterFullSharePct / 2), 150, 250);
}
