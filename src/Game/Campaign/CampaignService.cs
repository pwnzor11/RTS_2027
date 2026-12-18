// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Game.Archive;
using Rts.Game.Sandbox;
using Rts.Scripting;

namespace Rts.Game.Campaign;

/// <summary>
/// The campaign as the game uses it (plan 3.3, 3.4): campaign lists, per-faction progress files, mission states, the tech allow-list at mission
/// start, and recording a win. Progress is profile data, never sim state, and nothing here touches skirmish.
/// </summary>
public sealed class CampaignService
{
    private readonly string _dataDir;
    private readonly string? _profileDir;
    private readonly ArchiveProgress _archive;
    private readonly string? _archivePath;
    private readonly Dictionary<string, CampaignDef> _defs = new();
    private readonly bool _coop;

    /// <summary>Creates the service.</summary>
    /// <param name="dataDir">The data folder (holds campaigns, missions, rules, maps).</param>
    /// <param name="profileDir">Folder for <c>campaign_&lt;faction&gt;.toml</c>; null = beside settings.toml.</param>
    /// <param name="archive">The Archive progress to mark on a win; null = loaded from <paramref name="archivePath"/> (or the default path).</param>
    /// <param name="archivePath">Where the Archive progress is saved; null = the default path.</param>
    /// <param name="coop">C-04-03 (D-364): true reads and writes the co-op files (<c>campaign_coop_&lt;faction&gt;.toml</c>) instead of the solo ones; nothing else differs, and the solo files are never touched.</param>
    public CampaignService(string dataDir, string? profileDir = null, ArchiveProgress? archive = null, string? archivePath = null, bool coop = false)
    {
        _coop = coop;
        _dataDir = dataDir;
        _profileDir = profileDir;
        _archivePath = archivePath;
        _archive = archive ?? ArchiveProgress.Load(archivePath);
    }

    /// <summary>The factions that have a campaign file, in the standard faction order.</summary>
    public IReadOnlyList<string> Factions =>
        MissionLoader.Factions.Where(f => File.Exists(CampaignDef.PathOf(_dataDir, f))).ToList();

    /// <summary>The campaign list of a faction (cached). Throws <see cref="InvalidDataException"/> if the file is missing or invalid.</summary>
    public CampaignDef Campaign(string faction)
    {
        if (!_defs.TryGetValue(faction, out CampaignDef? def))
            _defs[faction] = def = CampaignDef.Load(CampaignDef.PathOf(_dataDir, faction));
        return def;
    }

    /// <summary>The progress file path of a faction.</summary>
    public string ProgressPath(string faction) =>
        _profileDir == null ? (_coop ? CampaignProgress.CoopPathFor(faction) : CampaignProgress.DefaultPath(faction))
            : Path.Combine(_profileDir, (_coop ? "campaign_coop_" : "campaign_") + faction + ".toml");

    /// <summary>C-04-03: true for the co-op campaign service (its files are the co-op files).</summary>
    public bool IsCoop => _coop;

    /// <summary>Loads a faction's progress from disk (empty when missing or unreadable).</summary>
    public CampaignProgress Progress(string faction)
    {
        CampaignProgress p = CampaignProgress.Load(faction, ProgressPath(faction));
        return File.Exists(CampaignDef.PathOf(_dataDir, faction)) ? DropUnknownChoices(Campaign(faction), p) : p;
    }

    /// <summary>
    /// S67 PT-83: a <c>[choice]</c> entry that names no option of its slot is dropped with a warning. Kept, it would mark both options of the
    /// slot as not taken and lock the slot for good.
    /// </summary>
    private static CampaignProgress DropUnknownChoices(CampaignDef def, CampaignProgress p)
    {
        if (p.Choices is not { Count: > 0 } choices) return p;
        var kept = new SortedDictionary<string, string>(StringComparer.Ordinal);
        foreach (KeyValuePair<string, string> kv in choices)
        {
            CampaignMission? slot = def.Missions.FirstOrDefault(m => m.Id == kv.Key && m.Alternative != null);
            if (slot != null && (kv.Value == slot.Id || kv.Value == slot.Alternative)) kept[kv.Key] = kv.Value;
            else Console.Error.WriteLine($"campaign: {def.Faction} choice '{kv.Key}' names '{kv.Value}', which is not an option of that slot; the entry was dropped");
        }

        return kept.Count == choices.Count ? p : p with { Choices = kept };
    }

