// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Data;
using Rts.Game.Campaign;
using Rts.Game.Screens;
using Rts.Game.Sprites;
using Rts.Scripting;
using Rts.Net;
using Rts.Net.Discovery;
using Rts.Net.Udp;
using Rts.Sim.Rules;

namespace Rts.Game.Lan.Lobby;

/// <summary>
/// The host side of a LAN lobby (M9-05, M9-06, M9-13), without any screen: it owns the lobby state, checks each joiner's Hello
/// (<see cref="Handshake"/>), applies slot requests, ready flags and chat, sends a custom map to peers, and builds the final
/// <see cref="LanMatchSetup"/> on <see cref="Start"/>. The screen calls <see cref="Poll"/> every frame and the edit methods from its buttons.
/// Works over <see cref="UdpTransport"/> (pending peers are accepted or rejected) and over the in-process loopback transport (tests).
/// </summary>
public sealed class LobbyHost
{
    private const int MaxLines = 60;

    private readonly INetTransport _transport;
    private readonly UdpTransport? _udp;
    private readonly string _buildVersion;
    private readonly ulong _contentHash;
    private readonly string _userMapsDir;
    private readonly string _downloadedDir;
    private readonly Func<ulong> _seedSource;
    private readonly string? _rulesDir;
    private readonly List<string> _lines = new();
    private LobbyData _data;
    private int _nextTransfer;
    private bool _started;

    /// <summary>Creates the host side over a transport that is already listening.</summary>
    /// <param name="transport">The host transport (peer 0).</param>
    /// <param name="hostName">The host's display name.</param>
    /// <param name="contentHash">The host's <see cref="ContentHash"/>; joiners must match it.</param>
    /// <param name="buildVersion">The host's <c>BuildInfo.Version</c>; joiners must match it.</param>
    /// <param name="map">The first map.</param>
    /// <param name="userMapsDir">The player's own maps folder.</param>
    /// <param name="downloadedDir">Where downloaded maps are kept.</param>
    /// <param name="seedSource">The simulation seed for a map file (a generated map uses its own seed); null = a random one.</param>
    /// <param name="rulesDir">The rules folder, to find a curated map's file for the Expedition landing check (S63-LAN); null skips that check for curated maps.</param>
    public LobbyHost(INetTransport transport, string hostName, ulong contentHash, string buildVersion, LobbyMap map,
        string userMapsDir, string downloadedDir, Func<ulong>? seedSource = null, string? rulesDir = null)
    {
        _rulesDir = rulesDir;
        _transport = transport ?? throw new ArgumentNullException(nameof(transport));
        _udp = transport as UdpTransport;
        _contentHash = contentHash;
        _buildVersion = buildVersion;
        _userMapsDir = userMapsDir;
        _downloadedDir = downloadedDir;
        _seedSource = seedSource ?? (() => (ulong)Random.Shared.NextInt64(1, 1_000_000_000));
        _data = Initial(LobbyNames.Resolve(hostName), map);
    }

    /// <summary>The transport (the screen disposes it when the host leaves before the match).</summary>
    public INetTransport Transport => _transport;

    /// <summary>
    /// C-04-03: what co-op mode needs from the host's machine: the data folder and a <see cref="CampaignService"/> on the HOST's co-op files
    /// (<c>coop: true</c>). Null = no co-op mode (<see cref="SetCoopMode"/> refuses).
    /// </summary>
    public CoopHostContext? CoopContext { get; set; }

    /// <summary>The lobby as it stands.</summary>
    public LobbyData Data => _data;

    /// <summary>Bumped on every change, so a screen can tell when to redraw its rows.</summary>
    public int Revision { get; private set; }

    /// <summary>Status and chat lines, oldest first (the last <c>60</c> are kept).</summary>
    public IReadOnlyList<string> Lines => _lines;

    /// <summary>True once <see cref="Start"/> has run.</summary>
    public bool Started => _started;

