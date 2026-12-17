// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
#if !DEBUG
namespace Rts.Game.Tests.DevNotes;

/// <summary>S66-DEVCHAT: the shipped-build guard. CI builds and tests with -c Release; the developer-note window must not be in that assembly.</summary>
public sealed class DevNoteShippedGuardTests
{
    [Fact]
    public void DevNote_code_is_not_compiled_into_a_non_debug_build()
    {
        var assembly = typeof(Rts.Game.RtsGame).Assembly;
        string[] leaked = assembly.GetTypes().Where(t => (t.Namespace ?? "").StartsWith("Rts.Game.DevNotes", StringComparison.Ordinal)).Select(t => t.FullName!).ToArray();
        Assert.Empty(leaked);
    }

    [Fact]
    public void DevNote_hooks_are_not_compiled_into_a_non_debug_build()
    {
        var game = typeof(Rts.Game.Screens.GameScreen);
        Assert.Null(game.GetMethod("DescribeForDevNote"));
        Assert.Null(game.GetProperty("IsLanMatch"));
        var window = typeof(Rts.Game.RtsGame).GetFields(System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public);
        Assert.DoesNotContain(window, f => f.Name.Contains("devNotes", StringComparison.OrdinalIgnoreCase));
    }
}
#endif
