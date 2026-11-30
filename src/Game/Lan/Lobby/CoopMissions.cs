// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Game.Campaign;
using Rts.Scripting;
using Rts.Sim.Rules;

namespace Rts.Game.Lan.Lobby;

/// <summary>One mission the host may pick in co-op mode.</summary>
/// <param name="Faction">Campaign faction id.</param>
/// <param name="MissionId">Mission folder name.</param>
/// <param name="Title">Mission title.</param>
/// <param name="State">Completed or next (a locked or not-taken mission is never listed).</param>
/// <param name="IsChoice">True for one of the two options of a C-03 choice slot (the lobby shows the choice view, C-04-05).</param>
public sealed record CoopMissionOption(string Faction, string MissionId, string Title, CampaignMissionState State, bool IsChoice)
{
    /// <summary>"Title [completed]".</summary>
    public string Label => $"{Title}  [{(State == CampaignMissionState.Completed ? "completed" : "next")}]";
}

/// <summary>
/// C-04-03 (D-364, design 24 §3.11): the missions the host can pick in the co-op lobby, from the HOST's co-op progress file with the same
/// rules as the solo mission select (<see cref="CampaignService.SlotStateOf"/>, a faction opens by its <c>open_after</c>, a decided C-03 slot
/// shows only the option taken). No graphics, so the lobby screen and the tests share it.
/// </summary>
public static class CoopMissions
{
    /// <summary>Factions with a campaign file that are open in this (co-op) service, in the standard faction order.</summary>
    public static IReadOnlyList<string> OpenFactions(CampaignService service) =>
        service.Factions.Where(service.IsFactionOpen).ToList();

    /// <summary>The missions of a faction the host may start, in play order (a choice slot lists its two options while undecided).</summary>
    public static IReadOnlyList<CoopMissionOption> Options(CampaignService service, string dataDir, string faction)
    {
        var list = new List<CoopMissionOption>();
        if (!service.Factions.Contains(faction) || !service.IsFactionOpen(faction)) return list;
        CampaignProgress progress = service.Progress(faction);
        foreach (CampaignMission slot in service.Campaign(faction).Missions)
        {
            if (service.SlotStateOf(faction, slot, progress) == CampaignMissionState.Locked) continue;
            foreach (string id in slot.Alternative is null ? new[] { slot.Id } : new[] { slot.Id, slot.Alternative })
            {
                CampaignMissionState state = service.StateOf(faction, id, progress);
                if (state is CampaignMissionState.Locked or CampaignMissionState.NotTaken || !Directory.Exists(MissionLoader.FolderOf(dataDir, id))) continue;
                list.Add(new CoopMissionOption(faction, id, TitleOf(dataDir, id), state, slot.Alternative is not null));
            }
        }

        return list;
    }

    /// <summary>True when the host may start <paramref name="missionId"/> of <paramref name="faction"/> now.</summary>
    public static bool IsStartable(CampaignService service, string dataDir, string faction, string missionId) =>
        Options(service, dataDir, faction).Any(o => o.MissionId == missionId);

    /// <summary>The first mission still to play (else the first listed) of the first open faction, or null when nothing is open.</summary>
    public static CoopLobby? FirstChoice(CampaignService service, string dataDir)
    {
        foreach (string faction in OpenFactions(service))
        {
            IReadOnlyList<CoopMissionOption> options = Options(service, dataDir, faction);
            CoopMissionOption? pick = options.FirstOrDefault(o => o.State == CampaignMissionState.Next) ?? options.FirstOrDefault();
            if (pick is not null) return Make(service, dataDir, faction, pick.MissionId);
        }

        return null;
    }

    /// <summary>
    /// The lobby value for a mission picked by the host: the tier it was last won on, <see cref="CoopLobby.ChoiceOpen"/> from the host's co-op file,
    /// and the guest's <paramref name="prefer"/> kept only while it is still an option of the same open slot.
    /// </summary>
    public static CoopLobby Make(CampaignService service, string dataDir, string faction, string missionId, int? tier = null, string prefer = "")
    {
        bool open = service.Campaign(faction).SlotOf(missionId) is { Alternative: not null } slot && service.Progress(faction).ChoiceOf(slot.Id) is null;
        if (!open || CoopChoiceView.OptionsOf(dataDir, faction, missionId)?.Contains(prefer) != true) prefer = "";
        return new CoopLobby(faction, missionId, tier ?? TierFor(service, faction, missionId), prefer, open);
    }

    /// <summary>The tier a mission starts on in the picker: the one it was last won on in this co-op file, else <see cref="CoopLobby.DefaultTier"/>.</summary>
    public static int TierFor(CampaignService service, string faction, string missionId) =>
        service.Progress(faction).Difficulty.GetValueOrDefault(missionId, CoopLobby.DefaultTier);

    /// <summary>The lobby slot faction for a campaign faction id.</summary>
    public static Faction SlotFaction(string faction) => faction switch
    {
        "directorate" => Faction.Directorate,
        "left_behind" => Faction.LeftBehind,
        "expedition" => Faction.Expedition,
        _ => Faction.Authority,
    };

    /// <summary>Mission title for display; a tidied id when the mission file cannot be read.</summary>
    public static string TitleOf(string dataDir, string missionId)
    {
        try { return MissionLoader.Load(MissionLoader.FolderOf(dataDir, missionId)).Title; }
        catch (Exception e) when (e is InvalidDataException or IOException) { return Rts.Game.Ui.DisplayNames.Tidy(missionId); }
    }
}
