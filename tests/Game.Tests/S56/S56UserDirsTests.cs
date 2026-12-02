// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
namespace Rts.Game.Tests.S56;

/// <summary>S56 C-04-06 test aid: RTS_2027_USER_DIR moves the user folder; unset keeps %APPDATA%\RTS_2027.</summary>
public class S56UserDirsTests
{
    [Fact]
    public void The_override_moves_the_user_folder_and_blank_keeps_appdata()
    {
        string appdata = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "RTS_2027");
        Assert.Equal(appdata, UserDirs.RootFor(null));
        Assert.Equal(appdata, UserDirs.RootFor("  "));
        string dir = Path.Combine(Path.GetTempPath(), "rts56_userdir");
        Assert.Equal(Path.GetFullPath(dir), UserDirs.RootFor(dir));
    }
}
