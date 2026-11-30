// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Game.Archive;
using Rts.Game.Campaign;
using Rts.Game.Screens;
using Rts.Scripting;

namespace Rts.Game.Tests.Campaign;

/// <summary>C-03: choice points. A slot's alternative mission, either option meeting a later requirement, the lock on win, the progress table and choice_label.</summary>
public sealed class C03ChoiceTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "rts_c03_" + Guid.NewGuid().ToString("N"));

    public C03ChoiceTests() => Directory.CreateDirectory(_dir);

    public void Dispose()
    {
        if (Directory.Exists(_dir)) Directory.Delete(_dir, recursive: true);
    }

    private string Data => Path.Combine(_dir, "data");

    private const string CampaignText = """
        [campaign]
        faction = "authority"
        title_key = "campaign.authority.title"

        [[missions]]
        id = "c_01"

        [[missions]]
        id = "c_02"
        requires = ["c_01"]
        alternative = "c_02b"
        choice_prompt = "Storm the shaft now, or seal it and wait?"

        [[missions]]
        id = "c_03"
        requires = ["c_02"]
        """;

    private static string MissionText(string title, string? label, string? next) => $$"""
        [mission]
        title = "{{title}}"
        map = "m.map.toml"
        script = "mission.lua"
        briefing = "briefing.md"
        seed = 1
        schema = 2
        act = 2
        faction = "authority"
        {{(next == null ? "" : $"next = \"{next}\"")}}
        {{(label == null ? "" : $"choice_label = \"{label}\"")}}

        [starts_with]
        tech = ["auth_power"]

        [unlocks_on_win]
        tech = ["auth_scraper"]

        [[players]]
        slot = 0
        name = "Authority"
        role = "human"
        team = 0
        cash = 100

        [[players]]
        slot = 1
        name = "Directorate"
        role = "ai"
        team = 1
        cash = 100
        faction = "directorate"
        """;

    private CampaignService Fixture(string campaign = CampaignText, bool withAlternative = true)
    {
        Directory.CreateDirectory(Path.Combine(Data, "campaigns"));
        File.WriteAllText(Path.Combine(Data, "campaigns", "authority.toml"), campaign);
        void Mission(string id, string title, string? label, string? next)
        {
            string f = Path.Combine(Data, "missions", id);
            Directory.CreateDirectory(f);
            File.WriteAllText(Path.Combine(f, "mission.toml"), MissionText(title, label, next));
        }

        Mission("c_01", "First", null, "c_02");
        Mission("c_02", "Storm It", "Storm the shaft now.", "c_03");
        if (withAlternative) Mission("c_02b", "Seal It", "Seal the shaft and starve it.", "c_03");
        Mission("c_03", "Third", null, null);
        return new CampaignService(Data, Path.Combine(_dir, "profile"), new ArchiveProgress(), Path.Combine(_dir, "archive.toml"));
    }

    [Fact]
    public void Parse_reads_alternative_and_prompt()
    {
        CampaignDef def = CampaignDef.Parse(CampaignText);
        CampaignMission slot = def.Missions[1];
        Assert.Equal("c_02b", slot.Alternative);
        Assert.Equal("Storm the shaft now, or seal it and wait?", slot.ChoicePrompt);
        Assert.Null(def.Missions[0].Alternative);
        Assert.Null(def.Missions[0].ChoicePrompt);
        Assert.Same(slot, def.SlotOf("c_02b"));
        Assert.Same(slot, def.SlotOf("c_02"));
        Assert.Null(def.SlotOf("nope"));
    }

    [Fact]
    public void Parse_rejects_bad_choice_entries()
    {
        string head = "[campaign]\nfaction = \"authority\"\n[[missions]]\nid = \"a\"\n";
        Assert.Contains("itself", Assert.Throws<InvalidDataException>(() => CampaignDef.Parse(head + "alternative = \"a\"\n")).Message);
        Assert.Contains("choice_prompt", Assert.Throws<InvalidDataException>(() => CampaignDef.Parse(head + "choice_prompt = \"x\"\n")).Message);
        Assert.Contains("own", Assert.Throws<InvalidDataException>(() => CampaignDef.Parse(head + "alternative = \"b\"\n[[missions]]\nid = \"b\"\n")).Message);
        Assert.Contains("two missions", Assert.Throws<InvalidDataException>(() => CampaignDef.Parse(head + "alternative = \"x\"\n[[missions]]\nid = \"b\"\nalternative = \"x\"\n")).Message);
        Assert.Throws<InvalidDataException>(() => CampaignDef.Parse(head + "alternative = \"\"\n"));
        Assert.Throws<InvalidDataException>(() => CampaignDef.Parse(head + "alternative = \"b\"\nchoice_prompt = 3\n"));
    }

    [Fact]
    public void Either_option_meets_a_later_requirement()
    {
        CampaignService svc = Fixture();
        CampaignDef def = svc.Campaign("authority");
        CampaignProgress p = CampaignProgress.New("authority").WithWin("c_01", 3, Array.Empty<string>());
        Assert.False(def.IsMissionAvailable("c_03", p));
        Assert.True(def.IsMissionAvailable("c_02", p));
        Assert.True(def.IsMissionAvailable("c_02b", p));
        Assert.True(def.IsMissionAvailable("c_03", p.WithWin("c_02", 3, Array.Empty<string>(), "c_02")));
        Assert.True(def.IsMissionAvailable("c_03", p.WithWin("c_02b", 3, Array.Empty<string>(), "c_02")));
    }

    [Fact]
    public void Alternative_is_locked_until_the_slot_requirements_are_met()
    {
        CampaignService svc = Fixture();
        Assert.Equal(CampaignMissionState.Locked, svc.StateOf("authority", "c_02b", CampaignProgress.New("authority")));
    }

    [Fact]
    public void Winning_one_option_locks_the_other_and_allows_replay()
    {
        CampaignService svc = Fixture();
        svc.RecordWin("authority", "c_01", 2);
        Assert.Equal(CampaignMissionState.Next, svc.StateOf("authority", "c_02", svc.Progress("authority")));
        Assert.Equal(CampaignMissionState.Next, svc.StateOf("authority", "c_02b", svc.Progress("authority")));

        CampaignProgress after = svc.RecordWin("authority", "c_02b", 3);
        Assert.Equal("c_02b", after.ChoiceOf("c_02"));
        Assert.Contains("scraper", string.Join(",", after.TechSet));   // the alternative's own unlocks_on_win
        Assert.Equal(CampaignMissionState.Completed, svc.StateOf("authority", "c_02b", after));
        Assert.Equal(CampaignMissionState.NotTaken, svc.StateOf("authority", "c_02", after));
        Assert.Equal(CampaignMissionState.Next, svc.StateOf("authority", "c_03", after));

        var ex = Assert.Throws<InvalidOperationException>(() => svc.Start("unused", "authority", "c_02", 3));
        Assert.Contains("not taken", ex.Message);
        Assert.Throws<InvalidOperationException>(() => svc.RecordWin("authority", "c_02", 3));
        Assert.Equal("c_02b", svc.Progress("authority").ChoiceOf("c_02"));   // unchanged

        // Replaying the won one stays allowed and keeps the decision.
        CampaignProgress again = svc.RecordWin("authority", "c_02b", 4);
        Assert.Equal("c_02b", again.ChoiceOf("c_02"));
        Assert.Equal(4, again.Difficulty["c_02b"]);
        Assert.Equal(1, again.Completed.Count(x => x == "c_02b"));
    }

    [Fact]
    public void Rows_show_one_entry_per_slot_with_the_slot_state()
    {
        CampaignService svc = Fixture();
        svc.RecordWin("authority", "c_01", 2);
        Assert.Equal(new[] { "c_01", "c_02", "c_03" }, svc.Missions("authority").Select(m => m.Id));
        Assert.Equal(CampaignMissionState.Next, svc.Missions("authority")[1].State);
        svc.RecordWin("authority", "c_02b", 2);
        CampaignMissionEntry slot = svc.Missions("authority")[1];
        Assert.Equal(CampaignMissionState.Completed, slot.State);
        Assert.Equal("c_02b", slot.Won);
        MissionSelectRow row = MissionSelectModel.Build(svc, Data, "authority")[1];
        Assert.Equal("Seal It", row.Title);   // a decided slot shows the won mission
        Assert.True(row.IsChoice);
    }

    [Fact]
    public void Choice_model_lists_both_options_and_marks_the_untaken_one()
    {
        CampaignService svc = Fixture();
        svc.RecordWin("authority", "c_01", 2);
        ChoiceModel open = ChoiceModel.Build(svc, Data, "authority", "c_02");
        Assert.True(open.Open);
        Assert.Equal("Storm the shaft now, or seal it and wait?", open.Prompt);
        Assert.Equal(new[] { "c_02", "c_02b" }, open.Options.Select(o => o.Id));
        Assert.Equal("Storm It: Storm the shaft now.", open.Options[0].Text);
        Assert.Equal("Seal It: Seal the shaft and starve it.", open.Options[1].Text);
        Assert.All(open.Options, o => Assert.True(o.CanStart));

        svc.RecordWin("authority", "c_02", 2);
        ChoiceModel decided = ChoiceModel.Build(svc, Data, "authority", "c_02");
        Assert.False(decided.Open);
        Assert.True(decided.Options[0].CanStart);
        Assert.False(decided.Options[1].CanStart);
        Assert.EndsWith("[not taken]", decided.Options[1].Text);
        Assert.All(decided.PromptLines(20), l => Assert.True(l.Length <= 20));
        Assert.Throws<InvalidOperationException>(() => ChoiceModel.Build(svc, Data, "authority", "c_01"));
    }

    [Fact]
    public void A_missing_alternative_folder_cannot_be_started_but_loads()
    {
        CampaignService svc = Fixture(withAlternative: false);
        svc.RecordWin("authority", "c_01", 2);
        ChoiceModel m = ChoiceModel.Build(svc, Data, "authority", "c_02");
        Assert.True(m.Options[0].CanStart);
        Assert.False(m.Options[1].CanStart);
    }

    [Fact]
    public void Progress_round_trips_with_the_choice_table()
    {
        CampaignProgress p = CampaignProgress.New("authority").WithWin("c_02b", 3, new[] { "x" }, "c_02");
        string text = p.ToToml();
        Assert.Contains("[choice]", text);
        Assert.Contains("\"c_02\" = \"c_02b\"", text);
        CampaignProgress back = CampaignProgress.Parse(text);
        Assert.Equal("c_02b", back.ChoiceOf("c_02"));
        Assert.Equal(p.Completed, back.Completed);
        Assert.Equal(text, back.ToToml());
        Assert.Equal(CampaignProgress.CurrentVersion, back.Version);
    }

    [Fact]
    public void Progress_without_the_choice_table_loads_and_writes_none()
    {
        string old = "version = 1\nfaction = \"authority\"\ncompleted = [\"c_01\"]\ntechSet = []\n\n[difficulty]\n\"c_01\" = 2\n";
        CampaignProgress p = CampaignProgress.Parse(old);
        Assert.Null(p.ChoiceOf("c_02"));
        Assert.DoesNotContain("[choice]", p.ToToml());
        Assert.DoesNotContain("[choice]", CampaignProgress.New("authority").WithWin("c_01", 2, Array.Empty<string>()).ToToml());
        // A bad entry is skipped with a warning, not fatal, when loaded tolerantly.
        string file = Path.Combine(_dir, "campaign_authority.toml");
        File.WriteAllText(file, old + "\n[choice]\n\"c_02\" = 5\n\"c_09\" = \"c_09b\"\n");
        (CampaignProgress t, IReadOnlyList<string> warnings) = CampaignProgress.LoadWithWarnings("authority", file);
        Assert.Single(warnings);
        Assert.Equal("c_09b", t.ChoiceOf("c_09"));
    }

    [Fact]
    public void Loader_reads_choice_label()
    {
        Fixture();
        Assert.Equal("Seal the shaft and starve it.", MissionLoader.Load(MissionLoader.FolderOf(Data, "c_02b")).ChoiceLabel);
        Assert.Null(MissionLoader.Load(MissionLoader.FolderOf(Data, "c_01")).ChoiceLabel);
    }

    [Fact]
    public void Loader_rejects_an_empty_choice_label_and_one_without_schema_2()
    {
        Fixture();
        string path = Path.Combine(Data, "missions", "c_01", "mission.toml");
        File.WriteAllText(path, MissionText("First", " ", "c_02"));
        Assert.Throws<InvalidDataException>(() => MissionLoader.Load(MissionLoader.FolderOf(Data, "c_01")));
        File.WriteAllText(path, MissionText("First", "x", "c_02").Replace("schema = 2", "", StringComparison.Ordinal).Replace("act = 2", "", StringComparison.Ordinal)
            .Replace("faction = \"authority\"\n", "", StringComparison.Ordinal).Replace("next = \"c_02\"", "", StringComparison.Ordinal)
            .Replace("[starts_with]", "[x]", StringComparison.Ordinal).Replace("[unlocks_on_win]", "[y]", StringComparison.Ordinal));
        Assert.Contains("schema = 2", Assert.Throws<InvalidDataException>(() => MissionLoader.Load(MissionLoader.FolderOf(Data, "c_01"))).Message);
    }
}
