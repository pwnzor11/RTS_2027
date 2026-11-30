// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Tomlyn;
using Tomlyn.Model;

namespace Rts.Game.Campaign;

/// <summary>One mission in a campaign list.</summary>
/// <param name="Id">Mission id (folder under data/missions).</param>
/// <param name="Requires">Mission ids that must be completed first (empty = open from the start of the campaign).</param>
/// <param name="Still">Act-break still id (<c>data/images/stills/&lt;id&gt;.png</c>) shown on the briefing, or null when the mission has none.</param>
/// <param name="Alternative">C-03: option B of a choice slot (a mission folder that is NOT listed as its own entry), or null for an ordinary mission.</param>
/// <param name="ChoicePrompt">C-03: the plain-text line shown on the choice view; only with <paramref name="Alternative"/>.</param>
public sealed record CampaignMission(string Id, IReadOnlyList<string> Requires, string? Still = null, string? Alternative = null, string? ChoicePrompt = null);

/// <summary>
/// <c>data/campaigns/&lt;faction&gt;.toml</c> (plan 3.5): the faction's missions in play order with unlock rules, and when the faction itself opens.
/// <code>
/// [campaign]
/// faction = "authority"
/// title_key = "campaign.authority.title"
/// ending = "authority_ending"          # optional: data/campaigns/&lt;ending&gt;.toml
/// open_after = ["dir_02"]              # optional: the faction opens when ANY of these missions (any faction) is completed; absent = open
/// [[missions]]
/// id = "auth_01"
/// requires = []                        # optional
/// still = "still_authority_act2"       # optional: act-break still on the briefing
/// alternative = "auth_08b"             # optional (C-03): option B of a choice slot; the entry's own id is option A
/// choice_prompt = "..."                # optional, only with alternative: the line shown on the choice view
/// </code>
/// </summary>
/// <param name="Faction">Faction id.</param>
/// <param name="TitleKey">Locale key of the campaign title.</param>
/// <param name="Ending">Ending file stem, or empty.</param>
/// <param name="OpenAfter">Missions of which any one opens the faction; empty = open from the start (plan 2.4).</param>
/// <param name="Missions">Missions in play order.</param>
public sealed record CampaignDef(string Faction, string TitleKey, string Ending, IReadOnlyList<string> OpenAfter, IReadOnlyList<CampaignMission> Missions)
{
    /// <summary>True when the faction can be started given the progress of the other factions' campaigns (their completed mission ids).</summary>
    public bool IsOpen(IEnumerable<string> completedAnywhere) => OpenAfter.Count == 0 || completedAnywhere.Any(OpenAfter.Contains);

    /// <summary>True when the mission is listed and all its requirements are completed in <paramref name="progress"/>.</summary>
    public bool IsMissionAvailable(string missionId, CampaignProgress progress)
    {
        CampaignMission? m = SlotOf(missionId);
        return m != null && m.Requires.All(r => IsRequirementMet(r, progress));
    }

    /// <summary>C-03: the entry that holds a mission, either as its own id or as its <c>alternative</c>; null when the mission is not in the campaign.</summary>
    public CampaignMission? SlotOf(string missionId) =>
        Missions.FirstOrDefault(x => x.Id == missionId) ?? Missions.FirstOrDefault(x => x.Alternative == missionId);

    /// <summary>C-03: true when the required mission is won; for a choice slot, when either of its two missions is won.</summary>
    public bool IsRequirementMet(string requiredId, CampaignProgress progress)
    {
        CampaignMission? slot = SlotOf(requiredId);
        return progress.IsCompleted(requiredId) || (slot != null && (progress.IsCompleted(slot.Id) || (slot.Alternative != null && progress.IsCompleted(slot.Alternative))));
    }

    /// <summary>An optional id: null when absent, the id when a non-empty string, an error otherwise (an empty string is not allowed).</summary>
    private static string? OptId(TomlTable t, string key)
    {
        if (!t.TryGetValue(key, out object? v)) return null;
        return v is string { Length: > 0 } s ? s : throw new InvalidDataException($"'{key}' must be a non-empty string");
    }

    /// <summary>The path of <c>&lt;faction&gt;.toml</c> under a data folder.</summary>
    public static string PathOf(string dataDir, string faction) => Path.Combine(dataDir, "campaigns", faction + ".toml");

    /// <summary>Loads a campaign file. Throws <see cref="InvalidDataException"/> with the file name on any problem.</summary>
    public static CampaignDef Load(string path)
    {
        try { return Parse(File.ReadAllText(path)); }
        catch (Exception e) when (e is InvalidDataException or IOException) { throw new InvalidDataException(path + ": " + e.Message, e); }
    }

    /// <summary>Parses campaign text. Throws <see cref="InvalidDataException"/>.</summary>
    public static CampaignDef Parse(string text)
    {
        TomlTable root = CampaignToml.Root(text);
        TomlTable c = CampaignToml.Table(root, "campaign");
        string faction = CampaignToml.Str(c, "faction");
        if (!Rts.Scripting.MissionLoader.Factions.Contains(faction)) throw new InvalidDataException($"unknown faction '{faction}'");
        var missions = new List<CampaignMission>();
        if (!root.TryGetValue("missions", out object? mo) || mo is not TomlTableArray ma || ma.Count == 0) throw new InvalidDataException("missing [[missions]]");
        foreach (TomlTable t in ma)
        {
            string id = CampaignToml.Str(t, "id");
            if (missions.Exists(x => x.Id == id)) throw new InvalidDataException($"mission '{id}' is listed twice");
            string? alt = OptId(t, "alternative");
            string? prompt = t.TryGetValue("choice_prompt", out object? po)
                ? (po is string { Length: > 0 } ps ? ps : throw new InvalidDataException($"mission '{id}': 'choice_prompt' must be a non-empty string"))
                : null;
            if (alt == null && prompt != null) throw new InvalidDataException($"mission '{id}': 'choice_prompt' needs 'alternative'");
            if (alt == id) throw new InvalidDataException($"mission '{id}': 'alternative' must not be the mission itself");
            missions.Add(new CampaignMission(id, CampaignToml.Strings(t, "requires"), OptId(t, "still"), alt, prompt));
        }

        foreach (CampaignMission m in missions)
        {
            if (m.Alternative == null) continue;
            if (missions.Exists(x => x.Id == m.Alternative)) throw new InvalidDataException($"mission '{m.Id}': alternative '{m.Alternative}' must not also be its own [[missions]] entry");
            if (missions.Exists(x => x != m && x.Alternative == m.Alternative)) throw new InvalidDataException($"alternative '{m.Alternative}' is used by two missions");
        }

        foreach (CampaignMission m in missions)
            foreach (string r in m.Requires)
                if (!missions.Exists(x => x.Id == r || x.Alternative == r)) throw new InvalidDataException($"mission '{m.Id}' requires '{r}', which is not in this campaign");
        return new CampaignDef(faction, CampaignToml.OptStr(c, "title_key"), CampaignToml.OptStr(c, "ending"), CampaignToml.Strings(c, "open_after"), missions);
    }
}
