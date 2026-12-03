// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
namespace Rts.Game.Ui.Alerts;

/// <summary>
/// S58 U-13 (modern): the last few alerts of the match, kept after their on-screen lines have faded, so "what was that?" has an answer. The
/// alert-history key (Alt + A) shows them newest first with the match time. Only alerts the stack counted are kept (muted categories and
/// rate-limited repeats are not). Pure; the time is the sim tick.
/// </summary>
public sealed class AlertHistory
{
    /// <summary>Most alerts remembered.</summary>
    public const int Max = 10;

    private readonly List<(AlertKind Kind, int Tick)> _items = new();

    /// <summary>How many alerts are remembered.</summary>
    public int Count => _items.Count;

    /// <summary>Remembers one alert; the oldest drops out beyond <see cref="Max"/>.</summary>
    public void Add(AlertKind kind, int tick)
    {
        _items.Add((kind, tick));
        if (_items.Count > Max) _items.RemoveAt(0);
    }

    /// <summary>Forgets everything (a new game).</summary>
    public void Clear() => _items.Clear();

    /// <summary>The panel lines, newest first: "14:32  Base under attack". Empty when nothing has happened yet.</summary>
    public IReadOnlyList<string> Lines()
    {
        var lines = new List<string>(_items.Count);
        for (int i = _items.Count - 1; i >= 0; i--) lines.Add(MatchClock.Format(_items[i].Tick) + "  " + AlertInfo.Text(_items[i].Kind));
        return lines;
    }
}