    /// <summary>The first lobby: the host in slot 0, an open slot, and two closed ones.</summary>
    public static LobbyData Initial(string hostName, LobbyMap map) => new(hostName, map, new[]
    {
        new LobbySlotState(new SkirmishSlot(SlotKind.Human, Faction.Authority, SkirmishSettings.DefaultAiTier, 0, 0), 0, hostName, true),
        new LobbySlotState(new SkirmishSlot(SlotKind.Human, Faction.Authority, SkirmishSettings.DefaultAiTier, 1, 1)),
        new LobbySlotState(new SkirmishSlot(SlotKind.Closed, Faction.Authority, SkirmishSettings.DefaultAiTier, 2, 2)),
        new LobbySlotState(new SkirmishSlot(SlotKind.Closed, Faction.Authority, SkirmishSettings.DefaultAiTier, 3, 3)),
    }, Array.Empty<LobbySpectator>(), NetProtocol.DefaultDelay);

    /// <summary>What a LAN probe is told about this lobby.</summary>
    public DiscoveryInfo Announcement(int gamePort) => new(DiscoveryInfo.GameName, NetProtocol.Version, _data.HostName,
        _data.People, _data.Slots.Count(s => s.Slot.Kind == SlotKind.Human) * (_data.AllowSharedSlots ? 2 : 1) + NetProtocol.MaxSpectators, gamePort,
        !_started && (_data.OpenSlots > 0 || CoPlaceFree || _data.Spectators.Count < NetProtocol.MaxSpectators), _started);

    private bool CoPlaceFree => _data.AllowSharedSlots && _data.FirstSharableSlot() >= 0;

    // ---- the network side ----

    /// <summary>Pumps the transport and handles what arrived.</summary>
    public void Poll(long nowMicroseconds)
    {
        _transport.Poll(nowMicroseconds);
        while (_transport.TryReceive(out int from, out NetMessage message)) Handle(from, message);
        while (_transport.TryGetEvent(out PeerEvent e))
            if (!e.Connected && e.Peer > 0) RemovePeer(e.Peer, e.Reason);
    }

    private void Handle(int from, NetMessage message)
    {
        if (message is NetMessage.Hello hello)
        {
            if (from < 0 || !IsMember(from)) HandleHello(from, hello);
            return;
        }

        if (!IsMember(from)) return;
        switch (message)
        {
            case NetMessage.SlotRequest r:
                try { ApplyRequest(from, SlotChange.Decode(r.Blob)); }
                catch (InvalidDataException) { /* a bad request is ignored */ }
                break;
            case NetMessage.Ready r: SetReady(from, r.IsReady); break;
            case NetMessage.Chat c: Say(from, c.Text); break;
            case NetMessage.Ping p: _transport.Send(from, new NetMessage.Pong(p.Stamp), reliable: false); break;
            case NetMessage.Bye b: RemovePeer(from, b.Reason); break;
        }
    }

    private bool IsMember(int peer) => peer > 0 && (_data.SlotOf(peer) >= 0 || _data.Spectators.Any(s => s.Peer == peer));

    /// <summary>
    /// Checks a joiner's Hello in this order: protocol, game version, game data, game started, lobby full. Returns null to accept or the exact
    /// reason (both versions shown) to reject.
    /// </summary>
    public string? Handshake(NetMessage.Hello hello)
    {
        if (hello.Protocol != NetProtocol.Version)
            return $"Network protocol differs: you have {hello.Protocol}, the host has {NetProtocol.Version}. Install the same game version as the host.";
        if (hello.BuildVersion != _buildVersion)
            return $"Game version differs: you have {hello.BuildVersion}, the host has {_buildVersion}. Install the same game version as the host.";
        if (hello.ContentHash != _contentHash)
            return $"Game data differs: yours is {hello.ContentHash:x16}, the host's is {_contentHash:x16}. Use the same game version and mods as the host.";
        if (_started) return "The game has already started.";
        if (hello.Spectator)
            return _data.Spectators.Count >= NetProtocol.MaxSpectators ? "The lobby has no spectator places left." : null;
        return _data.OpenSlots == 0 && !CoPlaceFree ? "The lobby is full." : null;
    }

    private int LowestFreePeerId()
    {
        int id = 1;
        while (_data.Slots.Any(s => s.IsTaken && (s.Peer == id || s.CoPeer == id)) || _data.Spectators.Any(s => s.Peer == id)) id++;
        return id;
    }

