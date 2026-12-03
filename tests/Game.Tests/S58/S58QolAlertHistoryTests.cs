// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Microsoft.Xna.Framework.Input;
using Rts.Game.Controls;
using Rts.Game.Ui.Alerts;

namespace Rts.Game.Tests.S58;

/// <summary>S58 U-13: the list of recent alerts (Alt + A).</summary>
public sealed class S58QolAlertHistoryTests
{
    [Fact]
    public void It_lists_the_newest_first_with_the_match_time_and_keeps_ten()
    {
        var h = new AlertHistory();
        Assert.Empty(h.Lines());
        h.Add(AlertKind.BaseUnderAttack, 20 * 65);
        h.Add(AlertKind.LowPower, 20 * 125);
        Assert.Equal(new[] { "02:05  " + AlertInfo.Text(AlertKind.LowPower), "01:05  " + AlertInfo.Text(AlertKind.BaseUnderAttack) }, h.Lines());
        for (int i = 0; i < 20; i++) h.Add(AlertKind.UnitLost, 20 * (200 + i));
        Assert.Equal(AlertHistory.Max, h.Count);
        Assert.Equal(AlertHistory.Max, h.Lines().Count);
        Assert.StartsWith("03:39  ", h.Lines()[0], StringComparison.Ordinal);   // the newest is the 20th
        h.Clear();
        Assert.Empty(h.Lines());
    }

    [Fact]
    public void The_key_is_Alt_A_and_free_and_plain_A_still_arms_attack_move()
    {
        Assert.Equal(new KeyChord(Keys.A, true), KeyBindings.Default.GetChord(GameAction.AlertHistory));
        Assert.Equal(new KeyChord(Keys.A, false), KeyBindings.Default.GetChord(GameAction.AttackMove));
        Assert.Empty(KeyBindings.Default.Conflicts());
        Assert.Empty(KeyBindings.Laptop.Conflicts());
        Assert.Contains(GameKeys.Rows, r => r.Action == GameAction.AlertHistory);
    }
}
