// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Game.Tests.A43Text;

namespace Rts.Game.Tests.S67;

/// <summary>PT-68 / PT-138 (tier names and starting tiers), PT-139 (radio voices), PT-143 (unit voices out of known issues).</summary>
public sealed class S67ReleaseNotesTests
{
    private static string Notes() => File.ReadAllText(Path.Combine(RepoPath.Root, "docs", "RELEASE_NOTES_1.0.md"));

    [Fact]
    public void Tier_names_match_the_difficulty_file_and_the_starting_tiers_are_stated()
    {
        string notes = Notes();
        Assert.Contains("3 Veteran", notes);
        Assert.Contains("A skirmish starts at tier 2 (Regular)", notes);
        Assert.Contains("a campaign mission starts at tier 3 (Veteran)", notes);
        Assert.DoesNotContain("the standard AI tier (3) is even", notes);
    }

    [Fact]
    public void Radio_voices_are_described_as_every_campaign_mission()
    {
        Assert.Contains("Every campaign mission has voiced radio lines.", Notes());
    }

    [Fact]
    public void Unit_voices_are_not_listed_as_a_known_issue()
    {
        string notes = Notes();
        int known = notes.IndexOf("## Known issues", StringComparison.Ordinal);
        int next = notes.IndexOf("\n## ", known + 1, StringComparison.Ordinal);
        string section = notes.Substring(known, next < 0 ? notes.Length - known : next - known);
        Assert.DoesNotContain("Unit voices are in", section);
        Assert.DoesNotContain("radio voices", section);
    }
}
