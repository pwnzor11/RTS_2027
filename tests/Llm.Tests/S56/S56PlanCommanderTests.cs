// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Data;
using Rts.Llm;
using Rts.Sim;
using Rts.Sim.Core;
using Rts.Sim.Rules;

namespace Llm.Tests.S56;

public class S56PlanCommanderTests
{
    private static OpenerDef Opener(string id, Faction f, string title, string summary) =>
        new(id, f, title, summary, new[] { "auth_conyard" }, 1000, 400, 400, 200);

    private static readonly OpenerCatalog Catalog = new(new[]
    {
        Opener("fast_expand", Faction.Authority, "a fast expansion", "Grab a second base early."),
        Opener("tank_rush", Faction.Authority, "a tank rush", "Two factories, early tanks."),
        Opener("dir_turtle", Faction.Directorate, "a turtle", "Defend and tech."),
    });

    private static readonly CommanderPersona Persona = new("t", "Authority", "Brig. Test", "You are gruff.");

    private static string PlanReply(string id, string tempo) =>
        "{\"directive\":{\"posture\":\"balanced\"},\"plan\":{\"opener\":\"" + id + "\",\"tempo\":\"" + tempo + "\"}}";

    private sealed class Game
    {
        public readonly Simulation Sim = SummaryRig.Sim();
        public readonly CommanderChatLog Chat = new();
        public readonly List<Command> Plans = new();
        public readonly List<int> PlanTicks = new();
        public ushort Seq = 100;
        public EntityId Victim;

        public Game()
        {
            Sim.PlaceBuilding(0, SummaryRig.Building("auth_conyard"), new CellCoord(5, 5));
            Sim.SpawnInfantry(1, SummaryRig.Infantry("dir_conscript"), new CellCoord(50, 50));
            Victim = SummaryRig.LateInfantry(Sim, 0, SummaryRig.Infantry("auth_rifleman"), new CellCoord(8, 8));
        }

        public Commander Make(IChatProvider? p, OpenerCatalog? catalog, bool chatOn = true) =>
            new(0, p, Persona, "Authority", 0, chatOn, Chat, 0, catalog);

        public async Task RunTo(Commander c, int tick, int killAt = -1)
        {
            while (Sim.Tick < tick)
            {
                SummaryRig.Run(Sim, 1);
                if (Sim.Tick == killAt) SummaryRig.Kill(Sim, 0, Victim, ActorKind.Infantry);
                c.Poll(Sim.ViewFor(0), out _, out _);
                int before = Plans.Count;
                c.TakePlanCommand(Sim.Tick + 2, 0, ref Seq, Plans);
                if (Plans.Count > before) PlanTicks.Add(Sim.Tick);
                if (c.LastCall is { } t) await t.WaitAsync(TimeSpan.FromSeconds(10));
            }
        }

        public List<CommanderLine> Lines()
        {
            var l = new List<CommanderLine>();
            Chat.CopyTo(l);
            return l;
        }
    }

    private static FakeChatProvider Fake(int count, Func<int, string> reply)
    {
        var f = new FakeChatProvider();
        for (int i = 0; i < count; i++) f.EnqueueText(reply(i));
        return f;
    }

    [Fact]
    public void PromptListsOpenersOnlyWhenAPickIsOpen()
    {
        IReadOnlyList<OpenerDef> list = Catalog.For(Faction.Authority);
        string none = CommanderPrompt.System(Persona, "Authority");
        string noOffer = CommanderPrompt.System(Persona, "Authority", list, PlanOffer.None);
        string first = CommanderPrompt.System(Persona, "Authority", list, PlanOffer.First);
        string empty = CommanderPrompt.System(Persona, "Authority", Array.Empty<OpenerDef>(), PlanOffer.First);
        Assert.Equal(none, noOffer);
        Assert.Equal(none, empty);
        Assert.DoesNotContain("fast_expand", none);
        Assert.DoesNotContain("\"plan\"", none);
        Assert.Contains("- fast_expand: Grab a second base early.", first);
        Assert.Contains("- tank_rush: Two factories, early tanks.", first);
        Assert.DoesNotContain("dir_turtle", first);   // the other faction's opener
        Assert.Contains("\"plan\":{\"opener\"", first);
        Assert.DoesNotContain("Directorate", first);  // fog honesty: the enemy faction is never named
        string repick = CommanderPrompt.System(Persona, "Authority", list, PlanOffer.Repick, "fast_expand", "fast");
        Assert.Contains("re-pick", repick);
        Assert.Contains("Current opener: fast_expand, tempo fast", repick);
    }

    [Fact]
    public async Task FirstRequestAtTickZeroAsksForThePlanAndSendsOneCommand()
    {
        var g = new Game();
        FakeChatProvider fake = Fake(30, _ => PlanReply("tank_rush", "fast"));
        using Commander c = g.Make(fake, Catalog);
        await g.RunTo(c, 700);
        Assert.Equal(2, fake.Requests.Count);   // tick 1 and tick 601
        Assert.Contains("tank_rush", fake.Requests[0].System);
        Assert.DoesNotContain("tank_rush", fake.Requests[1].System);   // the pick is spent
        Assert.Single(g.Plans);
        Assert.Equal(CommandKind.BuildPlan, g.Plans[0].Kind);
        Assert.Equal((1, BuildTempo.Fast), BuildPlanCodec.Unpack(g.Plans[0].Arg));
        Assert.True(g.PlanTicks[0] <= 5);
    }

