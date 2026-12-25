// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Sim.Core;

namespace Rts.Sim;

// S74 (D-456): CommandKind.Surrender. The issuing player gives up: it is Defeated at once and everything it owns is destroyed with it, so nothing of a side
// that left the game goes on shooting in a match of three or four. Skirmish and LAN only (SimSetup.NoRebuildDefeat marks those games); missions ignore it.
public sealed partial class Simulation
{
    /// <summary>S74: true when <paramref name="player"/> left the game by surrendering (it is Defeated too).</summary>
    public bool HasSurrendered(byte player) => player < _players.Count && _players.Surrendered[player];

    private void ApplySurrender(Command c)
    {
        byte p = c.Player;
        if (!Setup.NoRebuildDefeat || _players.IsNeutral(p) || _players.KeepAlive[p] || !_production.EverHadBase[p]) return;
        _players.Surrendered[p] = true;
        _players.Defeated[p] = true;
        // health 0: the cleanup of this tick removes them as any other loss (nobody gets the kill)
        for (int i = _units.Slots.NextAlive(1); i < _units.Capacity; i = _units.Slots.NextAlive(i + 1))
            if (_units.Player[i] == p) _units.Health[i] = 0;
        for (int i = _infantry.Slots.NextAlive(1); i < _infantry.Capacity; i = _infantry.Slots.NextAlive(i + 1))
            if (_infantry.Player[i] == p) _infantry.Health[i] = 0;
        for (int i = _buildings.Slots.NextAlive(1); i < _buildings.Capacity; i = _buildings.Slots.NextAlive(i + 1))
            if (_buildings.Player[i] == p) _buildings.Health[i] = 0;
    }
}
