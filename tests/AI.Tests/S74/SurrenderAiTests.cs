// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using AI.Tests.S73;
using Rts.AI;
using Rts.AI.Recruit;
using Rts.Data;
using Rts.Sim;
using Rts.Sim.Core;
using Rts.Sim.Map;
using Rts.Sim.Rules;

namespace AI.Tests.S74;

/// <summary>S74 (D-456): when an AI gives up.</summary>
public class SurrenderAiTests(Xunit.Abstractions.ITestOutputHelper log)
{
    [Theory]
    [InlineData(0, 8000, 300, 5, 24, true)]        // a corner of the base left, no army
    [InlineData(2500, 0, 2500, 3, 24, true)]       // a few ships and some cash, but only three buildings
    [InlineData(300, 9000, 500, 12, 24, true)]     // half a base against an army thirty times its own
    [InlineData(0, 2000, 300, 12, 24, false)]      // half a base, no big army about: it may recover (Broke judges that)
    [InlineData(5000, 9000, 0, 5, 24, false)]      // an army in the field
    [InlineData(0, 9000, 6000, 5, 24, false)]      // money to rebuild
    [InlineData(0, 0, 0, 1, 1, false)]             // the first structure of a new game
    public void Beaten_IsJudgedByBaseArmyAndMoney(int army, int enemy, int funds, int standing, int peak, bool beaten) =>
        Assert.Equal(beaten, SurrenderManager.Beaten(army, enemy, funds, standing, peak));

    [Fact]
    public void Broke_MeansNoUnitAndNoMoney()
    {
        Assert.True(SurrenderManager.Broke(0, 0));
        Assert.False(SurrenderManager.Broke(0, 600));
        Assert.False(SurrenderManager.Broke(900, 0));
    }

    /// <summary>A tier 5 side against a tier 1 side: some loser gives up before its last building falls; with the key off none does.</summary>
    [Fact]
    public void ALoser_GivesUp_UnlessTheKeyIsOff()
    {
        AiSide strong = SupportHarness.Side(5, Faction.Authority, 8);
        int given = 0;
        for (ulong seed = 960; seed < 968 && given == 0; seed++) given += Play(strong, SupportHarness.Side(1, Faction.LeftBehind, 0), seed);
        Assert.True(given > 0);
        DifficultyProfile p = TestWorld.LoadedTiers[0];
        FactionTuning[] off = Enumerable.Range(0, 4).Select(j => (p.FactionKeys.Tuning is { } cur && j < cur.Length ? cur[j] : FactionTuning.Default) with { Surrender = 0 }).ToArray();
        var stubborn = new AiSide("tiered", p.WithFactionKeys(p.FactionKeys with { Tuning = off }), Faction.LeftBehind);
        for (ulong seed = 960; seed < 962; seed++) Assert.Equal(0, Play(strong, stubborn, seed));
    }

    private int Play(AiSide a, AiSide b, ulong seed)
    {
        var g = MapGenerator.GenerateWithMeta(new MapGenParams(Biome.RustBelt, MapSize.Medium, 2, seed, null, OceanEdges.None));
        bool gave = false;
        AiGameResult r = AiMatchRunner.Play(g.Map, SupportHarness.R, TestWorld.Rules.RulesHash, seed, a, b, true, 24000, start: AiStartMode.Economy, landing: g.Meta.Landing, mapLayout: 1, mapBiome: Biome.RustBelt,
            observe: (sim, _, _, _, other) => gave |= sim.HasSurrendered(other));
        log.WriteLine($"seed {seed}: winner {r.Winner}, ticks {r.EndTick}, surrendered {gave}");
        if (gave) Assert.Equal(0, r.Winner);
        return gave ? 1 : 0;
    }
}
