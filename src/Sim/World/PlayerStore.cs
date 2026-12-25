// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Sim.Core;
using Rts.Sim.Rules;

namespace Rts.Sim.World;

/// <summary>
/// Per-player sim state, the "players" state part (M1.5, D-054, review B-3). One entry per player slot.
/// Team comes from the setup and never changes. Cash/Stored follow design 02 §2 (Cash uncapped, Stored capped
/// by storage; both spendable). PowerOut/PowerUse are recomputed by the economy (M2). Defeated is set by the
/// win-condition rule (M2). Mutate only inside Step (or via setup-time scenario code).
/// M3-01: <see cref="Faction"/> comes from the setup (<see cref="SimSetup.FactionOf"/>) and never changes; <see cref="Upgrades"/>
/// is the per-player upgrade mask (bit = index in SimRules.Upgrades), set when research finishes (M3-06). Both are written after
/// the M2 fields (appended at the end of the part).
/// </summary>
public sealed class PlayerStore : ISimStatePart
{
    public PlayerStore(SimSetup setup)
    {
        ArgumentNullException.ThrowIfNull(setup);
        Count = setup.PlayerCount;
        Team = new byte[Count];
        Cash = new int[Count];
        Stored = new int[Count];
        SalvageIncome = new int[Count];
        TrackSalvage = new bool[Count];
        PowerOut = new int[Count];
        PowerUse = new int[Count];
        Defeated = new bool[Count];
        Surrendered = new bool[Count];
        KeepAlive = new bool[Count];
        Faction = new Faction[Count];
        Upgrades = new ulong[Count];
        HandicapPercent = new int[Count];
        for (int p = 0; p < Count; p++)
        {
            Team[p] = setup.TeamOf((byte)p); Faction[p] = setup.FactionOf((byte)p);
            int h = setup.HandicapOf((byte)p);
            if (h < SimSetup.MinHandicap || h > SimSetup.MaxHandicap) throw new ArgumentException($"Handicap of player {p} must be {SimSetup.MinHandicap} to {SimSetup.MaxHandicap} percent.", nameof(setup));
            HandicapPercent[p] = h;
            if (h != SimSetup.DefaultHandicap) _hasHandicap = true;
        }
        if (setup.SuperweaponLimit < SimSetup.NoSuperweaponLimit || setup.SuperweaponLimit > SimSetup.MaxSuperweaponLimit)
            throw new ArgumentException($"Superweapon limit must be {SimSetup.NoSuperweaponLimit} to {SimSetup.MaxSuperweaponLimit}.", nameof(setup));
        _superweaponLimit = setup.SuperweaponLimit; _revealMap = setup.RevealMap;
    }

    private readonly bool _hasHandicap;
    // QOL-07 (D-313): the match rules (from the setup; constant). Written only when one is off its default, so other games keep their bytes.
    private readonly int _superweaponLimit;
    private readonly bool _revealMap;

    private bool HasMatchRules => _revealMap || _superweaponLimit != SimSetup.NoSuperweaponLimit;

    public string Name => "players";
    public int Count { get; }
    public readonly byte[] Team;
    public readonly int[] Cash;
    public readonly int[] Stored;
    /// <summary>S49 (Q-100 c): credits stored from wreck salvage only (hauler or salvager pays), counted when they reach the bank. Read by Lua Player.Salvaged. Written only when nonzero (flag bit 2 of the Defeated byte).</summary>
    public readonly int[] SalvageIncome;
    /// <summary>S49 (Q-100 c): mission hook (Lua Player.TrackSalvage). Only a tracked player's salvage is counted (and carried per hopper), so every other game keeps its bytes. Flag bit 3 of the Defeated byte.</summary>
    public readonly bool[] TrackSalvage;
    public readonly int[] PowerOut;
    public readonly int[] PowerUse;
    public readonly bool[] Defeated;
    /// <summary>
    /// S47 C-06: mission hook (Lua Player.KeepAlive). While true the player is never marked Defeated by the no-buildings rule (UpdateDefeat) or the
    /// no-rebuild rule. Default false. Saved and hashed in bit 1 of the Defeated byte, so a game that never sets it keeps its old bytes.
    /// </summary>
    public readonly bool[] KeepAlive;
    /// <summary>S74 (D-456): the player surrendered (and is Defeated). Bit 4 of the Defeated byte, so a game without a surrender keeps its bytes.</summary>
    public readonly bool[] Surrendered;
    /// <summary>Faction per player (from the setup; constant).</summary>
    public readonly Faction[] Faction;
    /// <summary>Upgrade mask per player: bit i = SimRules.Upgrades[i] researched.</summary>
    public readonly ulong[] Upgrades;
    /// <summary>S19 (M13-15): handicap percent per player (from the setup; constant; 100 = none). Written to the part only when some player has one.</summary>
    public readonly int[] HandicapPercent;