    private void HandleHello(int from, NetMessage.Hello hello)
    {
        string? reason = Handshake(hello);
        if (reason is not null)
        {
            if (_udp is not null && from < 0) _udp.Reject(from, reason);
            else _transport.Send(from, new NetMessage.Reject(reason));
            return;
        }

        int id = from;
        if (from < 0)
        {
            // The lowest id nobody in the lobby holds; ids are reused so the 1000 cap of the codecs cannot be reached by joining and leaving (NETLLM-03).
            id = LowestFreePeerId();
            if (_udp is null || !_udp.Accept(from, id)) return;
        }

        var taken = _data.Slots.Where(s => s.IsTaken).SelectMany(s => s.HasCo ? new[] { s.Name, s.CoName } : new[] { s.Name }).Concat(_data.Spectators.Select(s => s.Name)).ToList();
        string name = LobbyNames.Unique(LobbyNames.Resolve(hello.PlayerName, LobbyNames.Fallback), taken);
        if (hello.Spectator)
            _data = _data with { Spectators = _data.Spectators.Append(new LobbySpectator(id, name)).ToList() };
        else
        {
            int slot = _data.Slots.ToList().FindIndex(s => s.IsOpen);
            var slots = _data.Slots.ToList();
            if (slot >= 0) slots[slot] = slots[slot] with { Peer = id, Name = name, Ready = false };
            else
            {
                // no open slot, but the host allows shared slots (the Handshake checked): the joiner becomes the co-commander of the first slot with room
                slot = _data.FirstSharableSlot();
                slots[slot] = slots[slot] with { CoPeer = id, CoName = name, CoReady = false };
            }
            _data = _data with { Slots = slots };
        }

        _transport.Send(id, new NetMessage.Welcome(id));
        AddLine(name + (hello.Spectator ? " joined as a spectator." : _data.IsCoPeer(id) ? " joined as co-commander." : " joined."));
        Changed();
        SendMap(id);
    }

    private void Changed()
    {
        // C-04-05: a preference belongs to the guest that marked it; with no guest in the host's slot it is cleared
        if (_data.Coop is { Prefer.Length: > 0 } c && !(_data.Slots.Count > 0 && _data.Slots[0].HasCo)) _data = _data with { Coop = c with { Prefer = "" } };
        Revision++;
        _transport.Broadcast(new NetMessage.LobbyState(LobbyCodec.Encode(_data)));
    }

    private void AddLine(string line)
    {
        _lines.Add(line);
        if (_lines.Count > MaxLines) _lines.RemoveAt(0);
        Revision++;
    }

    private void RemovePeer(int peer, string reason)
    {
        int slot = _data.SlotOf(peer);
        string? name = null;
        if (slot >= 0)
        {
            var slots = _data.Slots.ToList();
            LobbySlotState cur = slots[slot];
            if (cur.CoPeer == peer)
            {
                name = cur.CoName;
                slots[slot] = cur with { CoPeer = LobbySlotState.NoPeer, CoName = "", CoReady = false };
            }
            else
            {
                name = cur.Name;
                // the co-commander stays and takes the place of the player who left
                slots[slot] = cur.HasCo ? cur with { Peer = cur.CoPeer, Name = cur.CoName, Ready = cur.CoReady, CoPeer = LobbySlotState.NoPeer, CoName = "", CoReady = false } : cur.Emptied();
            }
            _data = _data with { Slots = slots };
        }
        else if (_data.Spectators.FirstOrDefault(s => s.Peer == peer) is { } spec)
        {
            name = spec.Name;
            _data = _data with { Spectators = _data.Spectators.Where(s => s.Peer != peer).ToList() };
        }

        if (name is null) return;
        AddLine($"{name} left" + (string.IsNullOrEmpty(reason) ? "." : $" ({reason})."));
        Changed();
    }

    // ---- chat, ready, requests ----

    /// <summary>Chat from the host or a peer: relayed to everyone and kept in <see cref="Lines"/>.</summary>
    public void Say(int fromPeer, string text)
    {
        text = (text ?? "").Trim();
        if (text.Length == 0) return;
        if (text.Length > NetCodec.MaxChatChars) text = text[..NetCodec.MaxChatChars];
        string name = fromPeer == 0 ? _data.HostName
            : NameOfPeer(fromPeer) ?? _data.Spectators.FirstOrDefault(s => s.Peer == fromPeer)?.Name ?? "?";
        AddLine($"{name}: {text}");
        _transport.Broadcast(new NetMessage.Chat(fromPeer, 0, text));
    }

    private string? NameOfPeer(int peer)
    {
        int slot = _data.SlotOf(peer);
        return slot < 0 ? null : _data.Slots[slot].CoPeer == peer ? _data.Slots[slot].CoName : _data.Slots[slot].Name;
    }