    /// <summary>Every completed mission id over all factions' progress files.</summary>
    public IReadOnlyList<string> CompletedAnywhere() =>
        Factions.SelectMany(f => Progress(f).Completed).Distinct().ToList();

    /// <summary>True when the faction can be started (its <c>open_after</c> rule, plan 2.4).</summary>
    public bool IsFactionOpen(string faction) => Campaign(faction).IsOpen(CompletedAnywhere());

    /// <summary>The state of one mission under a progress record. A mission not in the campaign is Locked.</summary>
    public CampaignMissionState StateOf(string faction, string missionId, CampaignProgress progress)
    {
        CampaignDef def = Campaign(faction);
        CampaignMission? slot = def.SlotOf(missionId);
        // C-03: once a slot is decided, the other option is "not taken" and cannot be started; the won one stays replayable.
        if (slot?.Alternative != null && progress.ChoiceOf(slot.Id) is { } won && won != missionId) return CampaignMissionState.NotTaken;
        if (progress.IsCompleted(missionId)) return CampaignMissionState.Completed;
        return def.IsMissionAvailable(missionId, progress) ? CampaignMissionState.Next : CampaignMissionState.Locked;
    }

    /// <summary>C-03: the state of a whole row. For a choice slot: Completed once either option is won, else Next or Locked by the slot's requirements.</summary>
    public CampaignMissionState SlotStateOf(string faction, CampaignMission slot, CampaignProgress progress)
    {
        if (slot.Alternative == null) return StateOf(faction, slot.Id, progress);
        if (progress.IsCompleted(slot.Id) || progress.IsCompleted(slot.Alternative)) return CampaignMissionState.Completed;
        return Campaign(faction).IsMissionAvailable(slot.Id, progress) ? CampaignMissionState.Next : CampaignMissionState.Locked;
    }

    /// <summary>The mission-select rows of a faction in play order.</summary>
    public IReadOnlyList<CampaignMissionEntry> Missions(string faction)
    {
        CampaignProgress p = Progress(faction);
        return Campaign(faction).Missions
            .Select(m => new CampaignMissionEntry(m.Id, SlotStateOf(faction, m, p), MissionExists(m.Id) || (m.Alternative != null && MissionExists(m.Alternative)),
                m.Alternative, m.Alternative == null ? null : p.ChoiceOf(m.Id)))
            .ToList();
    }

    /// <summary>
    /// The human player's allow-list at mission start (plan 3.3): the mission's own restriction (<c>[players].tech</c>) plus <c>starts_with</c>
    /// plus the campaign tech set, sorted. Empty when the mission restricts nobody (no player tech and no starts_with): the set only lifts
    /// within a restriction and never adds one.
    /// </summary>
    public static IReadOnlyList<string> AllowListFor(MissionDef def, CampaignProgress progress) => AllowListFor(def, progress.TechSet);

    /// <summary>The allow-list for a campaign tech set (see <see cref="AllowListFor(MissionDef, CampaignProgress)"/>).</summary>
    public static IReadOnlyList<string> AllowListFor(MissionDef def, IEnumerable<string> campaignTech)
    {
        MissionPlayer? human = def.Players.FirstOrDefault(p => p.Role == "human");
        if (human == null || (human.Tech == null && def.StartsWith.Count == 0)) return Array.Empty<string>();
        var set = new SortedSet<string>(StringComparer.Ordinal);
        if (human.Tech != null) foreach (string id in human.Tech) set.Add(id);
        foreach (string id in def.StartsWith) set.Add(id);
        foreach (string id in campaignTech) set.Add(id);
        return set.ToList();
    }

