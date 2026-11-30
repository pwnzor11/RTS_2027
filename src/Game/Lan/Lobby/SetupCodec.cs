// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Game.Screens;
using Rts.Net;

namespace Rts.Game.Lan.Lobby;

/// <summary>
/// Encodes <see cref="SetupData"/> as the setup blob of <c>NetMessage.Start</c> and decodes it (M9-05). Versioned, bounded, strict.
/// C-04-02: the blob starts with a kind byte (<see cref="KindSkirmish"/> or <see cref="KindMission"/>); a mission blob carries a
/// <see cref="MissionSetupData"/> (wire change, covered by C-04-01's NetProtocol.Version 2).
/// </summary>
public static class SetupCodec
{
    /// <summary>C-04-02: the kind byte of a skirmish setup.</summary>
    public const byte KindSkirmish = 0;

    /// <summary>C-04-02: the kind byte of a campaign mission setup.</summary>
    public const byte KindMission = 1;

    /// <summary>
    /// C-04-01/C-04-02 (D-364): most peers on one player (a commander and a co-commander). Several peers may share a player; a peer may
    /// still appear only once.
    /// </summary>
    public const int MaxPeersPerPlayer = MissionSetupData.MaxCommanders;

    /// <summary>C-04-02: version of the mission setup layout after its kind byte.</summary>
    public const byte MissionVersion = 1;

    /// <summary>C-04-02: the kind byte of a setup blob; throws <see cref="InvalidDataException"/> when it is empty or of an unknown kind.</summary>
    public static byte KindOf(byte[] blob)
    {
        ArgumentNullException.ThrowIfNull(blob);
        if (blob.Length == 0) throw new InvalidDataException("Empty setup.");
        if (blob[0] is not (KindSkirmish or KindMission)) throw new InvalidDataException("Unknown setup kind.");
        return blob[0];
    }

    /// <summary>Encodes the settings.</summary>
    public static byte[] Encode(SetupData d)
    {
        ArgumentNullException.ThrowIfNull(d);
        var w = new BlobWriter();
        w.U8(KindSkirmish);
        w.U8(LobbyCodec.Version);
        LobbyCodec.WriteMap(w, d.Map);
        w.U64(d.SimSeed);
        w.U8(d.CommandDelay);
        LobbyCodec.WriteRules(w, d.Rules);
        w.U8(d.Slots.Count);
        foreach (SkirmishSlot s in d.Slots) LobbyCodec.WriteSlot(w, s);
        w.U8(d.PeerSlots.Count);
        foreach (KeyValuePair<int, int> p in d.PeerSlots.OrderBy(p => p.Key)) { w.I32(p.Key); w.U8(p.Value); }
        w.U8(d.Spectators.Count);
        foreach (int s in d.Spectators) w.I32(s);
        w.U8(d.Names.Count);
        foreach (KeyValuePair<int, string> n in d.Names.OrderBy(n => n.Key)) { w.I32(n.Key); w.Str(n.Value, LobbyData.MaxNameBytes); }
        return w.ToArray();
    }

