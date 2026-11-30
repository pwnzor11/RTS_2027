// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
namespace Rts.Scripting.Tests;

/// <summary>D-289: the optional <c>par_seconds</c> key of [mission] (60..36000, 0 = no par) and the shipped values.</summary>
public sealed class MissionParTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "rts_par_" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(_dir)) Directory.Delete(_dir, recursive: true);
    }

    private const string Players = "\n[[players]]\nslot = 0\nname = \"A\"\nrole = \"human\"\nteam = 0\ncash = 100\n";

    private MissionDef Load(string extraMission)
    {
        Directory.CreateDirectory(_dir);
        string toml = "[mission]\n" + extraMission + "title = \"T\"\nmap = \"m.map.toml\"\nscript = \"mission.lua\"\nbriefing = \"briefing.md\"\nseed = 1\n" + Players;
        File.WriteAllText(Path.Combine(_dir, "mission.toml"), toml);
        return MissionLoader.Load(_dir);
    }

    [Fact]
    public void A_mission_without_par_seconds_has_no_par()
    {
        Assert.Equal(0, Load("").ParSeconds);
    }

    [Fact]
    public void par_seconds_is_loaded()
    {
        Assert.Equal(480, Load("par_seconds = 480\n").ParSeconds);
    }

    [Theory]
    [InlineData(59)]
    [InlineData(36001)]
    [InlineData(0)]
    public void par_seconds_outside_60_to_36000_is_rejected(int value)
    {
        var e = Assert.Throws<InvalidDataException>(() => Load($"par_seconds = {value}\n"));
        Assert.Contains("par_seconds", e.Message);
    }

    [Fact]
    public void par_seconds_at_the_range_edges_is_accepted()
    {
        Assert.Equal(60, Load("par_seconds = 60\n").ParSeconds);
        Assert.Equal(36000, Load("par_seconds = 36000\n").ParSeconds);
    }

    [Fact]
    public void Every_shipped_mission_has_zero_or_a_par_in_range()
    {
        string missions = Path.Combine(TestData.DataDir, "missions");
        int withPar = 0;
        foreach (string folder in Directory.EnumerateDirectories(missions))
        {
            int par = MissionLoader.Load(folder).ParSeconds;
            Assert.True(par == 0 || par is >= 60 and <= 36000, $"{Path.GetFileName(folder)}: par {par}");
            if (par > 0) withPar++;
        }
        // S48 (C-12 wave 1): each new mission ships a placeholder par until its sweep; count the ones that exist so parallel packages do not collide.
        int s48 = new[] { "auth_05", "auth_06", "dir_05", "dir_06", "dir_08", "lb_05", "lb_06", "exp_05", "exp_06" }
            .Count(id => Directory.Exists(MissionLoader.FolderOf(TestData.DataDir, id)));
        int s49 = new[] { "lb_06", "auth_08", "auth_09", "auth_10", "auth_11", "auth_12", "dir_07", "dir_08", "dir_09", "dir_10", "dir_11", "dir_12", "lb_07", "lb_08", "lb_09", "lb_10", "lb_11", "lb_12", "exp_07", "exp_08", "exp_09", "exp_10", "exp_11", "exp_12" }.Count(id => id != "lb_06" && Directory.Exists(MissionLoader.FolderOf(TestData.DataDir, id)));   // S49 (C-12 acts 2-4): every new mission ships a par (placeholder until its sweep)
        int timers = new[] { "lb_10", "exp_11" }.Count(id => Directory.Exists(MissionLoader.FolderOf(TestData.DataDir, id)));   // s50: lb_10 and exp_11 end on a timer, so they have no par (D-289)
        int overlap = new[] { "dir_08" }.Count(id => Directory.Exists(MissionLoader.FolderOf(TestData.DataDir, id)));   // dir_08 is in both lists above (S48 wave 1 and S49)
        int s54 = new[] { "auth_11b", "dir_08b", "lb_11b", "exp_08b" }.Count(id => Directory.Exists(MissionLoader.FolderOf(TestData.DataDir, id)));   // S54: C-03 alternatives with a par (sw54, D-289); auth_08b, lb_08b, exp_11b and dir_11b end on their clocks or convoy schedule
        Assert.Equal(13 + s48 + s49 - overlap - timers + s54, withPar);   // S47: 12 measured pars plus auth_07 (sw47a); S48: plus the eight wave-1 pars (sw48b)
    }

    [Fact]
    public void The_timer_missions_have_no_par()
    {
        foreach (string id in new[] { "auth_02", "dir_03", "dir_04", "lb_03", "lb_10", "exp_11", "auth_08b", "lb_08b", "exp_11b", "dir_11b" })
            Assert.Equal(0, MissionLoader.Load(MissionLoader.FolderOf(TestData.DataDir, id)).ParSeconds);
    }

    [Fact]
    public void Shipped_pars_match_the_s37_suggestions()
    {
        var expected = new Dictionary<string, int>
        {
            ["auth_01"] = 480, ["auth_03"] = 540, ["auth_04"] = 540, ["dir_01"] = 300, ["dir_02"] = 1020, ["exp_01"] = 660,
            ["exp_02"] = 1020, ["exp_03"] = 900, ["exp_04"] = 1680, ["lb_01"] = 420, ["lb_02"] = 900, ["lb_04"] = 1260,
            // S48 wave 1 (sweep sw48b, D-289)
            ["auth_05"] = 240, ["auth_06"] = 720, ["dir_05"] = 300, ["dir_06"] = 1680, ["lb_05"] = 360, ["lb_06"] = 300, ["exp_05"] = 120, ["exp_06"] = 720,
            // S54 C-03 alternatives (sweep sw54, D-289)
            ["auth_11b"] = 240, ["dir_08b"] = 1320, ["lb_11b"] = 240, ["exp_08b"] = 660,
        };
        foreach ((string id, int par) in expected)
            Assert.Equal(par, MissionLoader.Load(MissionLoader.FolderOf(TestData.DataDir, id)).ParSeconds);
    }
}
