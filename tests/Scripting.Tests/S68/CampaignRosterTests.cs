// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Data;
using Rts.Sim.Rules;

namespace Rts.Scripting.Tests.S68;

/// <summary>S68 (D-433): every unit and structure a player can build in skirmish turns up in its faction's campaign (the Assessor and the Refinery Rig never did).</summary>
public sealed class CampaignRosterTests
{
    [Theory]
    [InlineData("auth")]
    [InlineData("dir")]
    [InlineData("lb")]
    [InlineData("exp")]
    public void Every_buildable_type_is_unlocked_somewhere_in_the_campaign(string prefix)
    {
        string rulesDir = RulesLocator.FindRulesDir(AppContext.BaseDirectory)!;
        SimRules rules = RulesLoader.Load(rulesDir).Sim;
        var granted = new HashSet<string>(StringComparer.Ordinal);
        string scripts = "";
        foreach (string dir in Directory.GetDirectories(Path.Combine(rulesDir, "..", "missions"), prefix + "_*"))
        {
            MissionDef m = MissionLoader.Load(dir);
            granted.UnionWith(m.StartsWith);
            granted.UnionWith(m.UnlocksOnWin);
            scripts += File.ReadAllText(Path.Combine(dir, m.ScriptFile));
        }
        var all = rules.Infantry.Select(t => t.Id)
            .Concat(rules.Vehicles.Where(t => t.Buildable).Select(t => t.Id))
            .Concat(rules.Buildings.Where(t => t.Buildable).Select(t => t.Id));
        string[] missing = all.Where(id => id.StartsWith(prefix + "_", StringComparison.Ordinal) && !granted.Contains(id) && !scripts.Contains("\"" + id + "\"")).ToArray();
        Assert.True(missing.Length == 0, "never in the campaign: " + string.Join(", ", missing));
    }
}
