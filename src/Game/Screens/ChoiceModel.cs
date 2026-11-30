// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Game.Campaign;
using Rts.Scripting;

namespace Rts.Game.Screens;

/// <summary>One option of a C-03 choice view.</summary>
/// <param name="Id">Mission id of the option.</param>
/// <param name="Title">Mission title.</param>
/// <param name="Label">The mission's <c>choice_label</c> (empty when it has none).</param>
/// <param name="State">Completed (the won option), Next, Locked, or NotTaken.</param>
/// <param name="Exists">False when the mission folder does not exist (yet).</param>
public sealed record ChoiceOption(string Id, string Title, string Label, CampaignMissionState State, bool Exists)
{
    /// <summary>True when the option can be started: written, and not locked or not taken.</summary>
    public bool CanStart => Exists && State is CampaignMissionState.Next or CampaignMissionState.Completed;

    /// <summary>The button text: title and label, then the state when it is not simply open.</summary>
    public string Text => (Label.Length > 0 ? $"{Title}: {Label}" : Title) + State switch
    {
        _ when !Exists => "  [no orders yet]",
        CampaignMissionState.Completed => "  [taken, completed]",
        CampaignMissionState.NotTaken => "  [not taken]",
        CampaignMissionState.Locked => "  [locked]",
        _ => "",
    };
}

/// <summary>The choice view of a C-03 slot with no graphics: the prompt and the two options, option A first.</summary>
/// <param name="SlotId">The slot's mission id (option A).</param>
/// <param name="Prompt">The campaign file's <c>choice_prompt</c> (empty when none).</param>
/// <param name="Options">Exactly two options.</param>
public sealed record ChoiceModel(string SlotId, string Prompt, IReadOnlyList<ChoiceOption> Options)
{
    /// <summary>True while neither option has been won.</summary>
    public bool Open => Options.All(o => o.State is not (CampaignMissionState.Completed or CampaignMissionState.NotTaken));

    /// <summary>Builds the view of a slot. Throws <see cref="InvalidOperationException"/> when the mission is not a choice slot.</summary>
    public static ChoiceModel Build(CampaignService service, string dataDir, string faction, string slotId)
    {
        CampaignMission slot = service.Campaign(faction).Missions.FirstOrDefault(m => m.Id == slotId && m.Alternative != null)
            ?? throw new InvalidOperationException($"'{slotId}' is not a choice slot in the {faction} campaign");
        CampaignProgress p = service.Progress(faction);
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

            return new ChoiceOption(id, title, label, service.StateOf(faction, id, p), exists);
        }

        return new ChoiceModel(slotId, slot.ChoicePrompt ?? "", new[] { Option(slot.Id), Option(slot.Alternative!) });
    }

    /// <summary>The prompt broken into lines of at most <paramref name="width"/> characters (words are not split).</summary>
    public IReadOnlyList<string> PromptLines(int width)
    {
        var lines = new List<string>();
        string cur = "";
        foreach (string w in Prompt.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            if (cur.Length > 0 && cur.Length + 1 + w.Length > width) { lines.Add(cur); cur = w; }
            else cur = cur.Length == 0 ? w : cur + " " + w;
        }

        if (cur.Length > 0) lines.Add(cur);
        return lines;
    }
}