    private void SetReady(int peer, bool ready)
    {
        int slot = _data.SlotOf(peer);
        if (slot < 0) return;
        bool co = _data.Slots[slot].CoPeer == peer;
        if ((co ? _data.Slots[slot].CoReady : _data.Slots[slot].Ready) == ready) return;
        var slots = _data.Slots.ToList();
        slots[slot] = co ? slots[slot] with { CoReady = ready } : slots[slot] with { Ready = ready };
        _data = _data with { Slots = slots };
        Changed();
    }

    private void ApplyRequest(int peer, SlotChange change)
    {
        int slot = _data.SlotOf(peer);
        if (slot < 0) return;
        var slots = _data.Slots.ToList();
        bool isCo = slots[slot].CoPeer == peer;
        if (change.Prefer is not null)
        {
            if (isCo) ApplyPreference(change.Prefer);   // C-04-05: only the guest (the co-commander) may mark a preference
            return;
        }

        if (change.JoinAsCo)
        {
            // "Join as co-commander": only when the host allows shared slots, into another taken slot that has no second human yet; a player who
            // already shares a slot, or who has a co-commander of their own, cannot (leave first)
            int to = change.MoveTo;
            if (!_data.AllowSharedSlots || isCo || slots[slot].HasCo || to == slot || to >= slots.Count || !slots[to].IsTaken || slots[to].HasCo) return;
            LobbySlotState me = slots[slot];
            slots[to] = slots[to] with { CoPeer = me.Peer, CoName = me.Name, CoReady = false };
            slots[slot] = slots[slot].Emptied();
            _data = _data with { Slots = slots };
            Changed();
            return;
        }

        if (isCo)
        {
            // a co-commander does not own the slot's faction, colour or team; it may only leave for an open slot of its own
            if (change.MoveTo < 0 || change.MoveTo >= slots.Count || !slots[change.MoveTo].IsOpen) return;
            slots[change.MoveTo] = slots[change.MoveTo] with { Peer = peer, Name = slots[slot].CoName, Ready = false };
            slots[slot] = slots[slot] with { CoPeer = LobbySlotState.NoPeer, CoName = "", CoReady = false };
            _data = _data with { Slots = slots };
            Changed();
            return;
        }

        if (change.MoveTo >= 0)
        {
            if (change.MoveTo >= slots.Count || !slots[change.MoveTo].IsOpen) return;
            LobbySlotState me = slots[slot];
            // the co-commander (if any) goes along with the player to the new slot
            slots[change.MoveTo] = slots[change.MoveTo] with { Peer = me.Peer, Name = me.Name, Ready = false, CoPeer = me.CoPeer, CoName = me.CoName, CoReady = false };
            slots[slot] = slots[slot].Emptied();
            slot = change.MoveTo;
        }

        SkirmishSlot s = slots[slot].Slot;
        int colour = change.Colour;
        bool colourTaken = slots.Where((x, i) => i != slot && x.Slot.Kind != SlotKind.Closed).Any(x => x.Slot.Colour == colour);
        if (colourTaken) colour = s.Colour;
        if (!RuleCounts.IsPlayable(change.Faction)) return;
        slots[slot] = slots[slot].Unready() with { Slot = s with { Faction = change.Faction, Colour = colour, Team = change.Team } };
        _data = _data with { Slots = slots };
        Changed();
    }

    /// <summary>C-04-05 (Q-111 b): records the guest's preferred option of the open C-03 slot ("" clears it); anything else is ignored. The host's pick is not affected.</summary>
    private void ApplyPreference(string id)
    {
        if (_started || _data.Coop is not { ChoiceOpen: true } coop || CoopContext is not { } ctx || id == coop.Prefer) return;
        if (id.Length > 0 && CoopChoiceView.OptionsOf(ctx.DataDir, coop.Faction, coop.MissionId)?.Contains(id) != true) return;
        _data = _data with { Coop = coop with { Prefer = id } };
        Changed();
    }

    // ---- host edits ----

