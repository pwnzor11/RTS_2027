// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Game.Campaign;

namespace Rts.Game.Screens;

/// <summary>One row of the faction pick: the faction, whether it can be started, and why not.</summary>
/// <param name="Faction">Faction id.</param>
/// <param name="Name">Display name.</param>
/// <param name="Open">True when the campaign can be started.</param>
/// <param name="Reason">Why it is locked (empty when open).</param>
/// <param name="Done">Missions completed.</param>
/// <param name="Total">Missions in the campaign.</param>
public sealed record FactionPickRow(string Faction, string Name, bool Open, string Reason, int Done, int Total)
{
    /// <summary>The menu text of the row.</summary>
    public string Label => Open ? $"{Name}  ({Done}/{Total})" : $"{Name}  (locked)";
}

/// <summary>The faction pick (plan 3.4, 2.4) with no graphics: the four campaigns, locks and the reason for each lock.</summary>
public static class FactionPickModel
{
    /// <summary>The rows in standard faction order (only factions that have a campaign file).</summary>
    public static IReadOnlyList<FactionPickRow> Build(CampaignService service)
    {
        var rows = new List<FactionPickRow>();
        foreach (string f in service.Factions)
        {
            CampaignDef def = service.Campaign(f);
            bool open = service.IsFactionOpen(f);
            rows.Add(new FactionPickRow(f, NameOf(f), open, open ? "" : LockReason(def, service), service.Progress(f).Completed.Count(id => def.SlotOf(id) != null), def.Missions.Count));
        }

        return rows;
    }

    /// <summary>Display name of a faction id.</summary>
    public static string NameOf(string faction) => faction switch
    {
        "directorate" => "Directorate",
        "left_behind" => "Left Behind",
        "expedition" => "Overseas Expedition",
        _ => "Authority",
    };

    /// <summary>
    /// "opens after mission 4 of the Authority or Directorate campaign" from the <c>open_after</c> ids (prefix auth/dir/lb/exp). The number is the
    /// mission's place in its campaign's play order (S67 PT-75), not the number in its id.
    /// </summary>
    public static string LockReason(CampaignDef def, CampaignService service)
    {
        var parts = new List<(string Name, int Place)>();
        foreach (string id in def.OpenAfter)
        {
            string[] idParts = id.Split('_');
            string? faction = idParts[0] switch { "auth" => "authority", "dir" => "directorate", "lb" => "left_behind", "exp" => "expedition", _ => null };
            if (faction == null || !service.Factions.Contains(faction)) return "Opens after " + string.Join(" or ", def.OpenAfter);
            int place = service.Campaign(faction).Missions.Select((m, i) => (m, i)).Where(x => x.m.Id == id || x.m.Alternative == id).Select(x => x.i + 1).FirstOrDefault();
            if (place == 0) return "Opens after " + string.Join(" or ", def.OpenAfter);
            parts.Add((NameOf(faction), place));
        }

        if (parts.Count == 0) return "Locked";   // S67 PT-112: the lock text starts a capital, as the rest of the screen does
        // Group the places: one place for all factions reads as one sentence; different places read per faction.
        var places = parts.Select(p => p.Place).Distinct().ToList();
        if (places.Count == 1)
        {
            var names = parts.Select(p => p.Name).Distinct();
            return $"Opens after mission {places[0]} of the {string.Join(" or ", names)} campaign";
        }
        return "Opens after " + string.Join(" or ", parts.Select(p => $"mission {p.Place} of the {p.Name} campaign"));
    }
}
