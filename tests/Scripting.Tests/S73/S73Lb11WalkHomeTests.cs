// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Sim;
using Rts.Sim.Core;
using Rts.Sim.Rules;

namespace Rts.Scripting.Tests.S73;

/// <summary>S73 [M23-05]: lb_11, the walk home: the freed gather outside the pen, the marker follows them, arrivals and losses are
/// said, and whoever has reached the camp stays home.</summary>
public sealed class S73Lb11WalkHomeTests
{
    private static readonly CellCoord Camp = new(29, 18), Out = new(44, 14);

    [Fact]
    public void The_six_gather_west_of_the_pen_with_the_camera_and_the_marker_on_them()
    {
        var (m, bot, six) = Freed();
        Assert.All(six, id => Assert.True(Near(Cell(m.Sim, id), new CellCoord(45, 14), 2), "not in the group"));
        Assert.Equal("gather", m.Host.CameraHint!.Target);
        Assert.Contains(Marker(m), six.Select(id => Cell(m.Sim, id)));
        Assert.Contains(m.Host.Messages, x => x.Text.Contains("gathered outside", StringComparison.Ordinal));
    }

    [Fact]
    public void The_marker_moves_off_a_dead_person_and_goes_to_the_camp_once_they_set_off()
    {
        var (m, bot, six) = Freed();
        CellCoord first = Marker(m);
        EntityId marked = six.Single(id => Cell(m.Sim, id).Equals(first));
        m.Sim.Infantry.Health[marked.Index] = 0;   // test-only direct kill
        bot.Idle(40);
        Assert.Contains(Marker(m), six.Where(id => id != marked).Select(id => Cell(m.Sim, id)));
        Assert.Single(m.Host.Dialogue, d => d.Key == "l11.radio.down5");

        Send(bot, six.Where(id => id != marked), Camp);
        bot.Idle(80);
        MissionZone home = m.Def.ZoneNamed("home")!.Value;
        Assert.Equal(new CellCoord((home.X0 + home.X1) / 2, (home.Y0 + home.Y1) / 2), Marker(m));
    }

    [Fact]
    public void Home_is_kept_per_person_and_they_walk_on_to_the_Mother_Rig()
    {
        var (m, bot, six) = Freed();
        Send(bot, six.Take(2), Camp);
        Assert.True(bot.RunUntil(() => Said(m, "Two of six home.") || Said(m, "One of six home."), m.Sim.Tick + 2000, every: 10), bot.Diagnostics());
        Assert.True(bot.RunUntil(() => Said(m, "Two of six home."), m.Sim.Tick + 2000, every: 10), bot.Diagnostics());
        Assert.True(bot.RunUntil(() => six.Take(2).All(id => Near(Cell(m.Sim, id), new CellCoord(27, 20), 3)), m.Sim.Tick + 2000, every: 10), bot.Diagnostics());

        Send(bot, six.Take(2), Out);   // back out of the camp: still home
        bot.Idle(600);
        Send(bot, six.Skip(2).Take(2), Camp);
        Assert.True(bot.RunUntil(() => Status(m, "home") == ObjectiveStatus.Completed, m.Sim.Tick + 3000, every: 10), bot.Diagnostics());
        Assert.True(bot.RunUntil(() => Said(m, "Four of six home."), m.Sim.Tick + 400, every: 10), bot.Diagnostics());
        foreach (EntityId id in six.Take(2)) m.Sim.Infantry.Health[id.Index] = 0;   // test-only: a safe person is not reported lost
        bot.Idle(60);
        Assert.DoesNotContain(m.Host.Dialogue, d => d.Key.StartsWith("l11.radio.down", StringComparison.Ordinal));
        var reports = m.Host.Messages.Where(x => x.Text.EndsWith("of six home.", StringComparison.Ordinal)).Select(x => x.Tick).ToList();
        Assert.All(reports.Zip(reports.Skip(1)), p => Assert.True(p.Second - p.First >= 100, "reports too close"));
        Assert.Empty(m.Host.Errors);
    }

