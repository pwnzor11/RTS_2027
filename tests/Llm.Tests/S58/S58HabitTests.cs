// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Llm;
using Rts.Sim.Core;

namespace Llm.Tests.S58;

/// <summary>S58: Sonnet's habits as a seeded control (`ai commander --habits`).</summary>
public class S58HabitTests
{
    private static readonly CellCoord Home = new(6, 7);

    private static CommanderReply Neutral(params OrderDraft[] orders) => new(
        new DirectiveDraft(DirectiveCodec.PostureBalanced, DirectiveCodec.FocusArmy, DirectiveCodec.AnyTarget, DirectiveCodec.MixAuto, false, -1, -1, false),
        null, orders);

    [Fact]
    public void Every_habit_at_1000_sets_its_field_each_decision()
    {
        var src = new RandomCommanderSource(3, 64) { Habits = Habits.All };
        for (int i = 0; i < 20; i++)
        {
            CommanderReply r = src.ApplyHabits(Neutral(new OrderDraft(1, CommanderOrderKind.AttackAt, 40, 40, 500, 2)), Home);
            DirectiveDraft d = r.Directive!.Value;
            Assert.Equal((6, 7), ((int)d.FocusX, (int)d.FocusY));
            Assert.Equal(DirectiveCodec.MixAntiInfantry, d.Mix);
            Assert.True(d.StrongMix);
            Assert.Equal(DirectiveCodec.FocusEconomy, d.Focus);
            OrderDraft hold = Assert.Single(r.OrderList);   // the attack in slot 1 is replaced
            Assert.Equal(new OrderDraft(1, CommanderOrderKind.HoldCell, 6, 7, 0, 0), hold);
        }
    }

    [Fact]
    public void Only_the_listed_habits_apply()
    {
        var src = new RandomCommanderSource(3, 64) { Habits = Habits.HoldHome };
        CommanderReply r = src.ApplyHabits(Neutral(new OrderDraft(0, CommanderOrderKind.TechTo, -1, -1, 3, 0)), Home);
        DirectiveDraft d = r.Directive!.Value;
        Assert.Equal(-1, d.FocusX);
        Assert.Equal(DirectiveCodec.MixAuto, d.Mix);
        Assert.Equal(DirectiveCodec.FocusArmy, d.Focus);
        Assert.Equal(2, r.OrderList.Count);
    }

    [Fact]
    public void Rates_follow_the_permille_and_the_stream_does_not_depend_on_the_habits()
    {
        var a = new RandomCommanderSource(9, 64) { Habits = Habits.HomeCell, HabitPermille = 500 };
        var b = new RandomCommanderSource(9, 64) { Habits = Habits.All, HabitPermille = 500 };
        int applied = 0;
        for (int i = 0; i < 400; i++)
        {
            DirectiveDraft da = a.ApplyHabits(Neutral(), Home).Directive!.Value;
            DirectiveDraft db = b.ApplyHabits(Neutral(), Home).Directive!.Value;
            Assert.Equal(da.FocusX, db.FocusX);   // same cell roll with more habits on
            if (da.FocusX == 6) applied++;
        }
        Assert.InRange(applied, 160, 240);
    }

    [Fact]
    public void Sonnet_rates_apply_hold_less_often_than_the_home_cell()
    {
        var src = new RandomCommanderSource(5, 64) { Habits = Habits.All, SonnetRates = true };
        int cell = 0, hold = 0;
        for (int i = 0; i < 1000; i++)
        {
            CommanderReply r = src.ApplyHabits(Neutral(), Home);
            if (r.Directive!.Value.FocusX == 6) cell++;
            if (r.OrderList.Count == 1) hold++;
        }
        Assert.InRange(cell, 670, 770);
        Assert.InRange(hold, 370, 470);
    }

    [Fact]
    public void Names_parse()
    {
        Assert.True(HabitsOf.TryParse("homecell, hold,aistrong,economy", out Habits h));
        Assert.Equal(Habits.All, h);
        Assert.False(HabitsOf.TryParse("hold,bogus", out _));
    }
}
