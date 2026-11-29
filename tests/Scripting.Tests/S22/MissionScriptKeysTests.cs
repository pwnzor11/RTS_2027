// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using System.Text.RegularExpressions;

namespace Rts.Scripting.Tests.S22;

/// <summary>
/// M13-21: a static cross-check of every mission folder. The campaign bots only reach the keys their tier path runs, so a key used only
/// by a tier-gated event (a second bomber sortie, a second relief group) could be missing without any runtime locale warning.
/// </summary>
public sealed partial class MissionScriptKeysTests
{
    // A locale key as written in mission.lua: a lower-case prefix with an optional digit, then dotted lower-case parts.
    [GeneratedRegex("\"([a-z]+[0-9]?(?:\\.[a-z0-9_]+)+)\"(\\s*\\.\\.)?")]
    private static partial Regex KeyLiteral();

    [GeneratedRegex("^\\s*\"?([A-Za-z0-9_.]+)\"?\\s*=", RegexOptions.Multiline)]
    private static partial Regex LocaleKey();

    public static IEnumerable<object[]> MissionFolders()
    {
        string root = Path.Combine(TestData.DataDir, "missions");
        foreach (string dir in Directory.GetDirectories(root).OrderBy(d => d, StringComparer.Ordinal))
            if (File.Exists(Path.Combine(dir, "mission.lua")) && File.Exists(Path.Combine(dir, "locale.toml")))
                yield return new object[] { Path.GetFileName(dir) };
    }

    private static HashSet<string> LocaleKeysOf(string text, out HashSet<string> voiceKeys)
    {
        var all = new HashSet<string>(StringComparer.Ordinal);
        voiceKeys = new HashSet<string>(StringComparer.Ordinal);
        int voiceAt = text.IndexOf("\n[voice]", StringComparison.Ordinal);
        foreach (Match m in LocaleKey().Matches(text))
        {
            if (voiceAt >= 0 && m.Index > voiceAt) voiceKeys.Add(m.Groups[1].Value);
            else all.Add(m.Groups[1].Value);
        }
        return all;
    }

    /// <summary>Every locale key a mission.lua names (messages, radio, objectives, timers, fail texts) has a text in the mission's locale.toml.</summary>
    [Theory]
    [MemberData(nameof(MissionFolders))]
    public void Every_key_the_script_uses_has_a_locale_text(string id)
    {
        string dir = Path.Combine(TestData.DataDir, "missions", id);
        HashSet<string> keys = LocaleKeysOf(File.ReadAllText(Path.Combine(dir, "locale.toml")), out _);
        var missing = new List<string>();
        foreach (Match m in KeyLiteral().Matches(File.ReadAllText(Path.Combine(dir, "mission.lua"))))
        {
            string key = m.Groups[1].Value;
            bool prefix = m.Groups[2].Success;   // "lb2.radio.post" .. n builds its key at run time
            if (prefix ? !keys.Any(k => k.StartsWith(key, StringComparison.Ordinal)) : !keys.Contains(key)) missing.Add(key);
        }
        Assert.True(missing.Count == 0, $"{id}: keys used by mission.lua but missing from locale.toml: {string.Join(", ", missing.Distinct())}");
    }

    /// <summary>Every [voice] entry names a key that has a text line.</summary>
    [Theory]
    [MemberData(nameof(MissionFolders))]
    public void Every_voice_entry_belongs_to_a_text_line(string id)
    {
        string dir = Path.Combine(TestData.DataDir, "missions", id);
        HashSet<string> keys = LocaleKeysOf(File.ReadAllText(Path.Combine(dir, "locale.toml")), out HashSet<string> voice);
        Assert.True(voice.All(keys.Contains), $"{id}: voice entries without a text line: {string.Join(", ", voice.Where(v => !keys.Contains(v)))}");
    }

