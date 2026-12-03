// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Game.Sandbox;

namespace Rts.Game.Controls;

/// <summary>
/// S58 U-13 (classic Red Alert "next unit" key): steps the selection through all your units one at a time, in the order they were built
/// (entity index). With exactly one unit selected it goes to the next one after it (or the one before, backwards, wrapping round); with
/// no unit or several selected it starts at the first (backwards: the last). Units inside a transport are left out. Pure.
/// </summary>
public static class UnitStepper
{
    /// <summary>The unit to select next, or null when <paramref name="player"/> has no unit on the map.</summary>
    /// <param name="units">Every unit of the snapshot.</param>
    /// <param name="player">The local player.</param>
    /// <param name="selected">The current selection.</param>
    /// <param name="backwards">True to step the other way.</param>
    public static UnitKey? Step(IReadOnlyList<RenderUnit> units, byte player, IReadOnlyList<UnitKey> selected, bool backwards)
    {
        var own = new List<UnitKey>();
        foreach (RenderUnit u in units)
            if (u.View.Player == player && !u.View.Carried) own.Add(UnitKey.Of(u.View));
        if (own.Count == 0) return null;
        own.Sort((a, b) => a.Id.Index != b.Id.Index ? a.Id.Index.CompareTo(b.Id.Index) : a.Id.Generation.CompareTo(b.Id.Generation));
        int at = selected.Count == 1 ? own.IndexOf(selected[0]) : -1;
        if (at < 0) return backwards ? own[^1] : own[0];
        int n = own.Count;
        return own[((at + (backwards ? -1 : 1)) % n + n) % n];
    }
}