    /// <summary>True if the player has researched upgrade <paramref name="upgradeIndex"/> (false for a bad player or index).</summary>
    public bool HasUpgrade(byte player, int upgradeIndex) =>
        player < Count && upgradeIndex >= 0 && upgradeIndex < RuleCounts.MaxUpgrades && (Upgrades[player] & (1UL << upgradeIndex)) != 0;

    /// <summary>True if the slot is neutral (team <see cref="Teams.Neutral"/>).</summary>
    public bool IsNeutral(byte player) => player < Count && Team[player] == Teams.Neutral;

    public void Write(BinaryWriter w)
    {
        w.Write(Count);
        for (int p = 0; p < Count; p++)
        {
            w.Write(Team[p]); w.Write(Cash[p]); w.Write(Stored[p]);
            w.Write(PowerOut[p]); w.Write(PowerUse[p]); w.Write((byte)((Defeated[p] ? 1 : 0) | (KeepAlive[p] ? 2 : 0) | (SalvageIncome[p] != 0 ? 4 : 0) | (TrackSalvage[p] ? 8 : 0) | (Surrendered[p] ? 16 : 0)));   // S47 C-06: bit 1 = KeepAlive; S49: bit 2 = SalvageIncome follows
            if (SalvageIncome[p] != 0) w.Write(SalvageIncome[p]);
        }
        for (int p = 0; p < Count; p++) { w.Write((byte)Faction[p]); w.Write(Upgrades[p]); }   // M3-01, appended
        if (_hasHandicap) for (int p = 0; p < Count; p++) w.Write(HandicapPercent[p]);   // S19 (M13-15): only when on, so other games keep their bytes
        if (HasMatchRules) { w.Write(_superweaponLimit); w.Write(_revealMap); }   // QOL-07 (D-313): only when set, so other games keep their bytes
    }

    public void Read(BinaryReader r)
    {
        int n = r.ReadInt32();
        if (n != Count) throw new InvalidDataException("players count mismatch.");
        for (int p = 0; p < Count; p++)
        {
            byte team = r.ReadByte();
            if (team != Team[p]) throw new InvalidDataException("players team mismatch.");
            Cash[p] = r.ReadInt32(); Stored[p] = r.ReadInt32();
            PowerOut[p] = r.ReadInt32(); PowerUse[p] = r.ReadInt32();
            byte flags = r.ReadByte();
            if (flags > 31) throw new InvalidDataException("players flags.");
            Defeated[p] = (flags & 1) != 0; KeepAlive[p] = (flags & 2) != 0;
            SalvageIncome[p] = (flags & 4) != 0 ? r.ReadInt32() : 0; TrackSalvage[p] = (flags & 8) != 0; Surrendered[p] = (flags & 16) != 0;
        }
        for (int p = 0; p < Count; p++)
        {
            if ((Faction)r.ReadByte() != Faction[p]) throw new InvalidDataException("players faction mismatch.");
            Upgrades[p] = r.ReadUInt64();
        }
        if (_hasHandicap)
            for (int p = 0; p < Count; p++)
                if (r.ReadInt32() != HandicapPercent[p]) throw new InvalidDataException("players handicap mismatch.");
        if (HasMatchRules && (r.ReadInt32() != _superweaponLimit || r.ReadBoolean() != _revealMap)) throw new InvalidDataException("players match rules mismatch.");
    }
}
