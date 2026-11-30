// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Game.Screens;
using Rts.Net;

namespace Rts.Game.Lan.Lobby;

/// <summary>
/// The whole lobby as the host broadcasts it (M9-05): host name, map, slots, spectators and command delay. Immutable; the host builds a new
/// value on every change and sends it (<see cref="LobbyCodec"/> turns it into the blob of <c>NetMessage.LobbyState</c>).
/// </summary>
/// <param name="HostName">The host's display name (also the lobby name in the join list).</param>
/// <param name="Map">The chosen map.</param>
/// <param name="Slots">2 to 4 slots, in screen order.</param>
/// <param name="Spectators">Watching peers (at most <see cref="NetProtocol.MaxSpectators"/>).</param>
/// <param name="CommandDelay">2, 3 or 4 ticks (Q-M9-c).</param>
public sealed record LobbyData(string HostName, LobbyMap Map, IReadOnlyList<LobbySlotState> Slots, IReadOnlyList<LobbySpectator> Spectators, int CommandDelay)
{
    /// <summary>QOL-07 (D-313): the match rules the host chose (superweapon limit, reveal map); the default is today's game.</summary>
    public MatchRules Rules { get; init; } = MatchRules.Default;

    /// <summary>C-04-01 (D-364): true when the host lets a second human share a slot (co-op); off by default, so skirmish lobbies behave as before.</summary>
    public bool AllowSharedSlots { get; init; }

    /// <summary>
    /// C-04-03 (D-364): the lobby is in "Co-op campaign" mode: the host's faction, mission and tier. Null = a skirmish lobby. In co-op mode
    /// <see cref="AllowSharedSlots"/> is on, only slot 0 is Human and the map is the mission's.
    /// </summary>
    public CoopLobby? Coop { get; init; }

    /// <summary>True in "Co-op campaign" mode.</summary>
    public bool IsCoop => Coop is not null;

    /// <summary>Longest display name, in UTF-8 bytes.</summary>
    public const int MaxNameBytes = 24;

    /// <summary>Slot index of a peer (as the player or as the co-commander), or -1 (spectators and strangers).</summary>
    public int SlotOf(int peer)
    {
        for (int i = 0; i < Slots.Count; i++) if (Slots[i].IsTaken && (Slots[i].Peer == peer || Slots[i].CoPeer == peer)) return i;
        return -1;
    }

    /// <summary>True when <paramref name="peer"/> is the co-commander of its slot.</summary>
    public bool IsCoPeer(int peer) => peer >= 0 && Slots.Any(s => s.HasCo && s.CoPeer == peer);

    /// <summary>Index of the first taken Human slot without a co-commander (host slot first), or -1.</summary>
    public int FirstSharableSlot() => Slots.ToList().FindIndex(s => s.IsTaken && !s.HasCo);

    /// <summary>Players in the lobby: taken Human slots, their co-commanders and spectators.</summary>
    public int People => Slots.Count(s => s.IsTaken) + Slots.Count(s => s.HasCo) + Spectators.Count;

    /// <summary>Open Human slots.</summary>
    public int OpenSlots => Slots.Count(s => s.IsOpen);

    /// <summary>Value equality that compares the lists element by element.</summary>
    public bool Equals(LobbyData? other) =>
        other is not null && HostName == other.HostName && Map == other.Map && CommandDelay == other.CommandDelay && Rules == other.Rules && AllowSharedSlots == other.AllowSharedSlots && Coop == other.Coop
        && Slots.SequenceEqual(other.Slots) && Spectators.SequenceEqual(other.Spectators);

    /// <inheritdoc />
    public override int GetHashCode() => HashCode.Combine(HostName, Map, CommandDelay, Slots.Count, Spectators.Count);
}
