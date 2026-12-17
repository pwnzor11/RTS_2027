// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Game.Campaign;
using Rts.Game.Lan;
using Rts.Game.Lan.Lobby;
using Rts.Game.Sandbox;
using Rts.Scripting;
using Rts.Sim;
using Rts.Sim.Core;
using Rts.Sim.Rules;

namespace Rts.Game.Tests.S55;

/// <summary>C-04-02: campaign missions over LAN under shared control, built on every peer from the host's mission setup only.</summary>
public class Coop02MissionLanTests
{
    private static CampaignProgress FullAuthority() => new(CampaignProgress.CurrentVersion, "authority",
        ["auth_01", "auth_02", "auth_03"], new SortedDictionary<string, int>(StringComparer.Ordinal) { ["auth_01"] = 3, ["auth_02"] = 3, ["auth_03"] = 4 },
        ["auth_tank", "auth_turret"], new SortedDictionary<string, string>(StringComparer.Ordinal) { ["auth_08"] = "auth_08b" });

    private static bool Allowed(Simulation sim, byte player, string vehicleId)
    {
        IReadOnlyList<VehicleType> vehicles = sim.Setup.Rules.Vehicles;
        int index = -1;
        for (int i = 0; i < vehicles.Count; i++) if (vehicles[i].Id == vehicleId) index = i;
        Assert.True(index >= 0, vehicleId + " is not a vehicle");
        return sim.UnlockFilter?.Invoke(player, ProductionCategory.Vehicle, index) ?? true;
    }

    [Fact]
    public void The_guest_builds_the_host_progress_mission_from_the_blob_and_matches_the_host_whatever_its_own_progress()
    {
        CampaignProgress full = FullAuthority();
        CampaignProgress empty = CampaignProgress.New("authority");
        using var h = new Coop02Harness("auth_01", 3, full, lossPercent: 5);

        // S67 PT-77: auth_01 is won in the host's record, so its replay starts with the tech it had on first play (not the record's later tech)
        MissionDef def = MissionLoader.Load(MissionLoader.FolderOf(Coop02Harness.DataDir, "auth_01"));
        IReadOnlyList<string> hostStart = CampaignService.AllowListFor(def, CampaignService.CampaignTechAtStart(Coop02Harness.DataDir, "auth_01", "authority", full));
        Assert.DoesNotContain("auth_tank", hostStart);
        Assert.Equal(hostStart, h.Guest.MissionSetup!.StartTech!);
        Assert.False(Allowed(h.Guest.Source.Sim, 0, "auth_tank"));
        Assert.Equal(new[] { "auth_08b" }, h.Guest.MissionScript!.CampaignChoices);

        // a guest building from its own empty progress would start a different game
        MissionGame solo = MissionGame.CreateStarted(Coop02Harness.RulesDir, "auth_01", 3, [],
            CampaignService.WithAllowList(def, CampaignService.AllowListFor(def, empty)).Players[0].Tech);
        Assert.False(Allowed(solo.Sim, 0, "auth_tank"));

        for (int tick = 100; tick <= 400; tick += 100)
        {
            h.RunToTick(tick);
            Assert.Equal(h.HashOf(0), h.HashOf(1));
        }
        Assert.True(h.Host.HashesCompared > 0);
        Assert.Equal(0, h.Host.HashMismatches);
        Assert.True(h.Guest.IsMission);
        Assert.Equal("auth_01", h.Guest.MissionId);
        Assert.Null(h.Guest.Settings);
        Assert.Equal(0, h.Guest.LocalPlayer);
        Assert.Equal(0, h.Host.LocalPlayer);
    }

    [Fact]
    public void Two_peer_loopback_mission_soak_with_the_ai_on_the_shared_slot_and_guest_orders_shows_no_desync()
    {
        using var h = new Coop02Harness("auth_01", 3, CampaignProgress.New("authority"), seed: 13, latencyMs: 30, jitterMs: 20, lossPercent: 10, hostAiTier: 3);
        int guestOrders = 0;
        h.Guest.Stepped += (_, bundle) => guestOrders += bundle.Count(c => c.Player == 0 && c.Kind == CommandKind.Rally);
        for (int tick = 200; tick <= 1600; tick += 200)
        {
            h.RunToTick(tick);
            // the guest commander gives an order for the shared player too (a no-op rally of no factory)
            h.Guest.Source.Host.Outbox!(new Command(0, 0, 0, CommandKind.Rally, EntityId.None, EntityId.None, default, (int)ActorKind.Building));
        }
        h.RunToTick(1700);
        Assert.Equal(h.HashOf(0), h.HashOf(1));
        Assert.True(h.Host.HashesCompared >= 1600 / SimConstants.HashIntervalTicks - 2);
        Assert.Equal(0, h.Host.HashMismatches);
        Assert.True(guestOrders >= 7, $"guest orders stepped: {guestOrders}");
        Assert.Equal(0, h.Host.Host!.RejectedCommands);

        // the AI played the tech-restricted slot inside its allow-list (the sim refuses anything else)
        Simulation sim = h.Host.Source.Sim;
        for (var c = ProductionCategory.Infantry; c <= ProductionCategory.Defence; c++)
            for (int k = 0; k < sim.Production.QueueLength(0, c); k++)
                Assert.True(sim.UnlockFilter!(0, c, sim.Production.QueuedType(0, c, k)));

        // script outputs are part of every peer's game
        Assert.Equal(h.Host.MissionScript!.Objectives.Select(o => (o.Id, o.Status)), h.Guest.MissionScript!.Objectives.Select(o => (o.Id, o.Status)));
        Assert.Equal(h.Host.MissionScript.Messages.Count, h.Guest.MissionScript.Messages.Count);
        Assert.Equal(h.Host.IsOver, h.Guest.IsOver);
        Assert.Equal(h.Host.MissionOutcome, h.Guest.MissionOutcome);
    }

