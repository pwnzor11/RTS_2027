// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
namespace Rts.Game.Ui.Sidebar;

/// <summary>
/// What a unit, building or upgrade really does today, for the tooltip, where the Archive's lore line promises more than the game
/// has built (S19, D-205 "reword now, build later"). The Archive text is lore and stays as it is; delete an entry here when the
/// mechanic ships. Display only.
/// </summary>
public static class TodayText
{
    private static readonly Dictionary<string, string> Cameos = new(StringComparer.Ordinal)
    {
        ["exp_minelayer"] = "Lays up to 6 sea mines (D). Sweeps enemy mines within 3 cells. Restocks beside a naval yard.",
        ["exp_diver"] = "Plants charges on ships and quays. Swims in deep water, hidden from all but sonar.",
        ["exp_drydock"] = "Builds the Cruiser and Carrier and slowly repairs friendly ships beside it.",
        ["exp_destroyer"] = "Gun warship that detects submarines, with depth charges and an anti-air mount.",
        ["lb_harpoon_wagon"] = "Anti-armour harpoon gun. A hit tethers the target at half speed for 3 seconds.",
        // s71 (M22): the detectors and the types that hit only one kind of target
        ["auth_shore_battery"] = "Shoots ships and submarines only. Its sonar finds submarines within 8 cells. Needs power.",
        ["auth_flak_halftrack"] = "Shoots aircraft only. Moves with the army.",
        ["dir_listening_gallery"] = "Reveals submarines and burrowers within 8 cells, stealth within 6. Deaf without power.",
        ["dir_storm_dirigible"] = "Depth charges: hits ships and submarines only. Finds submarines within 6 cells.",
        ["lb_dowser_mast"] = "Reveals burrowers and submarines within 7 cells. Unarmed.",
        ["lb_long_sling_packed"] = "Siege gun, 9 cells. Unpack it (K) to fire; it cannot hit anything close.",
        ["lb_long_sling"] = "Siege gun, 9 cells. Pack it (K) to move.",
        ["exp_geophone"] = "Reveals burrowing machines within 8 cells. Unarmed.",
        ["exp_breacher"] = "Wrecks buildings at 3 cells; weak against anything that moves.",
    };

    private static readonly Dictionary<string, string[]> Upgrades = new(StringComparer.Ordinal)
    {
        ["lb_up_scrap_plate"] = new[] { "Light vehicles, Rotors and Kites become Heavy armour:", "small arms do far less, anti-tank fire about a third more.", "Gleaners, Rolling Forts and packed rigs get +20% health." },
        ["lb_up_patchwork"] = new[] { "Tinkers repair vehicles from 9 cells away (3 without it), four times as fast." },
        ["lb_up_quick_pack"] = new[] { "Rigs pack 40% faster." },
        ["lb_up_grapple"] = new[] { "Hook Runners plunder x1.5, up to the 1000 credit limit.", "A Hook Runner beside an enemy wall opens it for your side for 5 seconds." },
        ["lb_up_salvage_rights"] = new[] { "Salvage crews drain a wreck 1.5x faster.", "Wrecks pay 1.5x the credits." },
        ["exp_up_sonar_nets"] = new[] { "Pickets see and listen 2 cells further." },
    };

    /// <summary>The one-line tooltip text for a unit or building that has an entry here, else null (use the Archive subtitle).</summary>
    public static string? Cameo(string id) => Cameos.GetValueOrDefault(id);

    /// <summary>The hand-written effect lines of an upgrade, else null (use the generated lines).</summary>
    public static IReadOnlyList<string>? Upgrade(string id) => Upgrades.GetValueOrDefault(id);
}