    /// <summary>Sets what slot <paramref name="index"/> (not the host's own, slot 0) is: Human (open), Ai or Closed. A player in it is sent away.</summary>
    public void SetSlotKind(int index, SlotKind kind)
    {
        if (index < 1 || index >= _data.Slots.Count || _started || _data.IsCoop) return;   // C-04-03: co-op keeps slot 1..3 closed
        var slots = _data.Slots.ToList();
        LobbySlotState cur = slots[index];
        if (cur.Slot.Kind == kind) return;
        if (cur.HasCo) Kick(cur.CoPeer, "The host closed your slot.");
        if (cur.IsTaken) Kick(cur.Peer, "The host closed your slot.");
        slots = _data.Slots.ToList();
        SkirmishSlot s = slots[index].Slot with { Kind = kind };
        if (kind == SlotKind.Human) s = s with { Handicap = SlotOptions.ForHuman(s.Handicap) };   // S38 (M5-15): an edge above 100 is for AI slots only
        if (kind != SlotKind.Closed && slots.Where((x, i) => i != index && x.Slot.Kind != SlotKind.Closed).Any(x => x.Slot.Colour == s.Colour))
            s = s with { Colour = FreeColour(slots, index) };
        slots[index] = new LobbySlotState(s);
        _data = _data with { Slots = slots };
        Changed();
    }

    /// <summary>Replaces the slot choices (faction, tier, team, colour, options) of slot <paramref name="index"/>; a player in it must ready again. The kind is not changed here.</summary>
    public void UpdateSlot(int index, Func<SkirmishSlot, SkirmishSlot> change)
    {
        if (index < 0 || index >= _data.Slots.Count || _started) return;
        var slots = _data.Slots.ToList();
        SkirmishSlot before = slots[index].Slot;
        SkirmishSlot after = change(before) with { Kind = before.Kind };
        if (after == before) return;
        slots[index] = slots[index] with { Slot = after, Ready = index == 0 && slots[index].Ready, CoReady = false };
        _data = _data with { Slots = slots };
        Changed();
    }

    /// <summary>Moves slot <paramref name="index"/> to the next colour nobody else uses.</summary>
    public void CycleColour(int index)
    {
        if (index < 0 || index >= _data.Slots.Count) return;
        var slots = _data.Slots.ToList();
        for (int k = 1; k <= PlayerColours.Count; k++)
        {
            int c = (slots[index].Slot.Colour + k) % PlayerColours.Count;
            if (slots.Where((x, i) => i != index && x.Slot.Kind != SlotKind.Closed).Any(x => x.Slot.Colour == c)) continue;
            UpdateSlot(index, s => s with { Colour = c });
            return;
        }
    }

    private static int FreeColour(List<LobbySlotState> slots, int except)
    {
        for (int c = 0; c < PlayerColours.Count; c++)
            if (!slots.Where((x, i) => i != except && x.Slot.Kind != SlotKind.Closed).Any(x => x.Slot.Colour == c)) return c;
        return slots[except].Slot.Colour;
    }

    /// <summary>Sends a player away (Bye with <paramref name="reason"/>) and frees their slot.</summary>
    public void Kick(int peer, string reason = "You were removed by the host.")
    {
        if (!IsMember(peer)) return;
        if (_udp is not null) _udp.Disconnect(peer, reason);
        else _transport.Send(peer, new NetMessage.Bye(reason));
        RemovePeer(peer, "removed");
    }

    /// <summary>Changes the map. A player's own map must be on this machine; returns false (and changes nothing) when it is not or is too large to send.</summary>
    public bool SetMap(LobbyMap map)
    {
        if (_started || _data.IsCoop) return false;   // C-04-03: in co-op the map is the mission's
        if (map.IsCustom)
        {
            string? path = map.FindCustom(_userMapsDir, _downloadedDir);
            if (path is null) { AddLine("That map file is not here."); return false; }
            if (new FileInfo(path).Length > MapReceiver.MaxBytes) { AddLine("That map is too large to send over the network."); return false; }
        }

        if (map == _data.Map) return true;
        _data = _data with { Map = map };
        UnreadyGuests();
        Changed();
        foreach (LobbySlotState s in _data.Slots)
        {
            if (s.IsTaken && s.Peer != 0) SendMap(s.Peer);
            if (s.HasCo) SendMap(s.CoPeer);
        }
        foreach (LobbySpectator sp in _data.Spectators) SendMap(sp.Peer);
        return true;
    }

    private void UnreadyForMap(int slot, bool keepHost = false)
    {
        var slots = _data.Slots.ToList();
        slots[slot] = keepHost ? slots[slot] with { CoReady = false } : slots[slot].Unready();
        _data = _data with { Slots = slots };
    }

