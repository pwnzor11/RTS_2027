// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Game.Tests.Archive;

namespace Rts.Game.Tests.A43Text;

/// <summary>Session 67 playtest fixes to README.md (PT-130 to PT-142). Each check fails on the pre-session text.</summary>
public sealed class ReadmePlaytestTests
{
    private static string Readme() => File.ReadAllText(Path.Combine(RepoPath.Root, "README.md"));

    [Fact]
    public void Field_Manual_block_appears_once_and_the_stale_status_table_is_gone()   // PT-132
    {
        string readme = Readme();
        Assert.Equal(1, CountOf(readme, "![Field Manual cover]"));
        Assert.DoesNotContain("The full manual (about 108 pages", readme);
        Assert.DoesNotContain("| Audit fixes (pathing", readme);
    }

    [Fact]
    public void Roster_costs_match_the_rules_for_marine_and_glide_tank()   // PT-133
    {
        string readme = Readme();
        Assert.Contains("| Marine | 130 | 1 | Landing infantry |", readme);
        Assert.Contains("| Glide Tank | 900 | 2 | Hover medium armour |", readme);
        Assert.DoesNotContain("| Marine | 150 |", readme);
        Assert.DoesNotContain("| Glide Tank | 960 |", readme);
    }

    [Fact]
    public void Tether_swimming_and_mines_are_not_described_as_coming_later()   // PT-134
    {
        string readme = Readme();
        Assert.DoesNotContain("comes later", readme);
        Assert.DoesNotContain("come later", readme);
    }

    [Fact]
    public void Provision_Store_supply_is_ten_stocked_and_five_unstocked()   // PT-137
    {
        string readme = Readme();
        Assert.Contains("The Expedition's Provision Store adds 10 while a shipment has stocked it recently, and 5 when it is not stocked.", readme);
    }

    [Fact]
    public void Build_roster_marks_the_three_types_that_are_not_built()   // PT-142
    {
        string readme = Readme();
        Assert.Contains("| Packed Rig | 1500 | 1 | Not built: the start-kit form of a rig |", readme);
        Assert.Contains("| Supply Tender | 1500 | 1 | Not built: spawned by home shipments |", readme);
        Assert.Contains("| Command Ship | 1500 | 1 | Not built: the start unit, deployed ashore |", readme);
    }

    [Fact]
    public void Campaign_line_describes_twelve_missions_per_faction_with_two_alternatives()   // PT-131
    {
        string readme = Readme();
        Assert.DoesNotContain("four campaigns of four missions", readme);
        Assert.Contains("12 missions each, and two of them have an alternative mission", readme);
    }

    private static int CountOf(string text, string needle)
    {
        int n = 0, i = 0;
        while ((i = text.IndexOf(needle, i, StringComparison.Ordinal)) >= 0) { n++; i += needle.Length; }
        return n;
    }
}
