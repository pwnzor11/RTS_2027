// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Data;
using Rts.Game.Lan;
using Rts.Game.Lan.Lobby;
using Rts.Game.Screens;
using Rts.Net.Loopback;
using Rts.Sim.Map;
using Rts.Sim.Rules;

namespace Rts.Game.Tests.M9;

/// <summary>S63-LAN: the LAN lobby refuses an Expedition slot on a hand-made map without a landing coast (as the skirmish setup does),
/// and gives a generated map its ocean edge when an Expedition slot needs one.</summary>
public sealed class LobbyExpeditionTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "rts_lobby_exp_" + Guid.NewGuid().ToString("N"));
    private readonly string _rulesDir;
    private readonly string _mapsDir;
    private readonly string _userDir;

    public LobbyExpeditionTests()
    {
        _rulesDir = Path.Combine(_root, "rules");
        _mapsDir = Path.Combine(_root, "maps");
        _userDir = Path.Combine(_root, "user");
        Directory.CreateDirectory(_rulesDir);
        Directory.CreateDirectory(_mapsDir);
        Directory.CreateDirectory(_userDir);
    }

    public void Dispose()
    {
        try { Directory.Delete(_root, true); } catch (IOException) { }
    }

    private static string Save(string path, OceanEdges ocean)
    {
        (MapData map, MapMeta meta) = MapGenerator.GenerateWithMeta(new MapGenParams(Biome.RustBelt, MapSize.Small, 2, 7, null, ocean));
        MapFile.Save(map, meta, path);
        return path;
    }

    private LobbyHost Host(LobbyMap map, bool withRulesDir = true)
    {
        var net = new LoopbackNetwork(3);
        var host = new LobbyHost(net.Host, "Hosty", 1UL, "v", map, _userDir, Path.Combine(_userDir, "d"), () => 9, withRulesDir ? _rulesDir : null);
        host.SetSlotKind(1, SlotKind.Ai);
        host.UpdateSlot(1, s => s with { Team = 1 });
        return host;
    }

    private static void Expedition(LobbyHost host) => host.UpdateSlot(1, s => s with { Faction = Faction.Expedition });

    [Fact]
    public void CuratedMapWithoutALandingCoast_RefusesAnExpeditionSlot()
    {
        Save(Path.Combine(_mapsDir, "dry.map.toml"), OceanEdges.None);
        LobbyHost host = Host(new LobbyMap("dry.map.toml", 0, null));
        Assert.True(host.CanStart(out string? why), why);
        Expedition(host);
        Assert.False(host.CanStart(out why));
        Assert.Equal("Slot 2: the Overseas Expedition needs a map with a landing coast.", why);
        Assert.Null(host.Start(out string? startWhy));
        Assert.Equal(why, startWhy);
    }

    [Fact]
    public void CuratedMapWithALandingCoast_TakesAnExpeditionSlot()
    {
        Save(Path.Combine(_mapsDir, "wet.map.toml"), OceanEdges.North);
        LobbyHost host = Host(new LobbyMap("wet.map.toml", 0, null));
        Expedition(host);
        Assert.True(host.CanStart(out string? why), why);
    }

    [Fact]
    public void PlayersOwnMapWithoutALandingCoast_IsRefusedToo_EvenWithoutARulesFolder()
    {
        string path = Save(Path.Combine(_userDir, "mine.map.toml"), OceanEdges.None);
        ulong hash = ContentHash.OfBytes(File.ReadAllBytes(path));
        LobbyHost host = Host(new LobbyMap("mine.map.toml", hash, null), withRulesDir: false);
        Expedition(host);
        Assert.False(host.CanStart(out string? why));
        Assert.Equal("Slot 2: the Overseas Expedition needs a map with a landing coast.", why);
    }

    [Fact]
    public void ClosedExpeditionSlot_DoesNotBlockStart()
    {
        Save(Path.Combine(_mapsDir, "dry.map.toml"), OceanEdges.None);
        LobbyHost host = Host(new LobbyMap("dry.map.toml", 0, null));
        host.SetSlotKind(2, SlotKind.Closed);
        host.UpdateSlot(2, s => s with { Faction = Faction.Expedition });
        Assert.True(host.CanStart(out string? why), why);
    }

    [Theory]
    [InlineData(OceanEdges.None, true, OceanEdges.North)]
    [InlineData(OceanEdges.East | OceanEdges.West, true, OceanEdges.East | OceanEdges.West)]
    [InlineData(OceanEdges.None, false, OceanEdges.None)]
    public void GeneratedMap_GetsTheOceanEdgeAnExpeditionNeeds(OceanEdges chosen, bool expedition, OceanEdges expected)
    {
        var gen = new MapGenParams(Biome.RustBelt, MapSize.Small, 2, 7, null, chosen);
        LobbyHost host = Host(LobbyMap.FromGenerated(gen));
        if (expedition) Expedition(host);
        SetupData? setup = host.Preview(out string? why);
        Assert.True(setup is not null, why);
        Assert.Equal(expected, setup!.Map.Generated!.OceanEdges);
    }
}
