// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
namespace Rts.Sim.Replay;

/// <summary>
/// The mission a replay was recorded on (format 8, M3-19; tier, choices and start tech since format 17): the mission id (folder name under data/missions) and the hash of its
/// script source. The Sim only stores them; the scripting layer re-creates the mission and checks the hash before playing.
/// </summary>
public sealed record ReplayMission(string Id, ulong ScriptHash, int Tier = ReplayMission.DefaultTier, IReadOnlyList<string>? ChoiceIds = null, IReadOnlyList<string>? StartTech = null)
{
    /// <summary>The tier a mission runs at when nothing sets one (the scripting layer's default).</summary>
    public const int DefaultTier = 3;

    /// <summary>Format 17 (T-14, D-360): the sorted won mission ids of the campaign choices (C-03) the mission was played with.</summary>
    public IReadOnlyList<string> Choices { get; } = ChoiceIds ?? [];

    public bool Equals(ReplayMission? other) =>
        other is not null && Id == other.Id && ScriptHash == other.ScriptHash && Tier == other.Tier && Choices.SequenceEqual(other.Choices)
        && (StartTech is null ? other.StartTech is null : other.StartTech is not null && StartTech.SequenceEqual(other.StartTech));

    public override int GetHashCode() => HashCode.Combine(Id, ScriptHash, Tier, Choices.Count);

    internal static void Write(BinaryWriter w, ReplayMission? mission)
    {
        if (mission is null) { w.Write((byte)0); return; }
        w.Write((byte)1);
        w.Write(mission.Id);
        w.Write(mission.ScriptHash);
        if (mission.Tier is < 1 or > 5) throw new ArgumentException("mission tier must be 1..5");
        w.Write((byte)mission.Tier);
        string[] sorted = mission.Choices.Where(c => !string.IsNullOrEmpty(c)).Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToArray();
        w.Write(sorted.Length);
        foreach (string c in sorted) w.Write(c);
        // T-14: the human's start tech list exactly as the mission started with it (null = none), in its own order.
        if (mission.StartTech is null) w.Write((byte)0);
        else { w.Write((byte)1); w.Write(mission.StartTech.Count); foreach (string t in mission.StartTech) w.Write(t); }
    }

    internal static ReplayMission? Read(BinaryReader r)
    {
        byte flag = r.ReadByte();
        if (flag == 0) return null;
        if (flag != 1) throw new InvalidDataException($"Bad mission flag {flag}.");
        string id = r.ReadString();
        if (id.Length == 0 || id.Length > 256) throw new InvalidDataException("Bad mission id.");
        ulong hash = r.ReadUInt64();
        int tier = r.ReadByte();
        if (tier is < 1 or > 5) throw new InvalidDataException($"Bad mission tier {tier}.");
        int count = r.ReadInt32();
        if (count < 0 || count > 1024) throw new InvalidDataException("Bad mission choice count.");
        var choices = new string[count];
        for (int i = 0; i < count; i++)
        {
            choices[i] = r.ReadString();
            if (choices[i].Length == 0 || choices[i].Length > 256) throw new InvalidDataException("Bad mission choice id.");
        }
        byte techFlag = r.ReadByte();
        string[]? tech = null;
        if (techFlag == 1)
        {
            int n = r.ReadInt32();
            if (n < 0 || n > 4096) throw new InvalidDataException("Bad mission tech count.");
            tech = new string[n];
            for (int i = 0; i < n; i++) tech[i] = r.ReadString();
        }
        else if (techFlag != 0) throw new InvalidDataException($"Bad mission tech flag {techFlag}.");
        return new ReplayMission(id, hash, tier, choices, tech);
    }
}
