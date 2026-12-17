// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using System.IO;
using System.Linq;
using Rts.Game.Screens.Editor;
using Xunit;

namespace Rts.Game.Tests.Editor;

// S67 PT-112: the sandbox test maps are not offered by the editor's Open list.
public sealed class EditorOpenListTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "rts_open_" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(_dir)) Directory.Delete(_dir, recursive: true);
    }

    [Fact]
    public void The_test_fixtures_in_the_data_folder_are_not_listed()
    {
        string user = Path.Combine(_dir, "user"), data = Path.Combine(_dir, "data");
        Directory.CreateDirectory(user); Directory.CreateDirectory(data);
        File.WriteAllText(Path.Combine(data, "test_32.map.toml"), "");
        File.WriteAllText(Path.Combine(data, "test_64.map.toml"), "");
        File.WriteAllText(Path.Combine(data, "rustbelt_m2.map.toml"), "");

        Assert.Equal(new[] { "rustbelt_m2" }, MapFolders.List(user, data).Select(e => e.Name));
    }

    [Fact]
    public void A_user_map_with_a_fixture_name_is_still_listed()
    {
        string user = Path.Combine(_dir, "user"), data = Path.Combine(_dir, "data");
        Directory.CreateDirectory(user); Directory.CreateDirectory(data);
        File.WriteAllText(Path.Combine(user, "test_32.map.toml"), "");

        Assert.Equal(new[] { "test_32" }, MapFolders.List(user, data).Select(e => e.Name));
    }
}