    /// <summary>QOL-07 (D-313): sets the match rules (superweapon limit, reveal map). Un-readies every guest, as a map change does, so nobody starts on rules they did not see.</summary>
    public void SetRules(MatchRules rules)
    {
        if (_started || _data.IsCoop || !rules.IsValid || rules == _data.Rules) return;
        _data = _data with { Rules = rules };
        UnreadyGuests();
        Changed();
    }

    /// <summary>C-04-01 (D-364): lets a second human share a slot (co-op). Turning it off sends every co-commander away. Un-readies the guests.</summary>
    public void SetAllowSharedSlots(bool allow)
    {
        if (_started || allow == _data.AllowSharedSlots || (!allow && _data.IsCoop)) return;   // C-04-03: co-op always shares its slot
        if (!allow)
            foreach (LobbySlotState s in _data.Slots.ToList())
                if (s.HasCo) Kick(s.CoPeer, "The host turned shared slots off.");
        _data = _data with { AllowSharedSlots = allow };
        UnreadyGuests();
        Changed();
    }

    private void UnreadyGuests()
    {
        for (int i = 0; i < _data.Slots.Count; i++)
        {
            LobbySlotState s = _data.Slots[i];
            if (s.IsTaken && (s.Peer != 0 || s.HasCo)) UnreadyForMap(i, keepHost: s.Peer == 0);
        }
    }

    /// <summary>Sets the command delay (2, 3 or 4 ticks).</summary>
    public void SetDelay(int ticks)
    {
        if (_started || !NetProtocol.DelayChoices.Contains(ticks) || ticks == _data.CommandDelay) return;
        _data = _data with { CommandDelay = ticks };
        Changed();
    }

    private void SendMap(int peer)
    {
        if (!_data.Map.IsCustom) return;
        string? path = _data.Map.FindCustom(_userMapsDir, _downloadedDir);
        if (path is null) return;
        byte[] bytes;
        try { bytes = File.ReadAllBytes(path); }
        catch (IOException) { return; }
        catch (UnauthorizedAccessException) { return; }
        foreach (NetMessage.FileChunk chunk in MapChunker.Split(bytes, ++_nextTransfer)) _transport.Send(peer, chunk);
    }

    // ---- start ----

    /// <summary>The final settings if the lobby can start, else the first reason it cannot (null reason when it can).</summary>
    public SetupData? Preview(out string? why)
    {
        why = null;
        if (_started) { why = "The game has started."; return null; }
        foreach (LobbySlotState s in _data.Slots)
        {
            if (s.IsTaken && s.Peer != 0 && !s.Ready) { why = $"Waiting for {s.Name} to be ready."; return null; }
            if (s.HasCo && !s.CoReady) { why = $"Waiting for {s.CoName} to be ready."; return null; }
        }
        var slots = _data.Slots.Select(s => s.IsOpen ? s.Slot with { Kind = SlotKind.Closed } : s.Slot).ToList();
        int open = slots.Count(s => s.Kind != SlotKind.Closed);
        LobbyMap map = _data.Map;
        if (map.Generated is { } g)
        {
            // S63-LAN: an Expedition slot on a generated map gets an ocean edge, as in the skirmish setup (every peer gets it with the map)
            OceanEdges ocean = ExpeditionSetup.ResolveOcean(g.OceanEdges, ExpeditionSetup.HasExpedition(slots), out _);
            map = LobbyMap.FromGenerated(g with { Players = Math.Clamp(open, SkirmishSettings.MinPlayers, SkirmishSettings.MaxSlots), OceanEdges = ocean });
        }

        MapChoice? choice = map.Resolve(_userMapsDir, _downloadedDir);
        if (choice is null) { why = "The chosen map file is missing."; return null; }
        ulong seed = map.Generated?.Seed ?? _seedSource();
        var check = new SkirmishSettings(choice, slots, seed) { Rules = _data.Rules };
        IReadOnlyList<string> problems = check.Validate(SkirmishSettings.MaxSlots);
        if (problems.Count == 0 && choice.File is { } mapFile && ExpeditionSetup.HasExpedition(slots))
        {
            // S63-LAN: a hand-made map without a landing coast cannot take an Expedition slot (same rule and words as the skirmish setup)
            string? dir = _rulesDir;
            MapMeta? meta = dir is not null || Path.IsPathRooted(mapFile) ? ExpeditionSetup.ReadMeta(dir ?? "", mapFile) : null;
            if (ExpeditionSetup.LandingProblem(check, meta) is { } landing) problems = new[] { landing };
        }

        if (problems.Count > 0) { why = problems[0]; return null; }

        var peerSlots = new Dictionary<int, int>();
        var names = new Dictionary<int, string>();
        for (int i = 0; i < _data.Slots.Count; i++)
        {
            LobbySlotState s = _data.Slots[i];
            if (!s.IsTaken) continue;
            peerSlots[s.Peer] = i; names[s.Peer] = s.Name;
            if (s.HasCo) { peerSlots[s.CoPeer] = i; names[s.CoPeer] = s.CoName; }   // C-04-01: both peers command the same player
        }
        foreach (LobbySpectator sp in _data.Spectators) names[sp.Peer] = sp.Name;
        return new SetupData(map, slots, seed, peerSlots, _data.Spectators.Select(s => s.Peer).ToList(), names, _data.CommandDelay) { Rules = _data.Rules };
    }

