// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Llm;
using Rts.Sim.Core;

namespace Llm.Tests.S56;

public class S56PlanParserTests
{
    [Theory]
    [InlineData("slow", BuildTempo.Slow)]
    [InlineData("normal", BuildTempo.Normal)]
    [InlineData("FAST", BuildTempo.Fast)]
    [InlineData(" Fast ", BuildTempo.Fast)]
    public void ReadsOpenerAndTempo(string tempo, BuildTempo expected)
    {
        CommanderReply r = ReplyParser.Parse("{\"plan\":{\"opener\":\"fast_expand\",\"tempo\":\"" + tempo + "\"}}");
        Assert.NotNull(r.Plan);
        Assert.Equal("fast_expand", r.Plan!.Value.OpenerId);
        Assert.Equal(expected, r.Plan.Value.Tempo);
    }

    [Theory]
    [InlineData("{\"say\":\"hi\"}")]
    [InlineData("{\"plan\":null}")]
    [InlineData("{\"plan\":\"fast_expand\"}")]
    [InlineData("{\"plan\":{\"tempo\":\"fast\"}}")]
    [InlineData("{\"plan\":{\"opener\":\"\",\"tempo\":\"fast\"}}")]
    [InlineData("{\"plan\":{\"opener\":7,\"tempo\":\"fast\"}}")]
    [InlineData("{\"plan\":{\"opener\":\"x\"}}")]
    [InlineData("{\"plan\":{\"opener\":\"x\",\"tempo\":\"turbo\"}}")]
    [InlineData("{\"plan\":{\"opener\":\"x\",\"tempo\":3}}")]
    public void InvalidPlanIsNull(string json) => Assert.Null(ReplyParser.Parse(json).Plan);

    [Fact]
    public void InvalidPlanKeepsDirectiveOrdersAndSay()
    {
        CommanderReply r = ReplyParser.Parse(
            "{\"directive\":{\"posture\":\"aggressive\"},\"orders\":[{\"slot\":1,\"kind\":\"reserve\",\"amount\":300}],\"say\":\"Go.\",\"plan\":{\"opener\":\"x\",\"tempo\":\"warp\"}}");
        Assert.Null(r.Plan);
        Assert.Equal(2, r.Directive!.Value.Posture);
        Assert.Single(r.OrderList);
        Assert.Equal("Go.", r.Say);
    }

    [Fact]
    public void PlanAndDirectiveTogether()
    {
        CommanderReply r = ReplyParser.Parse("noise {\"directive\":{\"posture\":\"turtle\"},\"plan\":{\"opener\":\"a\",\"tempo\":\"slow\"}} noise");
        Assert.Equal(new PlanDraft("a", BuildTempo.Slow), r.Plan);
        Assert.Equal(0, r.Directive!.Value.Posture);
    }
}
