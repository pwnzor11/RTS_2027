// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Scripting.Tests.M8_15;
using Rts.Sim;
using Rts.Sim.Core;
using Rts.Sim.Rules;

namespace Rts.Scripting.Tests.S49;

/// <summary>
/// S49 C-12 wave A: exp_07 "Convoy Weather" loads and runs at tiers 1, 3 and 5 without script errors or locale warnings, is wired into the campaign data,
/// keeps its allow-list, loses explicitly when a second tender goes down, when the squadron dies or when the squall line arrives, and its scripted escort walk wins.
/// </summary>
public sealed class S49Exp07Tests
{
    private const string Mission = "exp_07";

    private static int CountOf(Simulation s, byte player, string typeId)
    {
        int t = SimRules.IndexOf(s.Setup.Rules.Vehicles, typeId, v => v.Id);
        int n = 0;
        for (int i = 1; i < s.Units.Capacity; i++)
            if (s.Units.Slots.IsIndexAlive(i) && s.Units.Health[i] > 0 && s.Units.Player[i] == player && s.Units.TypeIndex[i] == t) n++;
        return n;
    }

    private static void Kill(Simulation s, string typeId, int count)
    {
        int t = SimRules.IndexOf(s.Setup.Rules.Vehicles, typeId, v => v.Id);
        for (int i = 1; i < s.Units.Capacity && count > 0; i++)
            if (s.Units.Slots.IsIndexAlive(i) && s.Units.Player[i] == 0 && s.Units.Health[i] > 0 && s.Units.TypeIndex[i] == t) { s.Units.Health[i] = 0; count--; }
    }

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
        Assert.Equal(new[] { "cliffs", "cape", "harbour" }, m.Host.VisibleObjectives.Select(o => o.Id));   // the cape-guns bonus is hidden
        Assert.True(m.Sim.Players.KeepAlive[1]);
        Assert.True(m.Sim.Players.KeepAlive[2]);
    }

    /// <summary>D-422 (S67): an idle player does not win exp_07 at tiers 1-3; the convoy only moves when it is sent, and the squall closes the coast.</summary>
    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void An_idle_player_does_not_win_at_tiers_1_to_3(int tier)
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, Mission);
        m.Host.SetDifficulty(tier);
        var bot = new MissionBot(m);
        bot.RunUntil(() => m.Host.Outcome != MissionOutcome.None, 12000, every: 20);
        Assert.Empty(m.Host.Errors);
        Assert.Equal(MissionOutcome.Lost, m.Host.Outcome);
    }

    /// <summary>D-422 (S67): a bare dash (the tenders sent north on a Move order, the escorts left at the start) does not win at tiers 1-3; the rocket crews on the cliffs sink the convoy unless it is escorted and the cliffs are fought.</summary>
    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void A_bare_tender_dash_without_escorts_does_not_win_at_tiers_1_to_3(int tier)
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, Mission);
        m.Host.SetDifficulty(tier);
        var bot = new MissionBot(m);
        Simulation s = m.Sim;
        int tender = SimRules.IndexOf(s.Setup.Rules.Vehicles, "exp_supply_tender", v => v.Id);
        var cmds = new List<Command>();
        for (int i = 1; i < s.Units.Capacity; i++)
            if (s.Units.Slots.IsIndexAlive(i) && s.Units.Player[i] == 0 && s.Units.TypeIndex[i] == tender)
                cmds.Add(new Command(s.Tick, 0, bot.NextSeq(), CommandKind.Move, s.Units.Slots.IdOf(i), default, new CellCoord(4, 12), (int)ActorKind.Vehicle));
        bot.Step(cmds);
        bot.RunUntil(() => m.Host.Outcome != MissionOutcome.None, 12000, every: 20);
        Assert.Empty(m.Host.Errors);
        Assert.Equal(MissionOutcome.Lost, m.Host.Outcome);
    }

    [Fact]
    public void The_mission_is_wired_into_the_campaign_data()
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, Mission);
        Assert.Equal("expedition", m.Def.Faction);
        Assert.Equal(2, m.Def.Act);
        Assert.Equal("exp_08", m.Def.Next[0]);
        Assert.Equal("glass_coast_e1.map.toml", m.Def.MapFile);
        Assert.Equal(new[] { "exp_minelayer", "exp_picket", "exp_up_sonar_nets" }, m.Def.UnlocksOnWin);   // Q5 (b): the reward upgrade is granted on win
        Assert.Equal(4, CountOf(m.Sim, 0, "exp_supply_tender"));
        Assert.Equal(2, CountOf(m.Sim, 0, "exp_destroyer"));
        Assert.Equal(2, CountOf(m.Sim, 0, "exp_launch"));
        Assert.Equal(2, CountOf(m.Sim, 1, "auth_howitzer"));
        Assert.True(CountOf(m.Sim, 2, "dir_rocket_truck") >= 5);
        string toml = File.ReadAllText(Path.Combine(TestData.DataDir, "campaigns", "expedition.toml"));
        string prevId = CampaignOrder.Previous(TestData.DataDir, Mission)!;
        Assert.Contains("id = \"exp_07\"\nrequires = [\"" + prevId + "\"]", toml.Replace("\r\n", "\n"));
        Assert.Equal("exp_08", CampaignOrder.Following(TestData.DataDir, Mission));
    }

    [Fact]
    public void The_allow_list_holds_every_upgrade_and_the_rewards_are_not_granted_yet()
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, Mission);
        HashSet<string> allow = m.Def.StartsWith.ToHashSet();
        foreach (string id in new[] { "exp_shipyard", "exp_destroyer", "exp_launch", "exp_up_veteran_drill" }) Assert.Contains(id, allow);
        Assert.DoesNotContain("exp_up_sonar_nets", allow);   // Q5 (b): gated up to and including its own mission
        foreach (string id in new[] { "exp_minelayer", "exp_picket" }) Assert.DoesNotContain(id, allow);
    }

    [Fact]
    public void Losing_a_second_tender_loses()
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, Mission);
        var bot = new MissionBot(m);
        bot.Idle(30);
        Kill(m.Sim, "exp_supply_tender", 1);
        bot.Idle(60);
        Assert.Equal(MissionOutcome.None, m.Host.Outcome);   // one tender may be lost
        Kill(m.Sim, "exp_supply_tender", 1);
        Assert.True(bot.RunUntil(() => m.Host.Outcome != MissionOutcome.None, 200, every: 5), bot.Diagnostics());
        Assert.Equal(MissionOutcome.Lost, m.Host.Outcome);
        Assert.Contains(m.Host.Messages, x => x.Text.Contains("second tender is lost"));
        Assert.Empty(m.Host.Errors);
    }

    [Fact]
    public void Losing_the_whole_squadron_loses()
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, Mission);
        var bot = new MissionBot(m);
        bot.Idle(10);
        Simulation s = m.Sim;
        for (int i = 1; i < s.Units.Capacity; i++)
            if (s.Units.Slots.IsIndexAlive(i) && s.Units.Player[i] == 0) s.Units.Health[i] = 0;
        Assert.True(bot.RunUntil(() => m.Host.Outcome != MissionOutcome.None || s.GameOver, 400, every: 5), bot.Diagnostics());
        Assert.True(s.GameOver);
        Assert.Equal(1, s.WinningTeam);   // the enemy team is kept alive
        Assert.Empty(m.Host.Errors);
    }

    [Fact]
    public void Idling_until_the_squall_loses()
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, Mission);
        m.Host.SetDifficulty(5);
        var bot = new MissionBot(m);
        Assert.True(bot.RunUntil(() => m.Host.Outcome != MissionOutcome.None, 9500, every: 20), bot.Diagnostics());
        Assert.Equal(MissionOutcome.Lost, m.Host.Outcome);
        Assert.Contains(m.Host.Messages, x => x.Text.Contains("squall has closed") || x.Text.Contains("second tender") || x.Text.Contains("squadron is lost"));
        Assert.Empty(m.Host.Errors);
    }

    [Fact]
    public void Voice_lines_are_text_only_and_do_not_error()
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, Mission);
        new MissionBot(m).Idle(5);
        Assert.NotEmpty(m.Host.Dialogue);
        Assert.All(m.Host.Dialogue, d => Assert.True(string.IsNullOrEmpty(d.Voice), d.Key));
        Assert.All(m.Host.Dialogue, d => Assert.DoesNotContain("[", d.Text));
        Assert.Empty(m.Host.Errors);
    }

    [Fact]
    public void The_briefing_and_lines_never_state_the_recall()
    {
        string dir = Path.Combine(TestData.DataDir, "missions", Mission);
        string text = (File.ReadAllText(Path.Combine(dir, "briefing.md")) + File.ReadAllText(Path.Combine(dir, "locale.toml"))).ToLowerInvariant();
        Assert.DoesNotContain("recall", text);
        Assert.DoesNotContain("orders to return", text);
        Assert.Contains("correspondence from home", text);   // the hint, nothing more (Q9 b)
    }

    [Theory]
    [InlineData(1)]
    [InlineData(3)]
    // Tier 5 is measured over 12 seeds (SeedSweepTests); its fixed seed may lose, so it only has to run cleanly (below).
    public void A_scripted_escort_brings_the_convoy_in(int tier)
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, Mission);
        WalkResult r = CampaignWalks.Play(Mission, tier, m);
        Assert.Null(r.Failure);
        Assert.Empty(r.Errors);
        Assert.Equal(0, r.LocaleWarnings);
        Assert.True(r.Won, r.Diagnostics);
        Assert.True(r.Tick < CampaignWalks.TickLimit(Mission), r.Diagnostics);
        Assert.Equal(ObjectiveStatus.Completed, m.Host.Objectives.Single(o => o.Id == "cliffs").Status);
        Assert.Equal(ObjectiveStatus.Completed, m.Host.Objectives.Single(o => o.Id == "harbour").Status);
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
