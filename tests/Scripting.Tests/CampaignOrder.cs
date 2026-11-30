// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using System.Text.RegularExpressions;

namespace Rts.Scripting.Tests;

/// <summary>S49: the campaign play order read from data/campaigns/*.toml (design 22 section 3), so tests compute order, next and requires from the
/// data instead of pinning lists. Also the D-341 Q5 (b) reward map: which upgrade is granted by which mission.</summary>
internal static class CampaignOrder
{
    /// <summary>The Q5 (b) rewards: mission id to the upgrade id it unlocks on win (and which earlier missions must not allow).</summary>
    public static readonly IReadOnlyDictionary<string, string> Rewards = new Dictionary<string, string>
    {
        ["auth_08"] = "auth_up_sodium_lamps", ["auth_09"] = "auth_up_flak_vests", ["auth_10"] = "auth_up_composite_armour",
        ["auth_11"] = "auth_up_tungsten_shot", ["auth_12"] = "auth_up_signals_net",
        ["dir_07"] = "dir_up_tunnel_bracing", ["dir_09"] = "dir_up_lead_lining", ["dir_11"] = "dir_up_hot_cores", ["dir_12"] = "dir_up_blackout_canisters",
        ["lb_07"] = "lb_up_ash_wraps", ["lb_08"] = "lb_up_quick_pack", ["lb_10"] = "lb_up_scrap_plate", ["lb_12"] = "lb_up_grapple",
        ["exp_07"] = "exp_up_sonar_nets", ["exp_11"] = "exp_up_hardened_hulls", ["exp_12"] = "exp_up_guided_shells",
    };

    /// <summary>The mission ids of one campaign file (e.g. "authority") in play order.</summary>
    public static IReadOnlyList<string> Of(string dataDir, string campaign) =>
        Regex.Matches(File.ReadAllText(Path.Combine(dataDir, "campaigns", campaign + ".toml")), @"(?m)^id\s*=\s*""([^""]+)""")
            .Select(m => m.Groups[1].Value).ToArray();

    /// <summary>The campaign file names of the four campaigns.</summary>
    public static readonly string[] Campaigns = { "authority", "directorate", "left_behind", "expedition" };

    /// <summary>The play-order list that contains the mission, or null when it is in no campaign.</summary>
    public static IReadOnlyList<string>? Containing(string dataDir, string mission) =>
        Campaigns.Select(c => Of(dataDir, c)).FirstOrDefault(l => l.Contains(mission));

    /// <summary>The mission played right before this one, or null for the first.</summary>
    public static string? Previous(string dataDir, string mission)
    {
        IReadOnlyList<string>? l = Containing(dataDir, mission);
        int i = l?.ToList().IndexOf(mission) ?? -1;
        return i > 0 ? l![i - 1] : null;
    }

    /// <summary>The mission played right after this one, or null for the last.</summary>
    public static string? Following(string dataDir, string mission)
    {
        IReadOnlyList<string>? l = Containing(dataDir, mission);
        int i = l?.ToList().IndexOf(mission) ?? -1;
        return i >= 0 && i + 1 < l!.Count ? l[i + 1] : null;
    }

    /// <summary>S53 C-03: the slot id of a mission (an `alternative = "x"` line maps x to the entry it follows); other missions map to themselves.</summary>
    public static string SlotOf(string dataDir, string mission)
    {
        foreach (string c in Campaigns)
        {
            string? last = null;
            foreach (Match m in Regex.Matches(File.ReadAllText(Path.Combine(dataDir, "campaigns", c + ".toml")), @"(?m)^(id|alternative)\s*=\s*""([^""]+)"""))
            {
                if (m.Groups[1].Value == "id") last = m.Groups[2].Value;
                else if (m.Groups[2].Value == mission && last != null) return last;
            }
        }
        return mission;
    }

    /// <summary>The Q5 (b) reward of a mission, through its slot (an alternative grants its slot's reward), or null.</summary>
    public static string? RewardOf(string dataDir, string mission) => Rewards.TryGetValue(SlotOf(dataDir, mission), out string? up) ? up : null;

    /// <summary>The upgrades a mission must not allow (Q5 b): every reward granted by this mission or a later one in its campaign.</summary>
    public static HashSet<string> GatedUpgrades(string dataDir, string mission)
    {
        mission = SlotOf(dataDir, mission);   // S53 C-03: an alternative is gated like its slot
        var res = new HashSet<string>();
        IReadOnlyList<string>? l = Containing(dataDir, mission);
        if (l == null) return res;
        int at = l.ToList().IndexOf(mission);
        foreach ((string m, string up) in Rewards)
        {
            int ri = l.ToList().IndexOf(m);
            if (ri >= at) res.Add(up);
        }
        return res;
    }
}