    [Fact]
    public void A_mission_with_choices_and_tier_4_carries_them_to_the_guest()
    {
        var progress = CampaignProgress.New("expedition") with
        {
            Choices = new SortedDictionary<string, string>(StringComparer.Ordinal) { ["exp_11"] = "exp_11b" },
        };
        using var h = new Coop02Harness("exp_12", 4, progress, lossPercent: 0);
        Assert.Equal(4, h.Guest.MissionSetup!.Tier);
        Assert.Equal(new[] { "exp_11b" }, h.Guest.MissionSetup.Choices);
        Assert.Equal(4, h.Guest.MissionScript!.DifficultyTier);
        Assert.Equal(new[] { "exp_11b" }, h.Guest.MissionScript.CampaignChoices);
        Assert.Equal(h.Host.Mission!.ReplayRef, h.Guest.Mission!.ReplayRef);
        Assert.Equal(4, h.Guest.Mission.ReplayRef.Tier);
        h.RunToTick(300);
        Assert.Equal(h.HashOf(0), h.HashOf(1));
        Assert.Equal(0, h.Host.HashMismatches);
    }

    [Fact]
    public void A_guest_with_a_different_script_refuses_the_start()
    {
        CampaignProgress p = CampaignProgress.New("authority");
        MissionSetupData good = MissionSetupData.ForHost(Coop02Harness.DataDir, "auth_01", 3, p, 1, new Dictionary<int, int> { [0] = 0, [1] = 0 },
            Array.Empty<int>(), new Dictionary<int, string> { [0] = "a", [1] = "b" });
        var net = new Rts.Net.Loopback.LoopbackNetwork(1);
        var opts = new LanSessionOptions(null, null, Path.Combine(Path.GetTempPath(), "rts_coop02_" + Guid.NewGuid().ToString("N")));
        Assert.Throws<InvalidDataException>(() => new LanSession((good with { ScriptHash = good.ScriptHash ^ 1 }).ToMatch(net.AddClient(), false, 1), Coop02Harness.RulesDir, opts));
        Assert.Throws<InvalidDataException>(() => new LanSession((good with { PeerSlots = new Dictionary<int, int> { [0] = 1, [1] = 1 } }).ToMatch(net.AddClient(), false, 2), Coop02Harness.RulesDir, opts));
    }

    [Fact]
    public void A_corrupted_guest_is_resynced_from_the_host_mission_save_and_stays_in_sync()
    {
        using var h = new Coop02Harness("auth_01", 3, FullAuthority(), seed: 11, hostAiTier: 3);
        h.RunToTick(200);
        h.Host.Host!.EndTick = null;
        MissionHost before = h.Guest.MissionScript!;
        h.Guest.Source.Sim.Players.Cash[0] += 777;   // a desync bug on the guest
        h.RunUntil(() => h.Host.DesyncTick is not null && h.Guest.DesyncTick is not null);
        h.Host.ResyncFromHost();
        h.RunUntil(() => h.Guest.ResyncCount == 1 && !h.Host.Paused && !h.Guest.Paused);
        Assert.Null(h.Guest.DesyncTick);
        Assert.NotSame(before, h.Guest.MissionScript);   // the script host was rebuilt from the save
        Assert.Equal(Allowed(h.Host.Source.Sim, 0, "auth_tank"), Allowed(h.Guest.Source.Sim, 0, "auth_tank"));   // the guest's tech came back with the "mission" part, as the host's (S67 PT-77)
        int mismatches = h.Host.HashMismatches;
        int compared = h.Host.HashesCompared;
        int resyncTick = h.Host.Tick;
        h.RunToTick(resyncTick + 600);
        Assert.Equal(h.HashOf(0), h.HashOf(1));
        Assert.Equal(mismatches, h.Host.HashMismatches);
        Assert.True(h.Host.HashesCompared > compared + 600 / SimConstants.HashIntervalTicks / 2);
        Assert.Equal(h.Host.MissionScript!.DifficultyTier, h.Guest.MissionScript!.DifficultyTier);
    }
}
