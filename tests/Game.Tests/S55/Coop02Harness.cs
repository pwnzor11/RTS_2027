// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Data;
using Rts.Game.Campaign;
using Rts.Game.Lan;
using Rts.Game.Lan.Lobby;
using Rts.Net;
using Rts.Net.Loopback;

namespace Rts.Game.Tests.S55;

/// <summary>
/// C-04-02: a campaign mission over LAN in one process: a host (peer 0) and a guest (peer 1), both commanding the mission's human
/// player, each a real <see cref="LanSession"/>. The host builds the <see cref="MissionSetupData"/> from ITS progress record; the guest gets
/// only the encoded Start blob (as the lobby delivers it) and builds the mission from that. Virtual clock, iteration caps (T-12).
/// </summary>
internal sealed class Coop02Harness : IDisposable
{
    public const int Peers = 2;

    public static readonly string RulesDir = RulesLocator.FindRulesDir(AppContext.BaseDirectory) ?? throw new InvalidOperationException("data/rules not found");
    public static string DataDir => Path.GetFullPath(Path.Combine(RulesDir, ".."));

    public readonly string Folder = Path.Combine(Path.GetTempPath(), "rts_coop02_" + Guid.NewGuid().ToString("N"));
    public readonly LoopbackNetwork Net;
    public readonly MissionSetupData Setup;
    public readonly byte[] Blob;
    public readonly LanSession[] Sessions = new LanSession[Peers];
    public long Now;

    public Coop02Harness(string missionId, int tier, CampaignProgress hostProgress, ulong seed = 7, int latencyMs = 20, int jitterMs = 10,
        int lossPercent = 5, int hostAiTier = 0)
    {
        Directory.CreateDirectory(Folder);
        Net = new LoopbackNetwork(seed) { LatencyMs = latencyMs, JitterMs = jitterMs, UnreliableLossPercent = lossPercent };
        INetTransport[] transports = [Net.Host, Net.AddClient()];
        var peerSlots = new Dictionary<int, int> { [0] = 0, [1] = 0 };   // shared control: both commanders on the human player
        var names = new Dictionary<int, string> { [0] = "Hana", [1] = "Ivo" };
        Setup = MissionSetupData.ForHost(DataDir, missionId, tier, hostProgress, seed, peerSlots, Array.Empty<int>(), names);
        Blob = SetupCodec.Encode(Setup);
        for (int peer = 0; peer < Peers; peer++)
        {
            // the host uses its own record; the guest only ever sees the decoded blob
            MissionSetupData mine = peer == 0 ? Setup : SetupCodec.DecodeMission((byte[])Blob.Clone());
            string own = Path.Combine(Folder, "peer" + peer);
            Sessions[peer] = new LanSession(mine.ToMatch(transports[peer], peer == 0, peer), RulesDir,
                new LanSessionOptions(null, Path.Combine(own, "lan_last.rpl"), Path.Combine(own, "desync")));
        }
        if (hostAiTier > 0) Host.AddHostAi(0, hostAiTier);
    }

    public LanSession Host => Sessions[0];

    public LanSession Guest => Sessions[1];

    public void Advance(long stepUs = 10_000)
    {
        Now += stepUs;
        foreach (LanSession s in Sessions) s.Update(Now);
    }

    public void RunUntil(Func<bool> until, int maxIterations = 400_000)
    {
        for (int i = 0; i < maxIterations; i++)
        {
            if (until()) return;
            Advance();
        }
        Assert.Fail($"condition not reached after {maxIterations} iterations (host tick {Host.Tick})");
    }

    public void RunToTick(int tick)
    {
        Host.Host!.EndTick = tick;
        RunUntil(() => Sessions.All(s => s.Tick >= tick));
    }

    public ulong HashOf(int peer) => Sessions[peer].Source.Sim.ComputeStateHash();

    public void Dispose()
    {
        foreach (LanSession s in Sessions) s?.Dispose();
        try { Directory.Delete(Folder, recursive: true); }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }
}