    /// <summary>
    /// S67 PT-77: the campaign tech a mission had on its first play: the <c>unlocks_on_win</c> of the missions before it in play order that
    /// were won (for a choice slot, the option that was won). A replay of an early mission gets this set, not the whole tech set.
    /// </summary>
    public static IReadOnlyList<string> TechAtFirstPlay(CampaignDef campaign, string dataDir, string missionId, CampaignProgress progress)
    {
        var set = new SortedSet<string>(StringComparer.Ordinal);
        foreach (CampaignMission slot in campaign.Missions)
        {
            if (slot.Id == missionId || slot.Alternative == missionId) break;
            foreach (string? id in new[] { slot.Id, slot.Alternative })
            {
                if (id is null || !progress.IsCompleted(id)) continue;
                foreach (string tech in MissionLoader.Load(MissionLoader.FolderOf(dataDir, id)).UnlocksOnWin) set.Add(tech);
            }
        }
        return set.ToList();
    }

    /// <summary>
    /// The campaign tech a mission starts with (S67 PT-77): a mission not yet won gets the progress tech set, and a replay of a won mission
    /// gets <see cref="TechAtFirstPlay"/>. A mission outside any campaign file gets the progress tech set.
    /// </summary>
    public static IReadOnlyList<string> CampaignTechAtStart(string dataDir, string missionId, string faction, CampaignProgress progress)
    {
        if (!progress.IsCompleted(missionId)) return progress.TechSet;
        string path = CampaignDef.PathOf(dataDir, faction);
        if (faction.Length == 0 || !File.Exists(path)) return progress.TechSet;
        CampaignDef campaign = CampaignDef.Load(path);
        return campaign.SlotOf(missionId) == null ? progress.TechSet : TechAtFirstPlay(campaign, dataDir, missionId, progress);
    }

    /// <summary>The mission definition with the allow-list put in the human player's tech (what the sim's existing restriction path reads).</summary>
    public static MissionDef WithAllowList(MissionDef def, IReadOnlyList<string> allow)
    {
        if (allow.Count == 0) return def;
        return Rts.Scripting.MissionReplay.WithHumanTech(def, allow);
    }

    /// <summary>
    /// Sets up a campaign mission: checks the faction is open and the mission available (completed missions may be replayed), computes the
    /// allow-list from the saved progress and builds the game with it.
    /// </summary>
    /// <param name="rulesDir">The data/rules directory.</param>
    /// <param name="faction">Campaign faction.</param>
    /// <param name="missionId">Mission id.</param>
    /// <param name="difficulty">Skirmish tier 1..5 (the AI strength).</param>
    /// <exception cref="InvalidOperationException">The faction is locked, or the mission is locked or not in the campaign.</exception>
    public CampaignStart Start(string rulesDir, string faction, string missionId, int difficulty)
    {
        if (difficulty is < 1 or > 5) throw new ArgumentOutOfRangeException(nameof(difficulty), "difficulty must be 1..5");
        if (!IsFactionOpen(faction)) throw new InvalidOperationException($"the {faction} campaign is not open yet");
        CampaignProgress progress = Progress(faction);
        CampaignMissionState state = StateOf(faction, missionId, progress);
        if (state == CampaignMissionState.Locked)
            throw new InvalidOperationException($"mission '{missionId}' is locked in the {faction} campaign");
        if (state == CampaignMissionState.NotTaken)
            throw new InvalidOperationException($"mission '{missionId}' was not taken in the {faction} campaign (the other option of its choice was won)");
        return Build(rulesDir, faction, missionId, difficulty, progress);
    }

    /// <summary>
    /// PT-5: sets up a campaign mission whose choice option was not taken (the other option of its slot was won since the save). It plays
    /// exactly as <see cref="Start"/> does, but its result is not recorded: <see cref="IsUntaken"/> is true for it, and
    /// <see cref="RecordWin"/> refuses it. Throws like <see cref="Start"/> when the faction is locked or the mission is not an untaken option.
    /// </summary>
    /// <exception cref="InvalidOperationException">The faction is locked, or the mission is not an untaken option of its campaign.</exception>
    public CampaignStart StartUnrecorded(string rulesDir, string faction, string missionId, int difficulty)
    {
        if (difficulty is < 1 or > 5) throw new ArgumentOutOfRangeException(nameof(difficulty), "difficulty must be 1..5");
        if (!IsFactionOpen(faction)) throw new InvalidOperationException($"the {faction} campaign is not open yet");
        CampaignProgress progress = Progress(faction);
        if (!IsUntaken(faction, missionId))
            throw new InvalidOperationException($"mission '{missionId}' is not an untaken option in the {faction} campaign");
        return Build(rulesDir, faction, missionId, difficulty, progress);
    }

