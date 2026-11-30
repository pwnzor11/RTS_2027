// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Game.Screens;
using Rts.Game.Sprites;
using Rts.Net;
using Rts.Sim.Rules;

namespace Rts.Game.Lan.Lobby;

/// <summary>
/// What a client may ask for its own slot (the blob of <c>NetMessage.SlotRequest</c>): faction, colour, team, and optionally to move to
/// another open slot. The host checks it and answers with a new lobby state.
/// </summary>
/// <param name="Faction">Wanted faction.</param>
/// <param name="Colour">Wanted colour index.</param>
/// <param name="Team">Wanted team (0..3).</param>
/// <param name="MoveTo">Index of an open slot to move to, or -1 to stay.</param>
/// <param name="Prefer">C-04-05 (Q-111 b): a co-op guest's preferred C-03 option: a mission id, "" to clear it, null = no preference request (the other fields then mean what they always did).</param>
/// <param name="JoinAsCo">C-04-01 (D-364): "Join as co-commander": with <paramref name="MoveTo"/> naming a taken slot, share that slot instead of moving to an open one.</param>
public sealed record SlotChange(Faction Faction, int Colour, int Team, int MoveTo = -1, bool JoinAsCo = false, string? Prefer = null)
{
    /// <summary>Encodes the request.</summary>
    public byte[] Encode()
    {
        var w = new BlobWriter();
        w.U8(LobbyCodec.Version); w.U8((int)Faction); w.U8(Colour); w.U8(Team); w.U8(MoveTo + 1); w.Bool(JoinAsCo); w.Bool(Prefer is not null); if (Prefer is not null) w.Str(Prefer, MissionSetupData.MaxIdBytes);
        return w.ToArray();
    }

    /// <summary>Decodes a request; <see cref="InvalidDataException"/> on anything wrong.</summary>
    public static SlotChange Decode(byte[] blob)
    {
        var r = new BlobReader(blob);
        if (r.U8() != LobbyCodec.Version) throw new InvalidDataException("Unknown request version.");
        int faction = r.Ranged((int)Faction.Expedition, "faction");
        int colour = r.Ranged(PlayerColours.Count - 1, "colour");
        int team = r.Ranged(SkirmishSettings.MaxSlots - 1, "team");
        int move = r.Ranged(SkirmishSettings.MaxSlots, "slot") - 1;
        bool co = r.Bool();
        string? prefer = r.Bool() ? r.Str(MissionSetupData.MaxIdBytes) : null;
        r.End();
        if (prefer is { Length: > 0 } && !MissionSetupData.IsSafeId(prefer)) throw new InvalidDataException("Bad preferred mission.");
        if (co && move < 0) throw new InvalidDataException("Join as co-commander needs a slot.");
        return new SlotChange((Faction)faction, colour, team, move, co, prefer);
    }
}
