// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Data;
using Rts.Llm;
using Rts.Sim;
using Rts.Sim.Core;
using Rts.Sim.Rules;

namespace Llm.Tests.S56;

public class S56RandomOpenerTests
{
    private static OpenerDef Opener(string id, Faction f) => new(id, f, id + " title", id + " summary", new[] { "auth_conyard" }, 1000, 400, 400, 200);

    private static readonly OpenerCatalog Catalog = new(new[]
    {
        Opener("a", Faction.Authority), Opener("b", Faction.Authority), Opener("c", Faction.Authority), Opener("d", Faction.Authority),
        Opener("x", Faction.Directorate),
    });

    /// <summary>Plays <paramref name="ticks"/> ticks polling every tick; returns (tick, command arg) of every plan command and the directive ticks.</summary>
    private static (List<(int Tick, int Arg)> Plans, List<int> DirectiveTicks) Play(ulong seed, int ticks, bool openersOnly, bool openers = true)
    {
        Simulation sim = SummaryRig.Sim();
        sim.PlaceBuilding(0, SummaryRig.Building("auth_conyard"), new CellCoord(5, 5));
        sim.SpawnInfantry(1, SummaryRig.Infantry("dir_conscript"), new CellCoord(50, 50));
        var src = new RandomCommanderSource(seed, 64) { Openers = openers ? Catalog : null, OpenersOnly = openersOnly };
        var plans = new List<(int, int)>();
        var directives = new List<int>();
        ushort seq = 0;
        var cmds = new List<Command>();
        for (int i = 0; i < ticks; i++)
        {
            SummaryRig.Run(sim, 1);
            if (src.Poll(sim.ViewFor(0), out _, out _)) directives.Add(sim.Tick);
            cmds.Clear();
            if (src.TakePlanCommand(sim.Tick + 2, 0, ref seq, cmds)) plans.Add((sim.Tick, cmds[0].Arg));
        }
        return (plans, directives);
    }

    [Fact]
    public void SameSeedGivesTheSamePicks()
    {
        var one = Play(11, 7400, openersOnly: true);
        var two = Play(11, 7400, openersOnly: true);
        Assert.Equal(one.Plans, two.Plans);
        Assert.Equal(2, one.Plans.Count);
    }

    [Fact]
    public void FirstPickAtTickOneAndRepickAtMinuteSixWithADifferentOpener()
    {
        var r = Play(5, 7400, openersOnly: true);
        Assert.Equal(1, r.Plans[0].Tick);   // the first poll
        Assert.InRange(r.Plans[1].Tick, 7200, 7210);
        Assert.NotEqual(BuildPlanCodec.Unpack(r.Plans[0].Arg).Opener, BuildPlanCodec.Unpack(r.Plans[1].Arg).Opener);
        foreach (var p in r.Plans) Assert.InRange(BuildPlanCodec.Unpack(p.Arg).Opener, 0, 3);   // the faction's four, never the Directorate's
    }

    [Fact]
    public void DifferentSeedsGiveDifferentPicks()
    {
        var picks = new HashSet<int>();
        for (ulong seed = 1; seed <= 12; seed++) picks.Add(Play(seed, 5, openersOnly: true).Plans[0].Arg);
        Assert.True(picks.Count > 3, "twelve seeds should reach several openers and tempos");
    }

    [Fact]
    public void OpenersOnlySendsNoDirectivesAndOpenersLeaveTheDirectiveStreamAlone()
    {
        Assert.Empty(Play(3, 1300, openersOnly: true).DirectiveTicks);
        var with = Play(3, 1300, openersOnly: false, openers: true);
        var without = Play(3, 1300, openersOnly: false, openers: false);
        Assert.Equal(new[] { 600, 1200 }, with.DirectiveTicks);
        Assert.Equal(without.DirectiveTicks, with.DirectiveTicks);
        Assert.Empty(without.Plans);
    }

    [Fact]
    public void NoOpenersForTheFactionMeansNoPick()
    {
        Simulation sim = SummaryRig.Sim();
        var src = new RandomCommanderSource(1, 64) { Openers = Catalog, OpenerFaction = Faction.Expedition, OpenersOnly = true };
        SummaryRig.Run(sim, 2);
        src.Poll(sim.ViewFor(0), out _, out _);
        ushort seq = 0;
        Assert.False(src.TakePlanCommand(10, 0, ref seq, new List<Command>()));
    }
}
