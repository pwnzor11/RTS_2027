// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Sim;
using Rts.Sim.Core;

namespace Rts.Game.Ui.Alerts;

/// <summary>S74 (D-456): one alert line when an enemy surrenders. In a game of three or four the match goes on, so the player has to be told; against a single
/// enemy the game-over table says it too. A game loaded after a surrender stays quiet about it.</summary>
public sealed class SurrenderWatch
{
    private ulong _known;
    private bool _started;

    /// <summary>Looks for new surrenders and adds a line to <paramref name="log"/> for each enemy of <paramref name="me"/>.</summary>
    public void Observe(Simulation sim, byte me, int tick, AlertLog log)
    {
        ulong now = 0;
        for (int p = 0; p < sim.Players.Count && p < 64; p++)
        {
            if (!sim.HasSurrendered((byte)p)) continue;
            now |= 1UL << p;
            if (_started && (_known & (1UL << p)) == 0 && p != me && sim.Players.Team[p] != sim.Players.Team[me]) log.Add(new GameAlert(AlertKind.EnemySurrendered, tick));
        }
        _known = now;
        _started = true;
    }
}
