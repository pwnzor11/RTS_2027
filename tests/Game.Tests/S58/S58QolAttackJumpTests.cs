// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Microsoft.Xna.Framework;
using Rts.Game.Ui.Alerts;
using Rts.Sim.Core;

namespace Rts.Game.Tests.S58;

/// <summary>S58 U-13: the setting "Jump to attacks".</summary>
public sealed class S58QolAttackJumpTests
{
    private static GameAlert Attack(int tick, int x = 5000) => new(AlertKind.BaseUnderAttack, tick, new LeptonCoord(x, 3000));

    [Fact]
    public void A_base_attack_gives_one_jump_and_other_alerts_give_none()
    {
        var j = new AttackJump();
        j.Offer(new GameAlert(AlertKind.UnitUnderAttack, 10, new LeptonCoord(1, 1)));
        j.Offer(new GameAlert(AlertKind.BaseUnderAttack, 10));   // no place
        Assert.Null(j.Take(true, 10));
        j.Offer(Attack(20));
        Assert.Equal(new LeptonCoord(5000, 3000), j.Take(true, 20));
        Assert.Null(j.Take(true, 21));   // handed out once
    }

    [Fact]
    public void A_cooldown_spaces_the_jumps_and_the_setting_off_never_jumps_nor_saves_one_up()
    {
        var j = new AttackJump();
        j.Offer(Attack(100));
        Assert.NotNull(j.Take(true, 100));
        j.Offer(Attack(150, 7000));
        Assert.Null(j.Take(true, 150));   // inside the cooldown
        j.Offer(Attack(100 + AttackJump.CooldownTicks, 7000));
        Assert.Equal(new LeptonCoord(7000, 3000), j.Take(true, 100 + AttackJump.CooldownTicks));
        j.Offer(Attack(2000));
        Assert.Null(j.Take(false, 2000));   // switched off: the alert is dropped, not kept for later
        Assert.Null(j.Take(true, 2100));
    }

    [Fact]
    public void A_restart_resets_the_cooldown_and_the_view_check_is_inclusive()
    {
        var j = new AttackJump();
        j.Offer(Attack(5000));
        Assert.NotNull(j.Take(true, 5000));
        j.Offer(Attack(10));
        Assert.NotNull(j.Take(true, 10));   // the tick went back: a restart or a load
        Assert.True(AttackJump.InView(new Vector2(10, 10), new Vector2(0, 0), new Vector2(10, 10)));
        Assert.False(AttackJump.InView(new Vector2(11, 5), new Vector2(0, 0), new Vector2(10, 10)));
    }

    [Fact]
    public void The_setting_defaults_off_and_round_trips()
    {
        Assert.False(Settings.Default.JumpToAttack);
        Assert.True(Settings.Parse((Settings.Default with { JumpToAttack = true }).ToToml()).JumpToAttack);
        Assert.False(Settings.Parse("version = 2\n").JumpToAttack);
    }
}
