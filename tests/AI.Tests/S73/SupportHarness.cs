// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.AI;
using Rts.Data;
using Rts.Sim;
using Rts.Sim.Core;
using Rts.Sim.Map;
using Rts.Sim.Rules;

namespace AI.Tests.S73;

/// <summary>S73 (M23-01): plays a whole AI game with support crews on for side A and reports what it built and what its roles did.</summary>
internal static class SupportHarness
{
    public static readonly SimRules R = TestWorld.Rules.Sim;

    internal sealed record Result(Dictionary<string, int> Most, Dictionary<string, int> Jobs, uint Hash, int Ticks);

    public static AiSide Side(int tier, Faction f, int support, params string[] roles)
    {
        DifficultyProfile p = TestWorld.LoadedTiers[tier - 1];
        int fi = f switch { Faction.Authority => 0, Faction.Directorate => 1, Faction.LeftBehind => 2, _ => 3 };
        if (roles.Length > 0)
        {
            FactionTuning[] all = Enumerable.Range(0, 4).Select(j => p.FactionKeys.Tuning is { } cur && j < cur.Length ? cur[j] : FactionTuning.Default).ToArray();
            all[fi] = all[fi] with { SupportRoles = roles };
            p = p.WithFactionKeys(p.FactionKeys with { Tuning = all });
        }
        return new AiSide("tiered", p.WithFactionOverride((int)f, support == 0 ? p.ForFaction((int)f) with { SupportCrews = 0, RosterMix = 0 } : p.ForFaction((int)f) with { SupportCrews = support }), f);
    }

    /// <summary><paramref name="watch"/>: unit or structure ids counted for side A (most alive at once).</summary>
    public static Result Play(AiSide a, AiSide b, Biome biome, ulong seed, int ticks, string[] watch, string[]? roles = null)
    {
        var most = watch.ToDictionary(w => w, _ => 0);
        var jobs = new Dictionary<string, int>();
        bool sea = a.Faction == Faction.Expedition || b.Faction == Faction.Expedition;
        var g = MapGenerator.GenerateWithMeta(new MapGenParams(biome, MapSize.Medium, 2, seed, null, sea ? OceanEdges.North | OceanEdges.South : OceanEdges.None));
        uint hash = 0; int last = 0;
        AiMatchRunner.Play(g.Map, R, TestWorld.Rules.RulesHash, seed, a, b, true, ticks, start: AiStartMode.Economy, landing: g.Meta.Landing, mapLayout: 1, mapBiome: biome,
            observe: (sim, ai, _, me, _) =>
            {
                last = sim.Tick;
                if (sim.Tick % 200 != 0) return;
                hash = unchecked(hash * 31 + (uint)sim.ComputeStateHash());
                if (ai is RecruitAi ra && roles is not null) foreach (string r in roles) jobs[r] = ra.SupportJobs(r);
                foreach (string id in watch) most[id] = Math.Max(most[id], Alive(sim, me, id));
            });
        return new Result(most, jobs, hash, last);
    }

    /// <summary>Plays <paramref name="before"/> + <paramref name="after"/> ticks twice, the second time with both AIs saved and loaded into new ones in between; true when the two games end equal.
    /// Pick <paramref name="before"/> so that the role under test is at work then (its units alive, orders remembered).</summary>
    public static bool SameAfterSaveAndLoad(AiSide a, AiSide b, Biome biome, ulong seed, int before, int after) => Run(a, b, biome, seed, before, after, false) == Run(a, b, biome, seed, before, after, true);

    private static ulong Run(AiSide a, AiSide b, Biome biome, ulong seed, int before, int after, bool save)
    {
        bool sea = a.Faction == Faction.Expedition || b.Faction == Faction.Expedition;
        var g = MapGenerator.GenerateWithMeta(new MapGenParams(biome, MapSize.Medium, 2, seed, null, sea ? OceanEdges.North | OceanEdges.South : OceanEdges.None));
        var sim = new Simulation(new SimSetup(seed, g.Map, 2, R, TestWorld.Rules.RulesHash)
        { Factions = new[] { a.Faction, b.Faction }, NoRebuildDefeat = true, LandingMarkers = g.Meta.Landing ?? Array.Empty<CellCoord>() });
        SkirmishStart.Apply(sim);
        AiDriver New()
        {
            var d = new AiDriver(seed) { MapLayout = 1, MapBiome = biome };
            d.Add(0, new RecruitAi(a.Profile, AiRegistry.TieredId), a.Profile); d.Add(1, new RecruitAi(b.Profile, AiRegistry.TieredId), b.Profile);
            return d;
        }
        AiDriver driver = New();
        var pending = new List<Command>();
        for (int t = 0; t < before + after; t++)
        {
            if (save && t == before)
            {
                AiDriver next = New();
                for (byte p = 0; p < 2; p++) next.RestoreState(p, driver.CaptureState(p) ?? throw new InvalidOperationException("nothing saved"));
                driver = next;
            }
            driver.Collect(sim, pending);
            sim.Step(pending);
            pending.RemoveAll(c => c.ExecTick < sim.Tick);
        }
        return sim.ComputeStateHash();
    }

    /// <summary>Plays seeds from <paramref name="first"/> until one shows the unit built and its role at work (balance values move single games, so no test hangs on one seed).
    /// Never more than <paramref name="max"/> alive in any of them.</summary>
    public static void ShowsUp(Action<string> log, AiSide a, AiSide b, int first, int ticks, string unit, string role, int max, int tries = 16)
    {
        bool built = false, worked = false;   // S74: over all games seen, not in the same one (a role with two types may do its job with the other)
        for (int seed = first; seed < first + tries; seed++)
        {
            Result r = Play(a, b, Biome.GlassCoast, (ulong)seed, ticks, [unit], [role]);
            log($"{unit} seed {seed}: most {r.Most[unit]}, jobs {r.Jobs[role]}, ticks {r.Ticks}");
            Assert.InRange(r.Most[unit], 0, max);
            built |= r.Most[unit] > 0; worked |= r.Jobs[role] > 0;
            if (built && worked) return;
        }
        Assert.Fail($"{unit} never built and at work in {tries} games");
    }

    private static int Alive(Simulation sim, byte me, string id)
    {
        int n = 0, b = SimRules.IndexOf(R.Buildings, id, x => x.Id), v = SimRules.IndexOf(R.Vehicles, id, x => x.Id), f = SimRules.IndexOf(R.Infantry, id, x => x.Id);
        if (b >= 0) { for (int i = 1; i < sim.Buildings.Capacity; i++) if (sim.Buildings.Slots.IsIndexAlive(i) && sim.Buildings.Player[i] == me && sim.Buildings.TypeIndex[i] == b) n++; }
        else if (v >= 0) { for (int i = 1; i < sim.Units.Capacity; i++) if (sim.Units.Slots.IsIndexAlive(i) && sim.Units.Player[i] == me && sim.Units.TypeIndex[i] == v) n++; }
        else for (int i = 1; i < sim.Infantry.Capacity; i++) if (sim.Infantry.Slots.IsIndexAlive(i) && sim.Infantry.Player[i] == me && sim.Infantry.TypeIndex[i] == f) n++;
        return n;
    }
}
