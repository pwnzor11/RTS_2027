// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
namespace Rts.Game;

/// <summary>S56 (C-04-06 test aid): the folder that holds settings.toml, campaign/co-op progress, skirmish.toml, maps and screenshots.
/// Normally %APPDATA%\RTS_2027. The environment variable <see cref="OverrideVariable"/> moves it, so two game windows on one PC can act as
/// two machines (each with its own settings and progress files) in a co-op or LAN test.</summary>
public static class UserDirs
{
    /// <summary>Environment variable that replaces the user folder when set to a non-empty path.</summary>
    public const string OverrideVariable = "RTS_2027_USER_DIR";

    /// <summary>The user folder (not created here).</summary>
    public static string Root => RootFor(Environment.GetEnvironmentVariable(OverrideVariable));

    /// <summary>The user folder for an override value (null or blank = %APPDATA%\RTS_2027).</summary>
    public static string RootFor(string? overrideValue) => string.IsNullOrWhiteSpace(overrideValue)
        ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "RTS_2027")
        : Path.GetFullPath(overrideValue);
}