    /// <summary>The scripted enemy arrivals added in M13-21 are announced: the key pair exists and the script plays both.</summary>
    [Theory]
    [InlineData("exp_03", "e3.raid2", "e3.radio.raid2")]
    [InlineData("exp_03", "e3.third", "e3.radio.third")]
    [InlineData("exp_04", "e4.finale", "e4.radio.finale")]
    [InlineData("dir_02", "d2.reserve2", "d2.radio.reserve2")]
    [InlineData("lb_01", "lb1.relief2", "lb1.radio.relief2")]
    [InlineData("lb_05", "l5.muster", "l5.radio.muster")]
    [InlineData("lb_05", "l5.answer", "l5.radio.answer")]
    [InlineData("lb_08", "l8.wave2", "l8.radio.wave2")]
    [InlineData("lb_08", "l8.wave3", "l8.radio.wave3")]
    [InlineData("lb_10", "l10.north", "l10.radio.north")]
    [InlineData("lb_10", "l10.west", "l10.radio.west")]
    [InlineData("lb_12", "l12.scramble", "l12.radio.shot")]
    [InlineData("lb_12", "l12.patrol", "l12.radio.patrol")]
    [InlineData("lb_11", "l11.sortie", "l11.radio.sortie")]
    [InlineData("lb_11", "l11.pen.free", "l11.radio.pen")]
    [InlineData("lb_04", "lb4.landing2", "lb4.radio.landing2")]
    [InlineData("exp_03", "e3.auth2", "e3.radio.auth2")]
    [InlineData("exp_04", "e4.col2", "e4.radio.col2")]
    [InlineData("exp_04", "e4.fuel", "e4.radio.march")]
    [InlineData("auth_01", "a1.raid1", "a1.radio.raid1")]
    [InlineData("auth_01", "a1.raid2", "a1.radio.raid2")]
    [InlineData("auth_02", "a2.wave2", "a2.radio.wave2")]
    [InlineData("auth_02", "a2.wave3", "a2.radio.wave3")]
    [InlineData("auth_03", "a3.home2", "a3.radio.home2")]
    [InlineData("auth_03", "a3.home3", "a3.radio.home3")]
    [InlineData("auth_04", "a4.raid2", "a4.radio.raid2")]
    [InlineData("auth_05", "a5.patrol", "a5.radio.patrol")]
    [InlineData("auth_06", "a6.raid1", "a6.radio.raid1")]
    [InlineData("auth_06", "a6.raid2", "a6.radio.raid2")]
    [InlineData("auth_12", "a12.raid", "a12.radio.raid")]
    [InlineData("auth_12", "a12.air1", "a12.radio.air1")]
    [InlineData("auth_10", "a10.raid1", "a10.radio.raid1")]
    [InlineData("auth_10", "a10.raid2", "a10.radio.raid2")]
    [InlineData("auth_07", "a7.hunt1", "a7.radio.hunt1")]
    [InlineData("auth_07", "a7.hunt2", "a7.radio.hunt2")]
    [InlineData("auth_08", "a8.moles1", "a8.radio.moles1")]
    [InlineData("auth_08", "a8.moles2", "a8.radio.moles2")]
    [InlineData("dir_05", "d5.alarm1", "d5.radio.alarm1")]
    [InlineData("dir_05", "d5.alarm2", "d5.radio.alarm2")]
    [InlineData("dir_11", "d11.ship", "d11.radio.ship")]
    [InlineData("dir_08", "d8.report", "d8.radio.report")]   // S49: the informants report a lingering battalion
    [InlineData("dir_06", "d6.rail", "d6.radio.rail")]   // S48: tier 1 has no rail gang
    [InlineData("dir_07", "d7.column2", "d7.radio.column2")]   // S49: tier 1 has one column only
    [InlineData("dir_07", "d7.probe", "d7.radio.probe")]   // S49: tier 1 has no north probe
    [InlineData("dir_07", "d7.chase", "d7.radio.chase")]   // S49: tier 1 has no chase column
    [InlineData("lb_07", "l7.rear", "l7.radio.rear")]   // S49: tier 1 has no rear guard
    [InlineData("dir_09", "d9.east", "d9.radio.east")]   // S49: tier 1 has no east column
    [InlineData("dir_10", "d10.relief", "d10.radio.relief")]   // S49: tier 1 has no relief rig
    [InlineData("lb_06", "lb6.scouts", "lb6.radio.scouts")]
    [InlineData("lb_06", "lb6.late", "lb6.radio.late")]
    [InlineData("lb_09", "l9.half", "l9.radio.half")]
    [InlineData("lb_09", "l9.close", "l9.radio.close")]
    [InlineData("dir_01", "d1.wave2", "d1.radio.wave2")]
    [InlineData("dir_02", "d2.convoy2", "d2.radio.convoy2")]
    [InlineData("dir_12", "d12.patrol", "d12.radio.patrol")]
    [InlineData("dir_12", "d12.wave", "d12.radio.wave")]
    [InlineData("dir_04", "d4.wave2", "d4.radio.wave2")]
    [InlineData("dir_04", "d4.wave3", "d4.radio.wave3")]
    [InlineData("exp_01", "e1.wave2", "e1.radio.wave2")]
    [InlineData("exp_02", "e2.wave2", "e2.radio.wave2")]
    [InlineData("exp_05", "e5.band", "e5.radio.band")]
    [InlineData("exp_05", "e5.band2", "e5.radio.band2")]
    [InlineData("exp_09", "e9.band", "e9.radio.band")]
    [InlineData("exp_09", "e9.patrol", "e9.radio.patrol")]
    [InlineData("exp_09", "e9.fighters", "e9.radio.fighters")]
    [InlineData("exp_09", "e9.band2", "e9.radio.band2")]
    [InlineData("exp_09", "e9.patrol2", "e9.radio.patrol2")]
    [InlineData("exp_06", "e6.wave1", "e6.radio.wrenfield")]
    [InlineData("exp_06", "e6.wave2", "e6.radio.wave2")]
    [InlineData("exp_06", "e6.ship2", "e6.radio.ship2")]
    [InlineData("exp_10", "e10.watch", "e10.radio.watch")]
    [InlineData("exp_12", "e12.wave1", "e12.radio.wave1")]
    [InlineData("exp_12", "e12.wave2", "e12.radio.wave2")]
    [InlineData("exp_12", "e12.ship2", "e12.radio.ship2")]
    [InlineData("exp_12", "e12.hhour", "e12.radio.hhour")]
    [InlineData("exp_11", "e11.raid1", "e11.radio.raid1")]
    [InlineData("exp_11", "e11.raid2", "e11.radio.raid2")]
    [InlineData("exp_11", "e11.raid3", "e11.radio.raid3")]
    [InlineData("exp_11", "e11.raid4", "e11.radio.raid4")]
    [InlineData("exp_07", "e7.cliffs", "e7.radio.cliffs")]
    [InlineData("exp_08", "e8.met", "e8.radio.met")]
    [InlineData("exp_08", "e8.relief", "e8.radio.relief")]
    public void Previously_silent_arrivals_have_a_message_and_a_radio_line(string id, string message, string radio)
    {
        string dir = Path.Combine(TestData.DataDir, "missions", id);
        string lua = File.ReadAllText(Path.Combine(dir, "mission.lua"));
        HashSet<string> keys = LocaleKeysOf(File.ReadAllText(Path.Combine(dir, "locale.toml")), out _);
        Assert.Contains(message, keys);
        Assert.Contains(radio, keys);
        Assert.Contains($"Media.MessageKey(\"{message}\")", lua);
        Assert.Contains($"\"{radio}\")", lua);
    }
}