    /// <summary>Decodes the settings; throws <see cref="InvalidDataException"/> on anything wrong (including peers without a name or slots out of range).</summary>
    public static SetupData Decode(byte[] blob)
    {
        var r = new BlobReader(blob);
        if (r.U8() != KindSkirmish) throw new InvalidDataException("Not a skirmish setup.");
        if (r.U8() != LobbyCodec.Version) throw new InvalidDataException("Unknown setup version.");
        LobbyMap map = LobbyCodec.ReadMap(r);
        ulong seed = r.U64();
        int delay = r.U8();
        if (!NetProtocol.DelayChoices.Contains(delay)) throw new InvalidDataException("Bad command delay.");
        MatchRules rules = LobbyCodec.ReadRules(r);
        int n = r.U8();
        if (n < SkirmishSettings.MinPlayers || n > SkirmishSettings.MaxSlots) throw new InvalidDataException("Bad slot count.");
        var slots = new List<SkirmishSlot>(n);
        for (int i = 0; i < n; i++) slots.Add(LobbyCodec.ReadSlot(r));

        int np = r.U8();
        if (np > SkirmishSettings.MaxSlots * MaxPeersPerPlayer) throw new InvalidDataException("Too many players.");
        var peerSlots = new Dictionary<int, int>();
        var perSlot = new int[n];
        for (int i = 0; i < np; i++)
        {
            int peer = r.I32();
            int slot = r.U8();
            if (peer < 0 || peer > 1000 || slot >= n || slots[slot].Kind != SlotKind.Human) throw new InvalidDataException("Bad player entry.");
            // C-04-01 (D-364): a co-commander shares its slot's player; a peer listed twice is still refused
            if (!peerSlots.TryAdd(peer, slot)) throw new InvalidDataException("Duplicate player entry.");
            if (++perSlot[slot] > MaxPeersPerPlayer) throw new InvalidDataException("Too many peers on one slot.");
        }

        int ns = r.U8();
        if (ns > NetProtocol.MaxSpectators) throw new InvalidDataException("Too many spectators.");
        var specs = new List<int>();
        for (int i = 0; i < ns; i++)
        {
            int peer = r.I32();
            if (peer < 0 || peer > 1000 || peerSlots.ContainsKey(peer) || specs.Contains(peer)) throw new InvalidDataException("Bad spectator.");
            specs.Add(peer);
        }

        int nn = r.U8();
        if (nn > SkirmishSettings.MaxSlots * MaxPeersPerPlayer + NetProtocol.MaxSpectators) throw new InvalidDataException("Too many names.");
        var names = new Dictionary<int, string>();
        for (int i = 0; i < nn; i++)
        {
            int peer = r.I32();
            if (!names.TryAdd(peer, r.Str(LobbyData.MaxNameBytes))) throw new InvalidDataException("Duplicate name.");
        }

        r.End();
        foreach (int p in peerSlots.Keys.Concat(specs)) if (!names.ContainsKey(p)) throw new InvalidDataException("A peer has no name.");
        return new SetupData(map, slots, seed, peerSlots, specs, names, delay) { Rules = rules };
    }

    /// <summary>C-04-02: encodes a campaign mission setup (kind <see cref="KindMission"/>). Throws <see cref="ArgumentException"/> on a value the decoder would refuse.</summary>
    public static byte[] Encode(MissionSetupData d)
    {
        ArgumentNullException.ThrowIfNull(d);
        Check(MissionSetupData.IsSafeId(d.Faction), "faction id");
        Check(MissionSetupData.IsSafeId(d.MissionId), "mission id");
        Check(d.Tier is >= 1 and <= 5, "tier");
        Check(NetProtocol.DelayChoices.Contains(d.CommandDelay), "command delay");
        IReadOnlyList<string> choices = MissionSetupData.SortedChoices(d.Choices);
        Check(choices.Count <= MissionSetupData.MaxChoices && choices.All(MissionSetupData.IsSafeId), "choices");
        Check(d.StartTech is null || (d.StartTech.Count <= MissionSetupData.MaxTech && d.StartTech.All(MissionSetupData.IsSafeId)), "start tech");
        Check(d.PeerSlots.Count is >= 1 and <= MissionSetupData.MaxCommanders, "commander count");
        Check(d.Spectators.Count <= NetProtocol.MaxSpectators, "spectator count");

        var w = new BlobWriter();
        w.U8(KindMission);
        w.U8(MissionVersion);
        w.Str(d.Faction, MissionSetupData.MaxIdBytes);
        w.Str(d.MissionId, MissionSetupData.MaxIdBytes);
        w.U64(d.ScriptHash);
        w.U8(d.Tier);
        w.U64(d.SimSeed);
        w.U8(d.CommandDelay);
        w.U8(choices.Count);
        foreach (string c in choices) w.Str(c, MissionSetupData.MaxIdBytes);
        // the start tech list exactly as the host's mission starts with it (its own order, as the replay's format 17 keeps it)
        w.Bool(d.StartTech is not null);
        if (d.StartTech is not null)
        {
            w.I32(d.StartTech.Count);
            foreach (string t in d.StartTech) w.Str(t, MissionSetupData.MaxIdBytes);
        }
        w.U8(d.PeerSlots.Count);
        foreach (KeyValuePair<int, int> p in d.PeerSlots.OrderBy(p => p.Key)) { w.I32(p.Key); w.U8(p.Value); }
        w.U8(d.Spectators.Count);
        foreach (int s in d.Spectators) w.I32(s);
        w.U8(d.Names.Count);
        foreach (KeyValuePair<int, string> n in d.Names.OrderBy(n => n.Key)) { w.I32(n.Key); w.Str(n.Value, LobbyData.MaxNameBytes); }
        return w.ToArray();
    }

