// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Scripting.Tests.M8_15;

namespace Rts.Scripting.Tests.S54;

/// <summary>S54 C-03 (D-359): after "The Homeward Half" (exp_11b) exp_12 and exp_04 field fewer Expedition ships, and both are still won by the bot walk.</summary>
public sealed class S54HomewardHalfFleetTests
{
    private static readonly string[] Ships = { "exp_cruiser", "exp_destroyer", "exp_command_ship", "exp_landing_craft" };

    private static MissionSession Start(string id, bool half)
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, id);
        m.Host.SetDifficulty(3);
        if (half) m.Host.SetCampaignChoices(new[] { "exp_11b" });
        return m;
    }

    private static int Fleet(MissionBot bot) => Ships.Sum(bot.Count);

    private static int Shipments(MissionSession m) => m.Host.Messages.Count(x => x.Text.Contains("shipment", StringComparison.OrdinalIgnoreCase));

    [Fact]
    public void Exp12_starts_with_a_destroyer_fewer_and_keeps_both_cruisers()
    {
        MissionSession full = Start("exp_12", false), half = Start("exp_12", true);
        var bf = new MissionBot(full); var bh = new MissionBot(half);
        bf.Idle(5); bh.Idle(5);
        Assert.Equal(5, Fleet(bf));
        Assert.Equal(4, Fleet(bh));
        Assert.Equal(2, bh.Count("exp_cruiser"));   // one cruiser alone is sunk by the cliff guns before it silences them
        Assert.Equal(1, bh.Count("exp_destroyer"));
        Assert.Equal(1, bh.Count("exp_command_ship"));
        Assert.Empty(half.Host.Errors);
        Assert.Empty(half.Def.Locale.Warnings);
        Assert.Contains(half.Host.Messages, x => x.Text.Contains("HALF THE FLEET HAS SAILED FOR HOME"));
        Assert.DoesNotContain(full.Host.Messages, x => x.Text.Contains("HALF THE FLEET"));
    }

    [Fact]
    public void Exp12_second_marine_shipment_does_not_come_after_the_choice()
    {
        MissionSession full = Start("exp_12", false), half = Start("exp_12", true);
        foreach (MissionSession m in new[] { full, half })
        {
            new MissionBot(m).Idle(5);
            Assert.DoesNotContain(m.Host.Timers, t => t.Id == "ship2");
        }
    }

    [Fact]
    public void Exp04_sends_one_final_shipment_instead_of_two_after_the_choice()
    {
        MissionSession full = Start("exp_04", false), half = Start("exp_04", true);
        new MissionBot(full).Idle(9300);
        new MissionBot(half).Idle(9300);
        Assert.Equal(2, Shipments(full));
        Assert.Equal(1, Shipments(half));
        Assert.Empty(half.Host.Errors);
        Assert.Empty(half.Def.Locale.Warnings);
        Assert.Contains(half.Host.Messages, x => x.Text.Contains("HALF THE FLEET HAS SAILED FOR HOME"));
    }

    [Theory]
    [InlineData("exp_12")]
    [InlineData("exp_04")]
    public void The_bot_walk_wins_at_tier_3_with_and_without_the_choice(string id)
    {
        foreach (bool half in new[] { false, true })
        {
            MissionSession m = MissionSession.Create(TestData.DataDir, id);
            if (half) m.Host.SetCampaignChoices(new[] { "exp_11b" });
            WalkResult r = CampaignWalks.Play(id, 3, m);
            Assert.True(r.Won, $"{id} half={half}: {r.Failure} {r.Diagnostics}");
            Assert.Empty(r.Errors);
            Assert.Equal(0, r.LocaleWarnings);
            Assert.True(r.Tick < CampaignWalks.TickLimit(id));
        }
    }
}
