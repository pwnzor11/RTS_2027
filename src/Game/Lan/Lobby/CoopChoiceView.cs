// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Game.Campaign;
using Rts.Game.Screens;
using Rts.Scripting;

namespace Rts.Game.Lan.Lobby;

/// <summary>
/// C-04-05 (D-364, Q-111 b): the C-03 choice view of the co-op lobby, the same on both machines. It is built from the campaign DEFINITION
/// (prompt and the two option ids: static data both machines share) and from the lobby's wire state (<see cref="CoopLobby.ChoiceOpen"/>,
/// the option the host picked, the guest's preference), never from the guest's own progress files. Reuses the solo <see cref="ChoiceModel"/>.
/// </summary>
public static class CoopChoiceView
{
    /// <summary>The view of the lobby's mission when it is one option of a C-03 slot, else null (also when the campaign or mission files cannot be read).</summary>
    public static ChoiceModel? Build(string dataDir, CoopLobby coop)
    {
        CampaignMission? slot = SlotOf(dataDir, coop.Faction, coop.MissionId);
        if (slot?.Alternative is null) return null;
        ChoiceOption Option(string id)
        {
            bool exists = Directory.Exists(MissionLoader.FolderOf(dataDir, id));
            string title = Rts.Game.Ui.DisplayNames.Tidy(id), label = "";
            if (exists)
            {
                try
                {
                    MissionDef d = MissionLoader.Load(MissionLoader.FolderOf(dataDir, id));
                    title = d.Title;
                    label = d.ChoiceLabel ?? "";
                }
                catch (Exception e) when (e is InvalidDataException or IOException) { }
            }

            // open: both can be started; decided: the lobby's mission is the won option, the other is not taken
            CampaignMissionState state = coop.ChoiceOpen ? CampaignMissionState.Next : id == coop.MissionId ? CampaignMissionState.Completed : CampaignMissionState.NotTaken;
            return new ChoiceOption(id, title, label, state, exists);
        }

        return new ChoiceModel(slot.Id, slot.ChoicePrompt ?? "", new[] { Option(slot.Id), Option(slot.Alternative) });
    }

    /// <summary>The two option ids of the slot that holds <paramref name="missionId"/>, or null when it is not a choice slot.</summary>
    public static IReadOnlyList<string>? OptionsOf(string dataDir, string faction, string missionId) =>
        SlotOf(dataDir, faction, missionId) is { Alternative: { } alt } slot ? new[] { slot.Id, alt } : null;

    private static CampaignMission? SlotOf(string dataDir, string faction, string missionId)
    {
        try { return CampaignDef.Load(CampaignDef.PathOf(dataDir, faction)).SlotOf(missionId); }
        catch (Exception e) when (e is InvalidDataException or IOException) { return null; }
    }

    /// <summary>The title of the option the guest prefers (the option id tidied when its mission cannot be read), or null for no preference.</summary>
    public static string? PreferredTitle(string dataDir, CoopLobby coop) =>
        coop.Prefer.Length == 0 ? null : CoopMissions.TitleOf(dataDir, coop.Prefer);
}
