// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
namespace Rts.Sim.Core;

/// <summary>S56 A-09 (design 23, owner decisions s56): how fast the AI runs its opener.</summary>
public enum BuildTempo : byte
{
    Normal = 0,
    Slow = 1,
    Fast = 2,
}

/// <summary>
/// S56 A-09: a player's LLM build plan: the index of one opener in that player's faction list in data/ai/openers.toml (file order), a tempo,
/// the tick it was applied and how many picks were accepted (1 = first pick, 2 = re-picked). Like <see cref="Directive"/> and
/// <see cref="CommanderOrder"/> it is an AI input only (D-110): the sim stores it and never acts on it. Integer fields only.
/// </summary>
public readonly record struct BuildPlan(byte Opener, BuildTempo Tempo, int IssuedTick, byte Picks)
{
    /// <summary>No plan: the AI plays its plain tier.</summary>
    public static readonly BuildPlan None = new(0, BuildTempo.Normal, 0, 0);

    /// <summary>True when a plan has been accepted.</summary>
    public bool IsSet => Picks > 0;
}

/// <summary>S56 A-09: the packing of a <see cref="BuildPlan"/> pick into a <see cref="Command"/> of kind <see cref="CommandKind.BuildPlan"/>.</summary>
public static class BuildPlanCodec
{
    /// <summary>Picks accepted per player per game: the first pick and one re-pick (owner, s56).</summary>
    public const int MaxPicks = 2;

    /// <summary>Largest opener index that packs (one byte).</summary>
    public const int MaxOpener = 255;

    /// <summary>Packs Arg: bits 0..7 opener index, bits 8..9 tempo.</summary>
    public static int Pack(int opener, BuildTempo tempo) => (opener & 0xFF) | ((byte)tempo & 0x3) << 8;

    /// <summary>Unpacks <see cref="Pack"/> (no range check).</summary>
    public static (int Opener, BuildTempo Tempo) Unpack(int arg) => (arg & 0xFF, (BuildTempo)(arg >> 8 & 0x3));

    /// <summary>Builds the command.</summary>
    public static Command ToCommand(int execTick, byte player, ushort sequence, int opener, BuildTempo tempo) =>
        new(execTick, player, sequence, CommandKind.BuildPlan, default, default, default, Pack(opener, tempo), 0);

    /// <summary>The sim's check on apply (besides the pick count): tempo must be a known value. The opener index is not checked against the
    /// data (the sim does not read openers.toml); the AI ignores an index its faction list does not have.</summary>
    public static bool IsValid(BuildTempo tempo) => tempo <= BuildTempo.Fast;
}
