// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.AI;
using Rts.Game.Host;
using Rts.Game.Sandbox;
using Rts.Game.Tests.Saves;
using Rts.Scripting;

namespace Rts.Game.Tests.S67;

/// <summary>
/// PT-P4 (D-420): the mission computer player is built by Scripting's <see cref="MissionAi"/> so the campaign walk tests can attach it too.
/// <see cref="MissionGame"/> must start exactly as before the move: the golden hash was taken on the code before the move.
/// </summary>
public sealed class MissionAiMoveTests
{
    private const int Ticks = 1500;

    /// <summary>State hash of auth_02 at tier 3 after 1500 ticks stepped by SimHost with the mission AI, taken before the move; re-pinned after the S67 sim and AI changes merged.</summary>
    private const ulong GoldenAuth02Tier3 = 3384818581356293901UL;   // s71 M22: the eight new type rows shift the indices again (the old data tree gives the s70 hash, 15123556802209975851).   // S70 M21: the four new unit rows shift the type indices (old unit tables give the old hash; was 16814869835683275440); S67 wave 3 (also #39 auth_02 relief rule and the moved starter field): was 0xc7d6e4bf6e6f9cf9 on w3sim alone; auth_02 uses rustbelt_m2: starter ashfall fields (#71), Marksman 12 dmg / ROF 22 (#66), Tow 2400 (#51) -> 2238715882070414050; S67 re-pins: 18396407955165354555 -> 3273592771848514104 (D-419, PT-46) -> 2238715882070414050 (PT-72 radio queue in the saved mission state; PT-121 auth_02 north raids)

    private static ulong RunThroughSimHost(MissionGame game)
    {
        var host = new SimHost(game.Sim) { Ai = game.Ai };
        for (int i = 0; i < Ticks; i++) host.StepOnce();
        return game.Sim.ComputeStateHash();
    }

    [Fact]
    public void MissionGame_starts_the_mission_AI_as_it_did_before_the_move()
    {
        using var t = new SaveTestSupport();
        MissionGame game = MissionGame.CreateStarted(t.RulesDir, "auth_02", 3, Array.Empty<string>(), null);
        Assert.NotNull(game.Ai);
        Assert.Equal(GoldenAuth02Tier3, RunThroughSimHost(game));
    }

    [Fact]
    public void MissionAi_builds_the_same_driver_as_MissionGame()
    {
        using var t = new SaveTestSupport();
        MissionGame game = MissionGame.CreateStarted(t.RulesDir, "auth_02", 3, Array.Empty<string>(), null);
        ulong viaGame = RunThroughSimHost(game);

        string dataDir = Path.GetFullPath(Path.Combine(t.RulesDir, ".."));
        MissionSession session = MissionSession.Create(dataDir, "auth_02");
        session.Host.SetDifficulty(3);
        AiDriver? ai = MissionAi.CreateWithHooks(session, t.RulesDir, 3, SkirmishGame.ChooseAiId());
        Assert.NotNull(ai);
        var host = new SimHost(session.Sim) { Ai = ai };
        for (int i = 0; i < Ticks; i++) host.StepOnce();
        Assert.Equal(viaGame, session.Sim.ComputeStateHash());
    }
}