    /// <summary>True when <see cref="Start"/> would work; <paramref name="why"/> says what is missing otherwise.</summary>
    public bool CanStart(out string? why)
    {
        if (_data.IsCoop)
        {
            PreviewCoop(out why);
            return why is null;
        }

        Preview(out why);
        return why is null;
    }

    /// <summary>
    /// Starts the match: sends Start (delay and setup blob) to every peer and returns the host's own <see cref="LanMatchSetup"/>; null (with
    /// <paramref name="why"/>) when the lobby is not ready. The lobby stops taking joins.
    /// </summary>
    public LanMatchSetup? Start(out string? why)
    {
        if (_data.IsCoop) return StartCoop(out why);
        SetupData? setup = Preview(out why);
        if (setup is null) return null;
        MapChoice choice = setup.Map.Resolve(_userMapsDir, _downloadedDir)!;
        _started = true;
        _transport.Broadcast(new NetMessage.Start(setup.CommandDelay, SetupCodec.Encode(setup)));
        Revision++;
        return setup.ToMatch(_transport, isHost: true, localPeer: 0, choice);
    }

    // ---- C-04-03 (D-364): co-op campaign mode ----

    /// <summary>
    /// Switches the lobby between "Skirmish" and "Co-op campaign" (design 24 §3.11). Co-op: shared slots forced on, only slot 0 is Human, a
    /// joiner becomes the co-commander of the host's slot (two humans at most; a guest in another slot moves in, any further one is sent
    /// away), the map is the mission's, and the host's co-op file decides faction, mission and tier. Needs <see cref="CoopContext"/> and an
    /// open mission; returns false (and changes nothing) otherwise. Back to skirmish: shared slots off, slot 1 opens again.
    /// </summary>
    public bool SetCoopMode(bool on)
    {
        if (_started) return false;
        if (!on)
        {
            if (_data.Coop is null) return true;
            // the co-commander gets a slot of its own (slot 1, open again) instead of being sent away
            var back = _data.Slots.ToList();
            LobbySlotState head = back[0];
            back[0] = head with { CoPeer = LobbySlotState.NoPeer, CoName = "", CoReady = false };
            var reopened = new LobbySlotState(back[1].Slot with { Kind = SlotKind.Human });
            back[1] = head.HasCo ? reopened with { Peer = head.CoPeer, Name = head.CoName, Ready = false } : reopened;
            _data = _data with { Slots = back, Coop = null, AllowSharedSlots = false, Map = LobbyMap.Curated };
            UnreadyGuests();
            Changed();
            return true;
        }

        if (_data.Coop is not null) return true;
        if (CoopContext is not { } ctx) return false;
        CoopLobby? first = CoopMissions.FirstChoice(ctx.Service, ctx.DataDir);
        if (first is null) { AddLine("No co-op mission is open yet."); return false; }

        // the first guest of slots 1..3 moves in as co-commander of slot 0; every other one is sent away
        (int Peer, string Name)? mover = null;
        foreach (LobbySlotState s in _data.Slots.Skip(1).ToList())
        {
            if (s.IsTaken && mover is null && !_data.Slots[0].HasCo) mover = (s.Peer, s.Name);
            else if (s.IsTaken) Kick(s.Peer, CoopSwitchReason);
            if (s.HasCo) Kick(s.CoPeer, CoopSwitchReason);
        }

        var slots = _data.Slots.ToList();
        for (int i = 1; i < slots.Count; i++) slots[i] = new LobbySlotState(slots[i].Slot with { Kind = SlotKind.Closed });
        slots[0] = slots[0].Unready() with { Ready = true, Slot = slots[0].Slot with { Faction = CoopMissions.SlotFaction(first.Faction) } };
        if (mover is { } m) slots[0] = slots[0] with { CoPeer = m.Peer, CoName = m.Name, CoReady = false };
        _data = _data with { Slots = slots, AllowSharedSlots = true, Coop = first, Map = LobbyMap.Curated, Rules = MatchRules.Default };
        Changed();
        return true;
    }

