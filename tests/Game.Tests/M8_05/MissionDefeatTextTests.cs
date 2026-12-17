// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using System.Linq;
using Rts.Game.Screens;
using Rts.Scripting;
using Xunit;

namespace Rts.Game.Tests.M8_05;

// S67 PT-104: a lost mission's end screen says why it was lost.
public sealed class MissionDefeatTextTests
{
    [Fact]
    public void A_failed_objective_is_the_reason()
    {
        var objectives = new[]
        {
            new MissionObjective("a", "Hold the bridge", true, ObjectiveStatus.Completed),
            new MissionObjective("b", "Keep the convoy alive", true, ObjectiveStatus.Failed),
        };

        var lines = MissionDefeatText.Lines(objectives, Array.Empty<MissionMessage>());

        Assert.Equal(new[] { "Failed: Keep the convoy alive" }, lines);
    }

    [Fact]
    public void Without_a_failed_objective_the_last_message_is_the_reason()
    {
        var messages = new[] { new MissionMessage(1, 10, "Reinforcements are late."), new MissionMessage(2, 99, "The base is lost.") };

        var lines = MissionDefeatText.Lines(Array.Empty<MissionObjective>(), messages);

        Assert.Equal(new[] { "The base is lost." }, lines);
    }

    [Fact]
    public void With_nothing_to_say_the_mission_is_simply_lost()
    {
        var lines = MissionDefeatText.Lines(Array.Empty<MissionObjective>(), Array.Empty<MissionMessage>());

        Assert.Equal(new[] { MissionDefeatText.NoReason }, lines);
    }

    [Fact]
    public void Hidden_failed_objectives_are_not_given_as_the_reason()
    {
        var objectives = new[] { new MissionObjective("h", "Secret", false, ObjectiveStatus.Failed, Hidden: true) };
        var messages = new[] { new MissionMessage(1, 5, "Try again.") };

        Assert.Equal(new[] { "Try again." }, MissionDefeatText.Lines(objectives, messages));
    }
}