    /// <summary>PT-5: true when the mission is the not-taken other option of a choice slot (<see cref="CampaignMissionState.NotTaken"/>).</summary>
    public bool IsUntaken(string faction, string missionId) =>
        StateOf(faction, missionId, Progress(faction)) == CampaignMissionState.NotTaken;

    private CampaignStart Build(string rulesDir, string faction, string missionId, int difficulty, CampaignProgress progress)
    {
        MissionDef def = MissionLoader.Load(MissionLoader.FolderOf(_dataDir, missionId));
        IReadOnlyList<string> allow = AllowListFor(def, CampaignTechAtStart(_dataDir, missionId, faction, progress));
        MissionGame game = MissionGame.Create(rulesDir, missionId, difficulty, d => WithAllowList(d, allow));
        game.Host.SetDifficulty(Math.Clamp(difficulty, 1, 5));   // M8-03: the script's Mission.Difficulty(); set before the first Step (OnInit runs on tick 1)
        if (progress.Choices is { Count: > 0 })
            game.Host.SetCampaignChoices(progress.Choices.Values);   // S54 C-03 (D-359): the script's Mission.Chose(id); the "mission" state part saves it
        return new CampaignStart(game, faction, allow, difficulty);
    }

    /// <summary>
    /// Records a won mission: adds its <c>unlocks_on_win</c> ids to the tech set, marks it completed with the difficulty, calls
    /// <see cref="ArchiveProgress.MarkCampaignMission"/> and saves both files. Returns the new progress.
    /// </summary>
    /// <exception cref="InvalidOperationException">The mission is not in the faction's campaign.</exception>
    public CampaignProgress RecordWin(string faction, string missionId, int difficulty)
    {
        CampaignMission slot = Campaign(faction).SlotOf(missionId)
            ?? throw new InvalidOperationException($"mission '{missionId}' is not in the {faction} campaign");
        CampaignProgress current = Progress(faction);
        if (StateOf(faction, missionId, current) == CampaignMissionState.NotTaken)
            throw new InvalidOperationException($"mission '{missionId}' was not taken in the {faction} campaign (the other option of its choice was won)");
        MissionDef def = MissionLoader.Load(MissionLoader.FolderOf(_dataDir, missionId));
        CampaignProgress next = current.WithWin(missionId, difficulty, def.UnlocksOnWin, slot.Alternative != null ? slot.Id : null);
        LastWinSaved = next.Save(ProgressPath(faction));
        _archive.MarkCampaignMission(missionId);
        // S18 GS-01: mark a fresh copy of the file, not the one read when the Campaign screen opened, so unlocks the game's ArchiveTracker
        // wrote since then (encounters, research) are kept.
        ArchiveProgress fresh = ArchiveProgress.Load(_archivePath);
        fresh.MarkCampaignMission(missionId);
        fresh.Save(_archivePath);
        return next;
    }

    /// <summary>S18 GS-05: false when the last <see cref="RecordWin"/> could not write the campaign progress file (the win is then not kept).</summary>
    public bool LastWinSaved { get; private set; } = true;

    /// <summary>S18 MIS-02: the campaign mission a mission host runs, or null when it is not one (the tutorial, or a mission outside its faction's campaign).</summary>
    public CampaignMissionRef? CampaignMissionOf(MissionHost host)
    {
        ArgumentNullException.ThrowIfNull(host);
        string faction = host.Def.Faction;
        if (faction.Length == 0 || !Factions.Contains(faction)) return null;
        if (Campaign(faction).SlotOf(host.Def.Id) == null) return null;
        // Start sets the script tier to the campaign tier, and the "mission" state part saves it, so a restored host still knows it.
        return new CampaignMissionRef(faction, host.Def.Id, Math.Clamp(host.DifficultyTier, 1, 5));
    }

    private bool MissionExists(string id) => Directory.Exists(MissionLoader.FolderOf(_dataDir, id));
}
