// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Data;
using Rts.Game.Sandbox;
using Rts.Game.Saves;
using Rts.Game.Screens;

namespace Rts.Game.Tests.Saves;

/// <summary>S67 PT-80: a save of a user map records its path relative to the user maps folder, and still opens.</summary>
public sealed class UserMapSaveNameTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "rts_pt80_" + Guid.NewGuid().ToString("N"));
    private readonly string? _previous = Environment.GetEnvironmentVariable(UserDirs.OverrideVariable);

    public UserMapSaveNameTests()
    {
        Directory.CreateDirectory(Path.Combine(_root, "maps", "sub"));
        Environment.SetEnvironmentVariable(UserDirs.OverrideVariable, _root);
    }

    public void Dispose()
    {
        Environment.SetEnvironmentVariable(UserDirs.OverrideVariable, _previous);
        if (Directory.Exists(_root)) Directory.Delete(_root, recursive: true);
    }

    private static string DataDir => Path.GetFullPath(Path.Combine(RulesLocator.FindRulesDir(AppContext.BaseDirectory)!, ".."));

    [Fact]
    public void A_user_map_is_recorded_relative_to_the_user_maps_folder()
    {
        string full = Path.Combine(_root, "maps", "sub", "mine.map.toml");
        Assert.Equal(Path.Combine("sub", "mine.map.toml"), SkirmishGame.SavedMapName(full, MapPicker.UserMapsDir));
        Assert.Equal("auto.map.toml", SkirmishGame.SavedMapName("auto.map.toml", MapPicker.UserMapsDir));   // a bare name is kept as it is
    }

    [Fact]
    public void A_relative_user_map_id_loads_from_the_user_maps_folder_and_an_old_rooted_one_still_loads()
    {
        string src = Path.Combine(DataDir, "maps", SkirmishSettings.CuratedFile);
        string own = Path.Combine(_root, "maps", "sub", "mine.map.toml");
        File.Copy(src, own);

        Assert.NotNull(GameLoader.ResolveMapWithMeta("user:" + Path.Combine("sub", "mine.map.toml"), DataDir, null).Map);
        Assert.NotNull(GameLoader.ResolveMapWithMeta("user:" + own, DataDir, null).Map);
        Assert.Throws<SaveLoadException>(() => GameLoader.ResolveMapWithMeta("user:../escape.map.toml", DataDir, null));
    }
}