    /// <summary>
    /// C-04-02: decodes a campaign mission setup; throws <see cref="InvalidDataException"/> on anything wrong. Several commander peers may
    /// share one player id (shared control, D-364), up to <see cref="MissionSetupData.MaxCommanders"/>. Whether the player id is the
    /// mission's human slot is checked when the mission is built (the codec does not read mission files).
    /// </summary>
    public static MissionSetupData DecodeMission(byte[] blob)
    {
        var r = new BlobReader(blob);
        if (r.U8() != KindMission) throw new InvalidDataException("Not a mission setup.");
        if (r.U8() != MissionVersion) throw new InvalidDataException("Unknown mission setup version.");
        string faction = Id(r, "faction");
        string mission = Id(r, "mission id");
        ulong scriptHash = r.U64();
        int tier = r.U8();
        if (tier is < 1 or > 5) throw new InvalidDataException("Bad tier.");
        ulong seed = r.U64();
        int delay = r.U8();
        if (!NetProtocol.DelayChoices.Contains(delay)) throw new InvalidDataException("Bad command delay.");
        int nc = r.U8();
        if (nc > MissionSetupData.MaxChoices) throw new InvalidDataException("Too many choices.");
        var choices = new string[nc];
        for (int i = 0; i < nc; i++)
        {
            choices[i] = Id(r, "choice");
            if (i > 0 && string.CompareOrdinal(choices[i - 1], choices[i]) >= 0) throw new InvalidDataException("Choices not sorted.");
        }
        string[]? tech = null;
        if (r.Bool())
        {
            int nt = r.I32();
            if (nt < 0 || nt > MissionSetupData.MaxTech) throw new InvalidDataException("Bad tech count.");
            tech = new string[nt];
            for (int i = 0; i < nt; i++) tech[i] = Id(r, "tech id");
        }

        int np = r.U8();
        if (np < 1 || np > MissionSetupData.MaxCommanders) throw new InvalidDataException("Bad commander count.");
        var peerSlots = new Dictionary<int, int>();
        for (int i = 0; i < np; i++)
        {
            int peer = r.I32();
            int player = r.U8();
            if (peer < 0 || peer > 1000) throw new InvalidDataException("Bad player entry.");
            if (!peerSlots.TryAdd(peer, player)) throw new InvalidDataException("Duplicate player entry.");
        }
        if (peerSlots.Values.Distinct().Count() != 1) throw new InvalidDataException("Commanders on different players.");   // shared control: one human slot

        int ns = r.U8();
        if (ns > NetProtocol.MaxSpectators) throw new InvalidDataException("Too many spectators.");
        var specs = new List<int>();
        for (int i = 0; i < ns; i++)
        {
            int peer = r.I32();
            if (peer < 0 || peer > 1000 || peerSlots.ContainsKey(peer) || specs.Contains(peer)) throw new InvalidDataException("Bad spectator.");
            specs.Add(peer);
        }

        int nn = r.U8();
        if (nn > MissionSetupData.MaxCommanders + NetProtocol.MaxSpectators) throw new InvalidDataException("Too many names.");
        var names = new Dictionary<int, string>();
        for (int i = 0; i < nn; i++)
        {
            int peer = r.I32();
            if (!names.TryAdd(peer, r.Str(LobbyData.MaxNameBytes))) throw new InvalidDataException("Duplicate name.");
        }

        r.End();
        foreach (int p in peerSlots.Keys.Concat(specs)) if (!names.ContainsKey(p)) throw new InvalidDataException("A peer has no name.");
        return new MissionSetupData(faction, mission, scriptHash, tier, choices, tech, seed, peerSlots, specs, names, delay);
    }

    private static string Id(BlobReader r, string what)
    {
        string id = r.Str(MissionSetupData.MaxIdBytes);
        if (!MissionSetupData.IsSafeId(id)) throw new InvalidDataException("Bad " + what + ".");
        return id;
    }

    private static void Check(bool ok, string what)
    {
        if (!ok) throw new ArgumentException("The mission setup has a bad " + what + ".");
    }
}
