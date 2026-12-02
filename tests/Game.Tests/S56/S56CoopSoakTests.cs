// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Game.Campaign;
using Rts.Game.Tests.S55;
using Rts.Sim.Core;
using Rts.Sim.Rules;

namespace Rts.Game.Tests.S56;

/// <summary>
/// C-04-06: one co-op loopback soak per campaign faction. Host and guest share the mission's human slot, the AI plays that slot,
/// the network drops packets, and the guest gives orders while the mission runs (same shape as the C-04-02 soak).
/// </summary>
public class S56CoopSoakTests
{
    [Theory]
    [InlineData("auth_01", "authority")]
    [InlineData("dir_01", "directorate")]
    [InlineData("lb_01", "left_behind")]
    [InlineData("exp_01", "expedition")]
    public void Two_peer_loopback_soak_with_the_ai_and_guest_orders_shows_no_desync(string missionId, string faction)
    {
        using var h = new Coop02Harness(missionId, 3, CampaignProgress.New(faction), seed: 13, latencyMs: 30, jitterMs: 20, lossPercent: 10, hostAiTier: 3);
        int guestOrders = 0;
        h.Guest.Stepped += (_, bundle) => guestOrders += bundle.Count(c => c.Player == 0 && c.Kind == CommandKind.Rally);
        for (int tick = 200; tick <= 1600; tick += 200)
        {
            h.RunToTick(tick);
            // the guest commander gives an order for the shared player too (a no-op rally of no factory)
            h.Guest.Source.Host.Outbox!(new Command(0, 0, 0, CommandKind.Rally, EntityId.None, EntityId.None, default, (int)ActorKind.Building));
        }
        h.RunToTick(1700);

        Assert.True(h.Guest.IsMission);
        Assert.Equal(missionId, h.Guest.MissionId);
        Assert.Equal(h.HashOf(0), h.HashOf(1));
        Assert.True(h.Host.HashesCompared >= 1600 / SimConstants.HashIntervalTicks - 2);
        Assert.Equal(0, h.Host.HashMismatches);
        Assert.True(guestOrders >= 7, $"guest orders stepped: {guestOrders}");
        Assert.Equal(0, h.Host.Host!.RejectedCommands);
        Assert.Equal(h.Host.MissionScript!.Objectives.Select(o => (o.Id, o.Status)), h.Guest.MissionScript!.Objectives.Select(o => (o.Id, o.Status)));
        Assert.Equal(h.Host.IsOver, h.Guest.IsOver);
        Assert.Equal(h.Host.MissionOutcome, h.Guest.MissionOutcome);
    }
}
