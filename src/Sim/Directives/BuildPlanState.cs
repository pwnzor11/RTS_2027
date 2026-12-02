// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Sim.Core;

namespace Rts.Sim.Directives;

/// <summary>
/// The "build_plan" state part (S56 A-09, design 23): one <see cref="BuildPlan"/> per player slot. Appended last in the part order. Written by
/// <see cref="CommandKind.BuildPlan"/> only; the sim never acts on it, the AI reads it through the player view. Arrays are indexed by player.
/// </summary>
public sealed class BuildPlanState : ISimStatePart
{
    private const byte Version = 1;

    /// <summary>Opener index of each player.</summary>
    public readonly byte[] Opener;
    /// <summary>Tempo of each player (a <see cref="BuildTempo"/> value).</summary>
    public readonly byte[] Tempo;
    /// <summary>Tick the current pick was applied.</summary>
    public readonly int[] IssuedTick;
    /// <summary>Accepted picks of each player (0 = no plan).</summary>
    public readonly byte[] Picks;

    /// <summary>Creates the part with no plan for any player.</summary>
    public BuildPlanState(SimSetup setup)
    {
        ArgumentNullException.ThrowIfNull(setup);
        int n = setup.PlayerCount;
        Opener = new byte[n]; Tempo = new byte[n]; IssuedTick = new int[n]; Picks = new byte[n];
    }

    /// <inheritdoc />
    public string Name => "build_plan";

    /// <summary>The plan of <paramref name="player"/> (<see cref="BuildPlan.None"/> when out of range or unset).</summary>
    public BuildPlan Of(byte player) =>
        player >= Picks.Length ? BuildPlan.None : new BuildPlan(Opener[player], (BuildTempo)Tempo[player], IssuedTick[player], Picks[player]);

    /// <summary>Stores an already validated pick.</summary>
    internal void Store(byte player, in BuildPlan plan)
    {
        Opener[player] = plan.Opener; Tempo[player] = (byte)plan.Tempo; IssuedTick[player] = plan.IssuedTick; Picks[player] = plan.Picks;
    }

    /// <inheritdoc />
    public void Write(BinaryWriter w)
    {
        w.Write(Version);
        w.Write(Picks.Length);
        for (int i = 0; i < Picks.Length; i++)
        {
            w.Write(Opener[i]); w.Write(Tempo[i]); w.Write(IssuedTick[i]); w.Write(Picks[i]);
        }
    }

    /// <inheritdoc />
    public void Read(BinaryReader r)
    {
        if (r.ReadByte() != Version) throw new InvalidDataException("build_plan version mismatch.");
        if (r.ReadInt32() != Picks.Length) throw new InvalidDataException("build_plan player count mismatch.");
        for (int i = 0; i < Picks.Length; i++)
        {
            Opener[i] = r.ReadByte(); Tempo[i] = r.ReadByte(); IssuedTick[i] = r.ReadInt32(); Picks[i] = r.ReadByte();
        }
    }
}
