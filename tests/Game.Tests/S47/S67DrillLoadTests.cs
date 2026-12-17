// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using System.Reflection;
using Rts.Game.Audio;
using Rts.Game.Host;
using Rts.Game.Saves;
using Rts.Game.Screens;
using Rts.Game.Sandbox;
using Rts.Game.Tests.S18;
using Rts.Game.Tests.Saves;

namespace Rts.Game.Tests.S47;

/// <summary>PT-88 (playtest #88): a drill loaded from a save or from Continue keeps its medal end screen, best time and fixed tier 3, and Restart starts it again as a drill.</summary>
public sealed class S67DrillLoadTests
{
    private static GameServices Services(SaveTestSupport t) =>
        new(null!, null!, null!, t.RulesDir, NullAudio.Instance, new Settings(), new ScreenStack(), () => { }) { SaveRoot = Path.Combine(t.Folder, "saves") };

    private static object? Get(object target, string field) =>
        target.GetType().GetField(field, BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(target);

    [Fact]
    public void A_loaded_drill_restarts_as_a_tier_3_drill_and_keeps_its_medal_end_screen()
    {
        using var t = new SaveTestSupport();
        GameServices s = Services(t);
        MissionGame game = MissionGame.Create(t.RulesDir, "drill_raid", 3);
        game.Host.SetDifficulty(3);
        var host = new SimHost(game.Sim);
        host.StepTicks(30);
        string path = GameSaver.Save(t.Catalog, game.SaveTemplate(), host, t.RulesDir, "drill");

        GameScreen loaded = GameScreen.CreateFromSave(s, GameLoader.Load(path, t.RulesDir));

        // Restart starts the same drill again, at its fixed tier 3.
        var restart = (Func<GameScreen>)Get(loaded, "_restart")!;
        var again = (MissionGame)Get(restart(), "_missionGame")!;
        Assert.Equal("drill_raid", again.Def.Id);
        Assert.NotNull(again.Def.Drill);
        Assert.Equal(3, again.Host.DifficultyTier);

        // A win gives the drill end screen (the medal and best time), not the normal game-over menu.
        var gameOver = (Func<IScreen?>)Get(loaded, "_gameOverOverride")!;
        var run = (MissionGame)Get(loaded, "_missionGame")!;
        Assert.Null(gameOver());   // not won yet
        CampaignTestKit.ForceWin(run.Host, run.Sim);
        Assert.IsType<DrillEndScreen>(gameOver());
    }
}