    private const string CoopSwitchReason = "The host switched to a co-op campaign for two commanders.";

    /// <summary>Picks the mission of the co-op lobby (it must be open in the host's co-op file); the tier moves to the one it was last won on.</summary>
    public bool SetCoopMission(string faction, string missionId)
    {
        if (_started || _data.Coop is null || CoopContext is not { } ctx) return false;
        if (!CoopMissions.IsStartable(ctx.Service, ctx.DataDir, faction, missionId)) return false;
        CoopLobby coop = CoopMissions.Make(ctx.Service, ctx.DataDir, faction, missionId, prefer: _data.Coop.Prefer);
        if (coop == _data.Coop) return true;
        ApplyCoop(coop);
        return true;
    }

    /// <summary>Sets the difficulty tier (1..5) of the co-op mission.</summary>
    public void SetCoopTier(int tier)
    {
        if (_started || _data.Coop is null || tier is < 1 or > 5 || tier == _data.Coop.Tier) return;
        ApplyCoop(_data.Coop with { Tier = tier });
    }

    private void ApplyCoop(CoopLobby coop)
    {
        var slots = _data.Slots.ToList();
        slots[0] = slots[0] with { Slot = slots[0].Slot with { Faction = CoopMissions.SlotFaction(coop.Faction) } };
        _data = _data with { Slots = slots, Coop = coop };
        UnreadyGuests();
        Changed();
    }

    /// <summary>
    /// The mission setup if the co-op lobby can start, else the first reason it cannot (null reason when it can). Built from the HOST's co-op
    /// progress file only: the guest's file is never read (design 24 §6). Both commanders are on the mission's one human player.
    /// </summary>
    public MissionSetupData? PreviewCoop(out string? why)
    {
        why = null;
        if (_started) { why = "The game has started."; return null; }
        if (_data.Coop is not { } coop || CoopContext is not { } ctx) { why = "This is not a co-op lobby."; return null; }
        if (!CoopMissions.IsStartable(ctx.Service, ctx.DataDir, coop.Faction, coop.MissionId)) { why = "That mission is not open in your co-op campaign."; return null; }
        try
        {
            MissionDef def = MissionLoader.Load(MissionLoader.FolderOf(ctx.DataDir, coop.MissionId));
            int human = def.Players.FirstOrDefault(p => p.Role == "human")?.Slot ?? 0;
            var peerSlots = new Dictionary<int, int>();
            var names = new Dictionary<int, string>();
            LobbySlotState s = _data.Slots[0];
            peerSlots[s.Peer] = human; names[s.Peer] = s.Name;
            if (s.HasCo) { peerSlots[s.CoPeer] = human; names[s.CoPeer] = s.CoName; }
            foreach (LobbySpectator sp in _data.Spectators) names[sp.Peer] = sp.Name;
            return MissionSetupData.ForHost(ctx.DataDir, coop.MissionId, coop.Tier, ctx.Service.Progress(coop.Faction), _seedSource(), peerSlots,
                _data.Spectators.Select(x => x.Peer).ToList(), names, _data.CommandDelay);
        }
        catch (Exception e) when (e is InvalidDataException or IOException or Rts.Data.RulesException)
        {
            why = "The mission cannot start: " + e.Message;
            return null;
        }
    }

    private LanMatchSetup? StartCoop(out string? why)
    {
        MissionSetupData? setup = PreviewCoop(out why);
        if (setup is null) return null;
        _started = true;
        _transport.Broadcast(new NetMessage.Start(setup.CommandDelay, SetupCodec.Encode(setup)));
        Revision++;
        return setup.ToMatch(_transport, isHost: true, localPeer: 0);
    }
}
