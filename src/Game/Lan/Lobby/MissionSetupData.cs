// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Game.Campaign;
using Rts.Game.Screens;
using Rts.Net;
using Rts.Scripting;

namespace Rts.Game.Lan.Lobby;

/// <summary>
/// C-04-02 (D-364, design 24 §3.2, §3.5, §6): the Start setup of a campaign mission played over LAN under shared control. Everything a
/// peer needs to build the mission travels here, decided by the host alone: the mission, the script hash, the tier, the C-03 campaign
/// choices and the human slot's start tech (the allow-list the host computed from its own progress). A guest builds the mission ONLY from
/// this record and never reads its own progress files, so every peer starts the same simulation whatever its own campaign holds. Fields
/// mirror the format-17 replay mission part (<see cref="Rts.Sim.Replay.ReplayMission"/>): tier, choices, start tech.
/// </summary>
/// <param name="Faction">Campaign faction id ("authority", "directorate", "left_behind", "expedition"); must equal the mission's own.</param>
/// <param name="MissionId">Mission folder name under data/missions.</param>
/// <param name="ScriptHash">The host's hash of the mission script (<see cref="MissionHost.SourceHash"/>); a peer whose script differs refuses the start.</param>
/// <param name="Tier">Difficulty tier 1..5: the script's <c>Mission.Difficulty()</c> and the mission AI's tier.</param>
/// <param name="Choices">The won mission ids of the host's C-03 choices (<c>Mission.Chose</c>), sorted, no duplicates.</param>
/// <param name="StartTech">The human slot's tech list as the mission starts with it (null = the mission's own definition, unchanged).</param>
/// <param name="SimSeed">Seed of the host's AI drivers. The simulation itself runs on the mission's own seed (mission.toml), as solo play and replays do.</param>
/// <param name="PeerSlots">Peer id to player id. Under shared control every commander peer maps to the one human player (two peers on one id is legal).</param>
/// <param name="Spectators">Spectator peer ids.</param>
/// <param name="Names">Display name of every peer.</param>
/// <param name="CommandDelay">2, 3 or 4 ticks.</param>
public sealed record MissionSetupData(string Faction, string MissionId, ulong ScriptHash, int Tier, IReadOnlyList<string> Choices,
    IReadOnlyList<string>? StartTech, ulong SimSeed, IReadOnlyDictionary<int, int> PeerSlots, IReadOnlyList<int> Spectators,
    IReadOnlyDictionary<int, string> Names, int CommandDelay)
{
    /// <summary>Design 24 §3.1 (Q-108): most commander peers on the one human slot. The one constant to change for more.</summary>
    public const int MaxCommanders = 2;

    /// <summary>Longest mission, faction, choice or tech id in bytes.</summary>
    public const int MaxIdBytes = 64;

    /// <summary>Most choice ids.</summary>
    public const int MaxChoices = 32;

    /// <summary>Most start tech ids.</summary>
    public const int MaxTech = 512;

    /// <summary>Value equality that compares the lists and maps by content (a record would compare them by reference).</summary>
    public bool Equals(MissionSetupData? other) =>
        other is not null && Faction == other.Faction && MissionId == other.MissionId && ScriptHash == other.ScriptHash && Tier == other.Tier
        && Choices.SequenceEqual(other.Choices)
        && (StartTech is null ? other.StartTech is null : other.StartTech is not null && StartTech.SequenceEqual(other.StartTech))
        && SimSeed == other.SimSeed && CommandDelay == other.CommandDelay
        && PeerSlots.OrderBy(p => p.Key).SequenceEqual(other.PeerSlots.OrderBy(p => p.Key))
        && Spectators.SequenceEqual(other.Spectators)
        && Names.OrderBy(n => n.Key).SequenceEqual(other.Names.OrderBy(n => n.Key));

    /// <inheritdoc/>
    public override int GetHashCode() => HashCode.Combine(MissionId, ScriptHash, Tier, Choices.Count, SimSeed);

    /// <summary>The replay mission part this setup starts (tier, choices and start tech as format 17 stores them).</summary>
    public Rts.Sim.Replay.ReplayMission ToReplayMission() => new(MissionId, ScriptHash, Tier, Choices, StartTech);

    /// <summary>The <see cref="LanMatchSetup"/> that hands the mission match to the in-game LAN code.</summary>
    public LanMatchSetup ToMatch(INetTransport transport, bool isHost, int localPeer) =>
        LanMatchSetup.ForMission(transport, isHost, localPeer, this);

    /// <summary>
    /// HOST ONLY: the setup of a campaign mission from the host's own progress record (design 24 §3.5: the host's co-op file decides the
    /// allow-list and the choices; C-04-03 passes that file's record). The guest never calls this. Checks nothing about whether the mission
    /// is open in <paramref name="progress"/>; that is the mission select's job.
    /// </summary>
    /// <param name="dataDir">The data folder (holds missions, maps, rules).</param>
    /// <param name="missionId">Mission folder name.</param>
    /// <param name="tier">Difficulty tier 1..5.</param>
    /// <param name="progress">The host's progress record for the mission's faction.</param>
    /// <param name="simSeed">Seed for the host's AI drivers.</param>
    /// <param name="peerSlots">Peer id to player id (every commander on the human player).</param>
    /// <param name="spectators">Spectator peer ids.</param>
    /// <param name="names">Display names.</param>
    /// <param name="commandDelay">2, 3 or 4.</param>
    /// <exception cref="InvalidDataException">The mission files are invalid.</exception>
    public static MissionSetupData ForHost(string dataDir, string missionId, int tier, CampaignProgress progress, ulong simSeed,
        IReadOnlyDictionary<int, int> peerSlots, IReadOnlyList<int> spectators, IReadOnlyDictionary<int, string> names,
        int commandDelay = NetProtocol.DefaultDelay)
    {
        ArgumentNullException.ThrowIfNull(progress);
        if (tier is < 1 or > 5) throw new ArgumentOutOfRangeException(nameof(tier), "tier must be 1..5");
        string folder = MissionLoader.FolderOf(dataDir, missionId);
        MissionDef def = MissionLoader.Load(folder);
        IReadOnlyList<string> allow = CampaignService.AllowListFor(def, CampaignService.CampaignTechAtStart(dataDir, missionId, def.Faction, progress));   // PT-77
        MissionDef started = CampaignService.WithAllowList(def, allow);
        IReadOnlyList<string>? tech = started.Players.FirstOrDefault(p => p.Role == "human")?.Tech;
        ulong hash = new MissionHost(def, File.ReadAllText(Path.Combine(folder, def.ScriptFile))).SourceHash;
        IReadOnlyList<string> choices = SortedChoices(progress.Choices?.Values ?? Enumerable.Empty<string>());
        return new MissionSetupData(def.Faction, def.Id, hash, tier, choices, tech?.ToArray(), simSeed, peerSlots, spectators, names, commandDelay);
    }

    /// <summary>Choice ids as the setup and the replay store them: non-empty, distinct, ordinal order.</summary>
    public static IReadOnlyList<string> SortedChoices(IEnumerable<string> ids) =>
        ids.Where(c => !string.IsNullOrEmpty(c)).Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToArray();

    /// <summary>True for an id the setup may carry: 1..<see cref="MaxIdBytes"/> ASCII letters, digits, '_' or '-' (never a path).</summary>
    public static bool IsSafeId(string? id)
    {
        if (string.IsNullOrEmpty(id) || id.Length > MaxIdBytes) return false;
        foreach (char c in id)
            if (!(c is >= 'a' and <= 'z' or >= 'A' and <= 'Z' or >= '0' and <= '9' or '_' or '-')) return false;
        return true;
    }
}
