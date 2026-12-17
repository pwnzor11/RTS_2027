// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Scripting.Tests.M8_15;
using Rts.Sim;
using Rts.Sim.Core;
using Rts.Sim.Rules;

namespace Rts.Scripting.Tests.S49;

/// <summary>
/// S49 C-12 wave A: exp_10 "The Sealed Depot" loads and runs at tiers 1, 3 and 5 without script errors or locale warnings, starts without a base,
/// loses explicitly when the launch timer runs out or the whole party dies, keeps its allow-list, has no audio table (text only), and its scripted
/// bot walk wins.
/// </summary>
public sealed class S49Exp10Tests
{
    private const string Mission = "exp_10";

    [Theory]
    [InlineData(1)]
    [InlineData(3)]
    [InlineData(5)]
    public void The_script_runs_for_a_thousand_ticks_at_every_tier_without_errors(int tier)
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, Mission);
        m.Host.SetDifficulty(tier);
        new MissionBot(m).Idle(1000);
        Assert.Empty(m.Host.Errors);
        Assert.Empty(m.Def.Locale.Warnings);
        Assert.Equal(MissionOutcome.None, m.Host.Outcome);
        Assert.Equal(new[] { "reach", "breach", "stock", "out" }, m.Host.VisibleObjectives.Select(o => o.Id));   // the gantry bonus is hidden
        Assert.Contains(m.Host.Timers, t => t.Id == "launch");
        Assert.True(m.Sim.Players.KeepAlive[1]);
    }

    [Fact]
    public void The_mission_is_wired_into_the_campaign_data()
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, Mission);
        Assert.Equal("expedition", m.Def.Faction);
        Assert.Equal(3, m.Def.Act);
        Assert.Equal("exp_11", m.Def.Next[0]);
        Assert.Equal("glass_coast_e1.map.toml", m.Def.MapFile);
        Assert.Equal(0, m.Sim.Players.Cash[0]);
        Assert.Equal(new[] { "exp_barrage_lander", "exp_repair_hover" }, m.Def.UnlocksOnWin);
        var bot = new MissionBot(m);
        Assert.Equal(0, bot.Count("exp_landing_depot") + bot.Count("exp_command_ship"));   // no base, no ship
        Assert.Equal(5, bot.Count("exp_diver"));
        Assert.Equal(4, bot.Count("exp_ironbound"));
    }

    [Fact]
    public void The_allow_list_is_the_exp_03_kit_plus_its_unlocks_and_the_reward_is_not_in_it()
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, Mission);
        HashSet<string> allow = m.Def.StartsWith.ToHashSet();
        foreach (string id in new[] { "exp_pile_house", "exp_flight_deck", "exp_skyhook", "exp_core_hall", "exp_cruiser", "exp_carrier", "exp_ironbound", "exp_diver" }) Assert.Contains(id, allow);
        foreach (string id in new[] { "exp_barrage_lander", "exp_repair_hover" }) Assert.DoesNotContain(id, allow);
    }

    [Fact]
    public void Voice_lines_are_text_only_and_do_not_error()
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, Mission);
        new MissionBot(m).Idle(5);
        Assert.NotEmpty(m.Host.Dialogue);
        Assert.All(m.Host.Dialogue, d => Assert.True(string.IsNullOrEmpty(d.Voice), d.Key));
        Assert.All(m.Host.Dialogue, d => Assert.DoesNotContain("[", d.Text));   // every key resolves to text
        Assert.Empty(m.Host.Errors);
    }

    [Fact]
    public void Idling_loses_when_the_launch_leaves()
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, Mission);
        // the garrison's patrols would find the idle party first, so they are removed as they appear: only the launch timer is left to end it
        Simulation s = m.Sim;
        new MissionBot(m).RunUntil(() =>
        {
            for (int i = 1; i < s.Infantry.Capacity; i++)
                if (s.Infantry.Slots.IsIndexAlive(i) && s.Infantry.Player[i] == 1) s.Infantry.Health[i] = 0;
            for (int i = 1; i < s.Units.Capacity; i++)
                if (s.Units.Slots.IsIndexAlive(i) && s.Units.Player[i] == 1) s.Units.Health[i] = 0;
            return m.Host.Outcome != MissionOutcome.None;
        }, 9000, every: 20);
        Assert.Empty(m.Host.Errors);
        Assert.Equal(MissionOutcome.Lost, m.Host.Outcome);
        Assert.Equal(ObjectiveStatus.Failed, m.Host.Objectives.Single(o => o.Id == "breach").Status);
        Assert.Contains(m.Host.Messages, x => x.Text.Contains("launch has gone"));
    }

    [Fact]
    public void Losing_the_whole_party_loses_explicitly()
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, Mission);
        var bot = new MissionBot(m);
        bot.Idle(10);
        Simulation s = m.Sim;
        for (int i = 1; i < s.Infantry.Capacity; i++)
            if (s.Infantry.Slots.IsIndexAlive(i) && s.Infantry.Player[i] == 0) s.Infantry.Health[i] = 0;
        for (int i = 1; i < s.Units.Capacity; i++)
            if (s.Units.Slots.IsIndexAlive(i) && s.Units.Player[i] == 0) s.Units.Health[i] = 0;
        Assert.True(bot.RunUntil(() => m.Host.Outcome != MissionOutcome.None, 400, every: 5), bot.Diagnostics());
        Assert.Equal(MissionOutcome.Lost, m.Host.Outcome);
        Assert.Empty(m.Host.Errors);
    }

    /// <summary>PT-23 / PT-36: the Ironbound that never leave the beach do not count; the stock alone does not win the launch.</summary>
    [Fact]
    public void Troopers_that_never_go_up_do_not_bring_the_party_home()
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, Mission);
        m.Host.SetDifficulty(1);
        var bot = new MissionBot(m);
        Simulation s = m.Sim;
        int diver = SimRules.IndexOf(s.Setup.Rules.Infantry, "exp_diver", x => x.Id);
        int wall = SimRules.IndexOf(s.Setup.Rules.Buildings, "auth_wall", x => x.Id);
        EntityId hatch = default;
        for (int i = 1; i < s.Buildings.Capacity; i++)
            if (s.Buildings.Slots.IsIndexAlive(i) && s.Buildings.Player[i] == 1 && s.Buildings.TypeIndex[i] == wall && s.Buildings.Cell[i] == new CellCoord(68, 66))
                hatch = s.Buildings.Slots.IdOf(i);
        var divers = new List<EntityId>();
        for (int i = 1; i < s.Infantry.Capacity; i++)
            if (s.Infantry.Slots.IsIndexAlive(i) && s.Infantry.Player[i] == 0 && s.Infantry.TypeIndex[i] == diver) divers.Add(s.Infantry.Slots.IdOf(i));
        Assert.NotEqual(default, hatch);
        Assert.Equal(5, divers.Count);

        bot.Step(divers.Select(d => new Command(s.Tick, 0, bot.NextSeq(), CommandKind.Attack, d, hatch, new CellCoord(68, 66), (int)ActorKind.Infantry | ((int)ActorKind.Building << 8))).ToList());
        Assert.True(bot.RunUntil(() => bot.Done("breach"), 6000, every: 10), bot.Diagnostics());
        foreach (EntityId d in divers) bot.Send(CommandKind.Move, d, new CellCoord(68, 69), (int)ActorKind.Infantry);
        Assert.True(bot.RunUntil(() => bot.Done("stock"), 6000, every: 10), bot.Diagnostics());

        // the Ironbound stayed on the beach: the stock is out, but nobody who went up is back
        Assert.False(bot.Done("out"), bot.Diagnostics());
        Assert.Empty(m.Host.Errors);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(3)]
    // Tier 5 is measured over 12 seeds (SeedSweepTests); its fixed seed may lose, so it only has to run cleanly (below).
    public void A_bot_blows_the_hatch_holds_the_hall_and_comes_home(int tier)
    {
        WalkResult r = CampaignWalks.Play(Mission, tier, MissionSession.Create(TestData.DataDir, Mission));
        Assert.Null(r.Failure);
        Assert.Empty(r.Errors);
        Assert.Equal(0, r.LocaleWarnings);
        Assert.True(r.Won, r.Diagnostics);
        Assert.True(r.Tick < CampaignWalks.TickLimit(Mission), r.Diagnostics);
    }

    [Fact]
    public void Tier_5_runs_cleanly()
    {
        WalkResult r = CampaignWalks.Play(Mission, 5, MissionSession.Create(TestData.DataDir, Mission));
        Assert.Null(r.Failure);
        Assert.Empty(r.Errors);
        Assert.Equal(0, r.LocaleWarnings);
    }
}
