// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using System.Net;
using Rts.Data;
using Rts.Tools;

namespace Rts.Tools.Tests;

/// <summary>M9-16: `lan host` and `lan join` play one match as two peers over real UDP on 127.0.0.1, and refuse bad arguments.</summary>
[Collection("ToolsConsole")]
public sealed class LanPeerTests
{
    private static int Run(string[] args) => Cli.Run(args);

    [Fact]
    public async Task A_host_and_a_joiner_play_600_ticks_over_udp_and_agree()
    {
        string rulesDir = RulesLocator.FindRulesDir(AppContext.BaseDirectory)!;
        var rulesHost = RulesLoader.Load(rulesDir);
        var rulesJoin = RulesLoader.Load(rulesDir);
        var tiers = DifficultyLoader.Load(DifficultyLoader.PathBesideRules(rulesDir));
        var port = new TaskCompletionSource<int>(TaskCreationOptions.RunContinuationsAsynchronously);
        var hostLog = new StringWriter();
        var joinLog = new StringWriter();

        // generous caps (CI runners stall for seconds): the match itself needs about 30 s of real time
        var host = Task.Run(() => LanPeer.RunHost(
            new LanHostOptions(2, 600, 3, 3, 3, 0, IPAddress.Loopback, 120, false, OnListening: p => port.TrySetResult(p)),
            rulesHost.Sim, rulesHost.RulesHash, tiers, hostLog));
        int hostPort = await port.Task.WaitAsync(TimeSpan.FromSeconds(120));
        var join = Task.Run(() => LanPeer.RunJoin(
            new LanJoinOptions(new IPEndPoint(IPAddress.Loopback, hostPort), false, null, 600, null, 2, null, 120),
            rulesJoin.Sim, rulesJoin.RulesHash, tiers, joinLog));
        LanPeerResult hr = await host.WaitAsync(TimeSpan.FromSeconds(300));
        LanPeerResult jr = await join.WaitAsync(TimeSpan.FromSeconds(300));

        string text = hostLog + "\n" + joinLog;
        Assert.True(hr.ExitCode == 0 && jr.ExitCode == 0, text + hr.ResultLine + "\n" + jr.ResultLine);
        string h = hr.ResultLine, j = jr.ResultLine;
        Assert.StartsWith("LAN RESULT role=host peer=0 ticks=600 finished=true", h);
        Assert.StartsWith("LAN RESULT role=join peer=1 ticks=600 finished=true", j);
        Assert.Contains("desyncs=0", h);
        Assert.Contains("desyncs=0", j);
        Assert.Contains("replay=ok", h);
        Assert.Equal(Field(h, "final"), Field(j, "final"));
        Assert.Equal("37", Field(h, "hashes"));   // 600 / 16 hashes from the one client
        Assert.Equal(Field(h, "hashes"), Field(j, "hashes"));
    }

    private static string Field(string line, string name) =>
        line.Split(' ').First(p => p.StartsWith(name + "=", StringComparison.Ordinal))[(name.Length + 1)..];

    [Theory]
    [InlineData("host", "--players", "5")]
    [InlineData("host", "--players", "1")]
    [InlineData("host", "--delay", "1")]
    [InlineData("host", "--tier", "6")]
    [InlineData("host", "--ticks", "0")]
    [InlineData("host", "--bind", "not-an-ip")]
    [InlineData("host", "--bogus", "1")]
    [InlineData("join", "--host", "127.0.0.1:99999")]
    [InlineData("join", "--host", "")]
    public void Bad_host_and_join_arguments_exit_2(string sub, string key, string value)
    {
        Assert.Equal(2, Run(["lan", sub, key, value]));
    }

    [Fact]
    public void Join_needs_exactly_one_of_host_and_discover()
    {
        Assert.Equal(2, Run(["lan", "join"]));
        Assert.Equal(2, Run(["lan", "join", "--ticks", "100"]));
        Assert.Equal(2, Run(["lan", "join", "--host", "127.0.0.1", "--discover"]));
    }

    [Fact]
    public void Join_validates_its_optional_match_settings()
    {
        Assert.Equal(2, Run(["lan", "join", "--host", "127.0.0.1", "--players", "9"]));
        Assert.Equal(2, Run(["lan", "join", "--host", "127.0.0.1", "--delay", "7"]));
        Assert.Equal(2, Run(["lan", "join", "--host", "127.0.0.1", "--seed", "0"]));
    }

    [Theory]
    [InlineData("192.168.1.20", "192.168.1.20", 47270)]
    [InlineData("10.0.0.5:5000", "10.0.0.5", 5000)]
    public void Host_addresses_parse(string text, string ip, int port)
    {
        Assert.True(LanCommands.TryParseHost(text, out IPEndPoint? ep));
        Assert.Equal(new IPEndPoint(IPAddress.Parse(ip), port), ep);
    }

    [Theory]
    [InlineData("")]
    [InlineData("1.2.3.4:0")]
    [InlineData("1.2.3.4:abc")]
    [InlineData(":5000")]
    public void Bad_host_addresses_do_not_parse(string text)
    {
        Assert.False(LanCommands.TryParseHost(text, out _));
    }

    [Fact]
    public void A_joiner_with_other_rules_is_refused_with_the_reason()
    {
        string rulesDir = RulesLocator.FindRulesDir(AppContext.BaseDirectory)!;
        var rules = RulesLoader.Load(rulesDir);
        string? why = LanPeer.CheckHello(LanPeer.MakeHello(rules.RulesHash ^ 1), rules.RulesHash);
        Assert.NotNull(why);
        Assert.Contains("Game data differs", why);
        Assert.Null(LanPeer.CheckHello(LanPeer.MakeHello(rules.RulesHash), rules.RulesHash));
    }
}
