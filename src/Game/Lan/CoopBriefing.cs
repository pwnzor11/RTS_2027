// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Net;

namespace Rts.Game.Lan;

/// <summary>One commander on the briefing: who, and whether they pressed Ready.</summary>
/// <param name="Peer">Peer id.</param>
/// <param name="Name">Display name.</param>
/// <param name="Ready">True once Ready was pressed.</param>
/// <param name="Present">False once the peer left during the briefing.</param>
public sealed record CoopBriefingPeer(int Peer, string Name, bool Ready, bool Present);

/// <summary>
/// C-04-03 (D-364, design 24 §3.11): the wait between the host's Start and tick 0 of a co-op mission, with no graphics. Both machines show
/// the briefing, each commander presses Ready, and the HOST starts the match when everyone present is ready. Nothing new is on the wire
/// (NetProtocol is unchanged): a guest sends <see cref="NetMessage.Ready"/> to the host to say it is ready, and the host answers every
/// peer with <see cref="NetMessage.Ready"/>(true) as "begin" (the briefing is the only place those messages travel after the Start). The
/// transport is the match's own; the briefing pumps it until <see cref="Go"/> and then hands it to <see cref="LanMatch.CreateScreen"/>.
/// A peer that leaves during the briefing is not waited for (the host starts without it; <see cref="MatchSetup"/> lists the peers that stayed);
/// a host that leaves ends the guest's briefing (<see cref="Ended"/>).
/// </summary>
public sealed class CoopBriefing
{
    private readonly LanMatchSetup _setup;
    private readonly SortedDictionary<int, bool> _ready = new();   // commander guests (the host is tracked separately)
    private readonly HashSet<int> _gone = new();
    private bool _localReady;

    /// <summary>Starts the wait for a co-op mission match (<paramref name="setup"/> must be a mission match).</summary>
    public CoopBriefing(LanMatchSetup setup)
    {
        _setup = setup ?? throw new ArgumentNullException(nameof(setup));
        if (!setup.IsMission) throw new ArgumentException("not a mission match", nameof(setup));
        foreach (int peer in setup.PeerSlots.Keys.Order())
            if (peer != 0) _ready[peer] = false;
    }

    /// <summary>True on the host.</summary>
    public bool IsHost => _setup.IsHost;

    /// <summary>True once this peer pressed Ready (a spectator is never "ready": it just waits).</summary>
    public bool LocalReady => _localReady;

    /// <summary>True when the host said begin (a guest), or when every commander present is ready (the host): create the match now.</summary>
    public bool Go { get; private set; }

    /// <summary>Why the briefing ended without a match (the host left, for a guest), else null.</summary>
    public string? Ended { get; private set; }

    /// <summary>True when a commander left during the briefing (the host shows "Your partner has left.").</summary>
    public bool PartnerLeft => _gone.Any(p => _setup.PeerSlots.ContainsKey(p));

    /// <summary>True when this peer is a commander (has a slot) and so presses Ready.</summary>
    public bool IsCommander => _setup.PeerSlots.ContainsKey(_setup.LocalPeer);

    /// <summary>The commanders in peer order, the host first, with their Ready state.</summary>
    public IReadOnlyList<CoopBriefingPeer> Commanders
    {
        get
        {
            var list = new List<CoopBriefingPeer>();
            foreach (int peer in _setup.PeerSlots.Keys.Order())
            {
                bool ready = peer == _setup.LocalPeer ? _localReady : peer == 0 ? _hostReady : _ready.GetValueOrDefault(peer);
                list.Add(new CoopBriefingPeer(peer, _setup.PeerNames.GetValueOrDefault(peer, "?"), ready, !_gone.Contains(peer)));
            }

            return list;
        }
    }

    private bool _hostReady;

    /// <summary>The setup to start the match with: the host's setup without the peers that left during the briefing.</summary>
    public LanMatchSetup MatchSetup
    {
        get
        {
            if (_gone.Count == 0) return _setup;
            return _setup with
            {
                PeerSlots = _setup.PeerSlots.Where(kv => !_gone.Contains(kv.Key)).ToDictionary(kv => kv.Key, kv => kv.Value),
                Spectators = _setup.Spectators.Where(p => !_gone.Contains(p)).ToList(),
            };
        }
    }

    /// <summary>Marks this peer ready (or not). A guest tells the host; the host checks whether everyone is ready on the next <see cref="Poll"/>.</summary>
    public void SetReady(bool ready)
    {
        if (Go || Ended is not null || !IsCommander || _localReady == ready) return;
        _localReady = ready;
        if (_setup.IsHost) _hostReady = ready;
        else Try(() => _setup.Transport.Send(0, new NetMessage.Ready(ready)));
    }

    /// <summary>Pumps the transport and handles what arrived. Stops reading at the host's begin so the match gets every later message.</summary>
    public void Poll(long nowMicroseconds)
    {
        if (Go || Ended is not null) return;
        INetTransport t = _setup.Transport;
        t.Poll(nowMicroseconds);
        while (!Go && Ended is null && t.TryReceive(out int from, out NetMessage message)) Handle(from, message);
        while (!Go && Ended is null && t.TryGetEvent(out PeerEvent e))
        {
            if (e.Connected) continue;
            if (_setup.IsHost && e.Peer > 0) _gone.Add(e.Peer);
            else if (!_setup.IsHost && e.Peer == 0) Ended = "Lost the connection to the host" + (e.Reason.Length > 0 ? ": " + e.Reason : ".");
        }

        if (_setup.IsHost && !Go && Ended is null && _hostReady && _ready.All(kv => kv.Value || _gone.Contains(kv.Key)))
        {
            Go = true;
            Try(() => t.Broadcast(new NetMessage.Ready(true)));
        }
    }

    private void Handle(int from, NetMessage message)
    {
        switch (message)
        {
            case NetMessage.Ready r when _setup.IsHost && _ready.ContainsKey(from): _ready[from] = r.IsReady; break;
            case NetMessage.Ready r when !_setup.IsHost && from == 0 && r.IsReady: Go = true; break;
            case NetMessage.Bye b when _setup.IsHost && from > 0: _gone.Add(from); break;
            case NetMessage.Bye b when !_setup.IsHost && from == 0:
                Ended = string.IsNullOrEmpty(b.Reason) ? "The host closed the game." : b.Reason;
                break;
            case NetMessage.Ping p: Try(() => _setup.Transport.Send(from, new NetMessage.Pong(p.Stamp), reliable: false)); break;
        }
    }

    private static void Try(Action send)
    {
        try { send(); }
        catch (Exception e) when (e is ObjectDisposedException or InvalidOperationException or System.Net.Sockets.SocketException)
        {
            // best effort: the other side times us out
        }
    }
}