    [Fact]
    public void Each_loss_is_said_once_and_four_left_alive_is_still_the_rule()
    {
        var (m, bot, six) = Freed();
        var down = new List<string>();
        for (int i = 0; i < 2; i++)
        {
            m.Sim.Infantry.Health[six[i].Index] = 0;
            bot.Idle(100);
        }

        down.AddRange(m.Host.Dialogue.Select(d => d.Key).Where(k => k.StartsWith("l11.radio.down", StringComparison.Ordinal)));
        Assert.Equal(new[] { "l11.radio.down5", "l11.radio.down4" }, down);
        Assert.Equal(MissionOutcome.None, m.Host.Outcome);
        m.Sim.Infantry.Health[six[2].Index] = 0;
        bot.Idle(60);
        Assert.Equal(MissionOutcome.Lost, m.Host.Outcome);
        Assert.Empty(m.Host.Errors);
    }

    [Fact]
    public void One_reminder_after_a_minute_if_nobody_has_moved_and_none_if_they_have()
    {
        var (m, bot, _) = Freed();
        bot.Idle(1100);
        Assert.False(Said(m, "still waiting"));
        bot.Idle(200);
        Assert.Single(m.Host.Messages, x => x.Text.Contains("still waiting", StringComparison.Ordinal));
        bot.Idle(1300);
        Assert.True(m.Host.Messages.Count(x => x.Text.Contains("still waiting", StringComparison.Ordinal)) <= 1);

        var (m2, bot2, six) = Freed();
        Send(bot2, six.Take(1), Camp);
        bot2.Idle(1300);
        Assert.False(Said(m2, "still waiting"));
    }

    private static (MissionSession, MissionBot, List<EntityId>) Freed()
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, "lb_11");
        var bot = new MissionBot(m);
        bot.Idle(5);
        Simulation s = m.Sim;
        int b = SimRules.IndexOf(s.Setup.Rules.Buildings, "exp_pillbox", x => x.Id);
        for (int i = 1; i < s.Buildings.Capacity; i++)
            if (s.Buildings.Slots.IsIndexAlive(i) && s.Buildings.Player[i] == 1 && s.Buildings.TypeIndex[i] == b) s.Buildings.Health[i] = 0;   // test-only direct kill
        bot.OrderAll(CommandKind.Move, new CellCoord(52, 13));
        var before = new HashSet<EntityId>();
        Assert.True(bot.RunUntil(() =>
        {
            if (Status(m, "pen") == ObjectiveStatus.Completed) return true;
            before = Soldiers(s).ToHashSet();
            return false;
        }, 3000, every: 1), bot.Diagnostics());
        var six = Soldiers(s).Where(id => !before.Contains(id)).ToList();
        Assert.Equal(6, six.Count);
        bot.OrderAll(CommandKind.Stop, new CellCoord(52, 13));
        return (m, bot, six);
    }

    private static IEnumerable<EntityId> Soldiers(Simulation s)
    {
        for (int i = 1; i < s.Infantry.Capacity; i++)
            if (s.Infantry.Slots.IsIndexAlive(i) && s.Infantry.Player[i] == 0) yield return s.Infantry.Slots.IdOf(i);
    }

    private static void Send(MissionBot bot, IEnumerable<EntityId> who, CellCoord to)
    {
        foreach (EntityId id in who.ToList()) bot.Send(CommandKind.Move, id, to, (int)ActorKind.Infantry);
    }

    private static CellCoord Cell(Simulation s, EntityId id) => s.Infantry.Position[id.Index].ToCell();
    private static bool Near(CellCoord a, CellCoord b, int r) => Math.Max(Math.Abs(a.X - b.X), Math.Abs(a.Y - b.Y)) <= r;
    private static ObjectiveStatus Status(MissionSession m, string id) => m.Host.Objectives.Single(o => o.Id == id).Status;
    private static bool Said(MissionSession m, string part) => m.Host.Messages.Any(x => x.Text.Contains(part, StringComparison.Ordinal));

    private static CellCoord Marker(MissionSession m)
    {
        Assert.True(m.Host.TryObjectiveCell(m.Host.Objectives.Single(o => o.Id == "home"), out CellCoord c));
        return c;
    }
}
