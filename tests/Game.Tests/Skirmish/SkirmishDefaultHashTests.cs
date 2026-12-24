// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Data;
using Rts.Game.Host;
using Rts.Game.Sandbox;
using Rts.Game.Screens;

namespace Rts.Game.Tests.Skirmish;

public sealed class SkirmishDefaultHashTests
{
    // Pinned from the pre-M4-11 code (SkirmishGame.Create(rules, 0, 2), 1200 ticks). If this changes, a default skirmish changed.
    private const ulong DefaultMapHash = 0x3451ffdea1843685;   // S67 #71: starter ashfall fields on both plateaus (was 0x984922fd9d455128); older: S30 Q-85: full showcase dressing (was 0xf9b318e3ddf57139, the light S29 plan)
    // M4-16: re-pinned (symmetric regrowth order, oriented exits/docks and the start-bias tie-breaks change a default skirmish).
    private const ulong DefaultStateHashAt1200 = 0x8a9f76e898fd9efd;   // S71 M22: eight more type rows (with the old data tree the s70 hash comes back, 0x19f7bf2d391435ba); S70 M21: re-pinned for the four new unit rows (type indices shift; with the old unit tables the old hash comes back; was 0xa5d0ec44f0ea5fc2); S67 w3sim: re-pinned for the starter ashfall fields on rustbelt_m2 (#71), Marksman 12 dmg / ROF 22 (#66; rules hash), Tow 2400 (#51), tests-only otherwise (was 0x508063e5be0efea6); s66 A-11: the AI's gap-free base sites move a default skirmish (was 0x117ce558100a6a18); S56 A-09: appended "build_plan" part (name enters the full hash; no behaviour change; was 0x26f3858d209284f1); S44: new state parts (mines, beacon_orders), part versions, rules data and AI keys (focus_fire, supply_margin, naval) (was 0xf00315e3e0214be8); S38 M4-16 (D-287): re-pinned because the Authority AI at tiers 2-5 runs without respond_to_attacks (was 0x1897dda48b1a0e72); earlier: M13-34: re-pinned because the AI lanes/mouths now follow the sim's south-half dock/exit turn (was 0xdd8e3d3eb728d4eb); earlier: M12-16: re-pinned for the appended "props" part and the rustbelt_m2 props that crushers now flatten (was 0xd0775814b2e1d8d9); earlier: S30 Q-85: re-pinned for the fully dressed rustbelt_m2 (map hash 0x984922fd9d455128; state hash was 0x0f97b31ad9084308); earlier: S29 M12-14: re-pinned for the stamped rustbelt_m2 (D-220; map hash now 0xf9b318e3ddf57139, was 0x3db1bf31e751d224; state hash was 0x308c13f919b30824); earlier: S25 D-250: re-pinned for the Authority refinery cost 1700 (the AI builds faster; was 0x81601795b4d34f56); earlier: S24 M5-12: re-pinned for the appended "commander_orders" part (name enters the full hash; no behaviour change; was 0x68a52cb8d5f1e2e); earlier: M13-10: re-pinned for mirror-image start kits and the placement tie-break (start 1's kit and first buildings move); was 0xb36d54b8f15f9270; earlier: M13-11: re-pinned for economy state v4 (NoRefinery byte) and the rules hash (vehicle one_use/buildable); was 0x65689835f4187e66; earlier: M4-17: re-pinned because a skirmish now has the no-rebuild defeat rule on, so the production part appends the per-player clocks (no behaviour change at 1200 ticks; was 0x12388f4120596271); earlier: M7-08: re-pinned because the rules now hold naval types, so the "naval" part writes its sea labels (only that sub-hash moved, the other 23 are unchanged; was 0xc00f745f3e2e25e1); earlier: M7-02: re-pinned for the appended "shipments"/"beachhead"/"naval" parts (no behaviour change; was 0x9c95ea3a6593965f); earlier: SUP-2/3: re-pinned for the three new building rows (type indices shift; supply on or off gives the same hash at 1200 ticks; was 0x185968091d57c20f); earlier: VET-4: re-pinned for the "veterancy" part, the shooter column and [veterancy] enabled = true in data/rules/game.toml (was 0xba7eaf0f6e1f63e0); earlier: M6-02: re-pinned for the appended "rigs"/"salvage" parts and effects v2 (no behaviour change); M5-01: "directive" part

    private static string RulesDir => RulesLocator.FindRulesDir(AppContext.BaseDirectory)
        ?? throw new InvalidOperationException("data/rules not found");

    private static ulong Run(SkirmishGame g, int ticks)
    {
        var host = new SimHost(g.Sim) { Ai = g.Ai };
        host.StepTicks(ticks);
        return g.Sim.ComputeStateHash();
    }

    [Fact]
    public void Default_settings_give_the_pinned_simulation()
    {
        SkirmishGame g = SkirmishGame.Create(RulesDir, SkirmishSettings.Default);
        Assert.Equal(DefaultMapHash, g.Sim.MapHash);
        Assert.Equal(DefaultStateHashAt1200, Run(g, 1200));
    }

    [Fact]
    public void Default_settings_equal_the_old_seed_and_tier_entry_point()
    {
        SkirmishGame old = SkirmishGame.Create(RulesDir, 0, 2);
        SkirmishGame now = SkirmishGame.Create(RulesDir, SkirmishSettings.Default);
        Assert.Equal(Run(old, 600), Run(now, 600));
        Assert.Equal(old.Sim.Setup.PlayerCount, now.Sim.Setup.PlayerCount);
        Assert.Null(now.Sim.Setup.Teams);
        Assert.Null(now.Sim.Setup.Factions);
        Assert.Equal(old.Sim.Setup.Seed, now.Sim.Setup.Seed);
        Assert.Equal((byte)0, now.Local);
        Assert.True(now.Curated);
    }

    [Fact]
    public void The_save_template_of_the_default_game_is_unchanged()
    {
        SkirmishGame old = SkirmishGame.Create(RulesDir, 0, 2);
        SkirmishGame now = SkirmishGame.Create(RulesDir, SkirmishSettings.Default);
        var a = old.SaveTemplate(SkirmishSettings.Default);
        var b = now.SaveTemplate(SkirmishSettings.Default);
        Assert.Equal(a.MapId, b.MapId);
        Assert.Equal(a.LocalPlayer, b.LocalPlayer);
        Assert.Equal(a.Ai, b.Ai);
        Assert.Equal("file:" + SkirmishGame.CuratedMapFile, b.MapId);
    }
}
