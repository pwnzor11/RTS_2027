// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.AI;
using Rts.Scripting.Tests.M8_15;

namespace Rts.Scripting.Tests.S67;

/// <summary>PT-P4 (D-420): a <see cref="MissionBot"/> with the computer player attached steps a mission exactly as the game's SimHost does.</summary>
public sealed class MissionBotAiTests
{
    /// <summary>The state hash of auth_02 at tier 3 after 1500 ticks of SimHost with no human command; the same number is the golden in
    /// Game.Tests S67 MissionAiMoveTests, taken on the game code before the AI build moved to Scripting.</summary>
    private const ulong GoldenAuth02Tier3After1500 = 3384818581356293901UL;   // s71 M22: the eight new type rows shift the indices again (the old data tree gives the s70 hash, 15123556802209975851).   // S70 M21: four new unit rows shift the type indices (old unit tables give the old hash, was 16814869835683275440); S67 re-pins (D-419, PT-46, PT-72, PT-121; wave 3: rustbelt_m2 starter ore, Marksman, auth_02 relief rule #39); must equal Game.Tests MissionAiMoveTests; must equal Game.Tests MissionAiMoveTests

    [Fact]
    public void An_idle_bot_with_the_AI_attached_reaches_the_same_hash_as_the_game_host()
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, "auth_02");
        m.Host.SetDifficulty(3);
        AiDriver? ai = CampaignWalks.NewAi(m, 3);
        Assert.NotNull(ai);
        var bot = new MissionBot(m) { Ai = ai };
        bot.Idle(1500);
        Assert.Equal(GoldenAuth02Tier3After1500, m.Sim.ComputeStateHash());
    }

    [Fact]
    public void The_AI_changes_the_mission_and_its_commands_wait_for_their_tick()
    {
        MissionSession plain = MissionSession.Create(TestData.DataDir, "auth_02");
        plain.Host.SetDifficulty(3);
        new MissionBot(plain).Idle(1500);

        MissionSession withAi = MissionSession.Create(TestData.DataDir, "auth_02");
        withAi.Host.SetDifficulty(3);
        new MissionBot(withAi) { Ai = CampaignWalks.NewAi(withAi, 3) }.Idle(1500);

        Assert.NotEqual(plain.Sim.ComputeStateHash(), withAi.Sim.ComputeStateHash());
        Assert.Equal(0, withAi.Sim.LateCommandCount);   // no AI command reached Step after its tick
    }
}