    [Fact]
    public async Task RepickAtMinuteSixThenNoMorePlans()
    {
        var g = new Game();
        FakeChatProvider fake = Fake(30, i => PlanReply(i == 0 ? "fast_expand" : "tank_rush", i == 0 ? "slow" : "normal"));
        using Commander c = g.Make(fake, Catalog);
        await g.RunTo(c, 8500);
        Assert.Equal(2, g.Plans.Count);
        Assert.Equal((0, BuildTempo.Slow), BuildPlanCodec.Unpack(g.Plans[0].Arg));
        Assert.Equal((1, BuildTempo.Normal), BuildPlanCodec.Unpack(g.Plans[1].Arg));
        Assert.InRange(g.PlanTicks[1], Commander.CadenceTicks * 12, Commander.CadenceTicks * 12 + 5);   // tick 7200 (first poll at or after)
        Assert.Equal(1, fake.Requests.Count(r => r.System.Contains("re-pick")));
    }

    [Fact]
    public async Task RepickAtTheFirstLostFightBeforeMinuteSix()
    {
        var g = new Game();
        FakeChatProvider fake = Fake(30, i => PlanReply(i == 0 ? "fast_expand" : "tank_rush", "normal"));
        using Commander c = g.Make(fake, Catalog);
        await g.RunTo(c, 2500, killAt: 700);
        Assert.Equal(2, g.Plans.Count);
        Assert.InRange(g.PlanTicks[1], 1201, 1210);   // the call after the loss
        await g.RunTo(c, 9000);
        Assert.Equal(2, g.Plans.Count);   // never a third
    }

    [Fact]
    public async Task RepeatingTheSamePlanOnRepickSendsNothing()
    {
        var g = new Game();
        FakeChatProvider fake = Fake(30, _ => PlanReply("fast_expand", "normal"));
        using Commander c = g.Make(fake, Catalog);
        await g.RunTo(c, 8000);
        Assert.Single(g.Plans);
    }

    [Fact]
    public async Task UnknownOpenerOrOtherFactionsOpenerSendsNoCommand()
    {
        var g = new Game();
        FakeChatProvider fake = Fake(30, i => PlanReply(i == 0 ? "nope" : "dir_turtle", "fast"));
        using Commander c = g.Make(fake, Catalog);
        await g.RunTo(c, 2500);
        Assert.Empty(g.Plans);
        Assert.DoesNotContain(g.Lines(), l => l.Text.Contains("opens with"));
    }

    [Fact]
    public async Task NoCatalogMeansNoPlanAskAndTheOldFirstCallAtTick600()
    {
        var g = new Game();
        FakeChatProvider fake = Fake(5, _ => PlanReply("fast_expand", "fast"));
        using Commander c = g.Make(fake, null);
        await g.RunTo(c, 650);
        Assert.Single(fake.Requests);
        Assert.DoesNotContain("fast_expand", fake.Requests[0].System);
        Assert.Empty(g.Plans);
    }

    [Fact]
    public async Task ChatLinesNameTheCommanderAndTheOpenerTitle()
    {
        var g = new Game();
        FakeChatProvider fake = Fake(30, i => PlanReply(i == 0 ? "fast_expand" : "tank_rush", "normal"));
        using Commander c = g.Make(fake, Catalog);
        await g.RunTo(c, 8000);
        List<string> texts = g.Lines().Select(l => l.Text).ToList();
        Assert.Contains("Brig. Test opens with a fast expansion.", texts);
        Assert.Contains("Brig. Test switches to a tank rush.", texts);
        Assert.Equal("Brig. Test opens with a fast expansion.", PlanText.Opens("Brig. Test", "a fast expansion"));
        Assert.Equal("Brig. Test switches to a tank rush.", PlanText.Switches("Brig. Test", "a tank rush"));
    }

    [Fact]
    public async Task ChatOffMeansNoFlavourLineButTheCommandStillGoes()
    {
        var g = new Game();
        FakeChatProvider fake = Fake(5, _ => PlanReply("fast_expand", "normal"));
        using Commander c = g.Make(fake, Catalog, chatOn: false);
        await g.RunTo(c, 100);
        Assert.Single(g.Plans);
        Assert.DoesNotContain(g.Lines(), l => l.Text.Contains("opens with"));
    }

    [Fact]
    public void AddPlanCommandUsesTheFileOrderIndexAndIgnoresCase()
    {
        var list = new List<Command>();
        ushort seq = 7;
        var reply = new CommanderReply(null, null, null, new PlanDraft("TANK_RUSH", BuildTempo.Slow));
        Assert.True(reply.AddPlanCommand(Catalog, Faction.Authority, list, 50, 3, ref seq));
        Assert.Equal(8, seq);
        Assert.Equal(3, list[0].Player);
        Assert.Equal(50, list[0].ExecTick);
        Assert.Equal((1, BuildTempo.Slow), BuildPlanCodec.Unpack(list[0].Arg));
        Assert.False(new CommanderReply(null, null, null, new PlanDraft("dir_turtle", BuildTempo.Fast)).AddPlanCommand(Catalog, Faction.Authority, list, 50, 3, ref seq));
        Assert.False(new CommanderReply(null, null).AddPlanCommand(Catalog, Faction.Authority, list, 50, 3, ref seq));
        Assert.False(reply.AddPlanCommand(OpenerCatalog.Empty, Faction.Authority, list, 50, 3, ref seq));
        Assert.Single(list);
    }
}
