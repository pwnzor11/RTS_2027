// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
namespace Rts.Game.Lan;

/// <summary>C-04-03: the words of the co-op campaign lobby rows and briefing, kept pure so they can be tested.</summary>
public static class CoopText
{
    /// <summary>Title of the notice shown when the host left during the briefing.</summary>
    public const string EndedTitle = "The host left";

    /// <summary>C-04-04: the guest's dialog when the co-op host left mid-mission.</summary>
    public const string CommanderLeft = "The commander has left.";

    /// <summary>C-04-04: the guest's choice that writes the co-op linked solo save and loads it.</summary>
    public const string ContinueAlone = "Continue alone";

    /// <summary>C-04-04: the guest's other choice.</summary>
    public const string Leave = "Leave";

    /// <summary>C-04-04: the host's game-over item after a co-op loss.</summary>
    public const string Retry = "Retry";

    /// <summary>The lobby's mode row: "Mode: Skirmish" or "Mode: Co-op campaign".</summary>
    public static string ModeLabel(bool coop) => "Mode: " + (coop ? "Co-op campaign" : "Skirmish");

    /// <summary>The tier line of the briefing (the host chose it).</summary>
    public static string TierLine(string tierName) => $"Difficulty: {tierName} (chosen by the host)";

    /// <summary>The tier row of the host's lobby.</summary>
    public static string TierRow(string tierName) => $"Difficulty: {tierName}";

    /// <summary>The faction row of the host's lobby.</summary>
    public static string FactionRow(string factionName) => $"Campaign: {factionName}";

    /// <summary>The mission row of the host's lobby.</summary>
    public static string MissionRow(string missionLabel) => $"Mission: {missionLabel}";

    /// <summary>The guest's one line about the host's choice.</summary>
    public static string GuestLine(string factionName, string title, string tierName) => $"Co-op campaign: {factionName}, {title}, {tierName}";

    /// <summary>C-04-05: the host's line about the guest's marked option of an open C-03 slot.</summary>
    public static string PrefersLine(string title) => $"Lieutenant prefers: {title}";

    /// <summary>C-04-05: the host's line when the guest has marked nothing yet.</summary>
    public const string NoPreferenceLine = "Lieutenant has not marked a preference.";

    /// <summary>C-04-05: the host's marker after the option it has picked on an open slot.</summary>
    public const string HostPickMark = "  [your pick]";

    /// <summary>C-04-05: the guest's line above the read-only choice view.</summary>
    public const string GuestChoiceLine = "The host decides. Mark the option you would rather play.";

    /// <summary>C-04-05: the guest's toggle button text for an option (marked or not).</summary>
    public static string PreferButton(bool marked) => marked ? "Preferred" : "Prefer";

    /// <summary>C-04-05: the guest's marker after an option's text when it is the one they prefer.</summary>
    public const string PreferredMark = "  [you prefer this]";

    /// <summary>C-04-05 (Q-C04-b): title of the debrief notice when a win cannot go in this machine's co-op file because it took the other option.</summary>
    public const string OtherOptionTitle = "Win not recorded";

    /// <summary>C-04-05 (Q-C04-b): the debrief notice when this machine's own co-op campaign took the other option of the slot.</summary>
    public const string OtherOptionNotice = "This win is not recorded here: your co-op campaign took the other option at this slot.";

    /// <summary>"Waiting for Ivo to be ready." and the like, from the briefing wait.</summary>
    public static string StatusLine(CoopBriefing b)
    {
        if (b.Ended is { } ended) return ended;
        if (b.PartnerLeft && b.IsHost) return LanText.PartnerLeft;
        if (!b.IsCommander) return "Watching: waiting for the commanders to be ready.";
        var waiting = b.Commanders.Where(c => c.Present && !c.Ready).Select(c => c.Name).ToList();
        if (waiting.Count == 0) return b.IsHost ? "Everyone is ready. Starting." : "Everyone is ready. Waiting for the host to start.";
        return "Waiting for " + string.Join(" and ", waiting) + " to be ready.";
    }
}
