// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using System.Globalization;
using System.Text;
using Tomlyn;
using Tomlyn.Model;

namespace Rts.Game.Campaign;

/// <summary>
/// Campaign progress of one profile and faction (plan section 4): <c>{version, faction, completed[], difficulty{}, techSet[]}</c>.
/// Game-layer data, NOT sim state: a mission save stores its own mission id and the tech set at start, so losing or editing this file never
/// corrupts a sim save. Human-readable TOML, one file per faction (<see cref="DefaultPath"/>). Immutable; every change returns a new record.
/// </summary>
/// <param name="Version">File format version (<see cref="CurrentVersion"/>).</param>
/// <param name="Faction">Faction id ("authority", "directorate", "left_behind", "expedition").</param>
/// <param name="Completed">Completed mission ids in the order they were first completed.</param>
/// <param name="Difficulty">Skirmish tier (1..5) each completed mission was last won on, by mission id.</param>
/// <param name="TechSet">The campaign tech set: type ids granted by finished missions (ordinal order).</param>
/// <param name="Choices">C-03: the won mission id of each decided choice slot, by slot mission id (<c>[choice]</c> table); null or empty = none decided.</param>
public sealed record CampaignProgress(
    int Version, string Faction, IReadOnlyList<string> Completed, IReadOnlyDictionary<string, int> Difficulty, IReadOnlyList<string> TechSet,
    IReadOnlyDictionary<string, string>? Choices = null)
{
    /// <summary>C-03: the won mission id of a slot, or null while the slot is undecided.</summary>
    public string? ChoiceOf(string slotId) => Choices != null && Choices.TryGetValue(slotId, out string? won) ? won : null;

    /// <summary>The file format version this build reads and writes.</summary>
    public const int CurrentVersion = 1;

    /// <summary>An empty record for a faction.</summary>
    public static CampaignProgress New(string faction) =>
        new(CurrentVersion, faction, Array.Empty<string>(), new SortedDictionary<string, int>(StringComparer.Ordinal), Array.Empty<string>());

    /// <summary>The default path: <c>campaign_&lt;faction&gt;.toml</c> in the folder that holds settings.toml.</summary>
    public static string DefaultPath(string faction) =>
        Path.Combine(Path.GetDirectoryName(Settings.DefaultPath) ?? ".", "campaign_" + faction + ".toml");

    /// <summary>
    /// C-04-03 (D-364, design 24 §3.5): the co-op campaign file of a faction, <c>campaign_coop_&lt;faction&gt;.toml</c>, next to
    /// <see cref="DefaultPath"/>. Same format, loaded and saved by the same methods (pass this path); solo files are never touched by co-op.
    /// </summary>
    public static string CoopPathFor(string faction) =>
        Path.Combine(Path.GetDirectoryName(Settings.DefaultPath) ?? ".", "campaign_coop_" + faction + ".toml");

    /// <summary>True if the mission is completed.</summary>
    public bool IsCompleted(string missionId) => Completed.Contains(missionId);

    /// <summary>The record with a mission won on a tier (1..5): adds it to <see cref="Completed"/> once, keeps the highest tier, and merges the tech it unlocks.</summary>
    /// <param name="missionId">The won mission.</param>
    /// <param name="tier">Tier 1..5.</param>
    /// <param name="unlocks">Tech ids the mission unlocks.</param>
    /// <param name="choiceSlot">C-03: the slot mission id when the mission is one option of a choice slot; the first win decides the slot and later wins keep it.</param>
    public CampaignProgress WithWin(string missionId, int tier, IEnumerable<string> unlocks, string? choiceSlot = null)
    {
        if (string.IsNullOrWhiteSpace(missionId)) throw new ArgumentException("mission id is empty", nameof(missionId));
        if (tier is < 1 or > 5) throw new ArgumentOutOfRangeException(nameof(tier), "tier must be 1..5");
        var done = Completed.ToList();
        if (!done.Contains(missionId)) done.Add(missionId);
        var diff = new SortedDictionary<string, int>(Difficulty.ToDictionary(k => k.Key, k => k.Value), StringComparer.Ordinal);
        diff[missionId] = diff.TryGetValue(missionId, out int old) ? Math.Max(old, tier) : tier;
        var tech = new SortedSet<string>(TechSet, StringComparer.Ordinal);
        foreach (string id in unlocks) if (!string.IsNullOrWhiteSpace(id)) tech.Add(id);
        var choices = new SortedDictionary<string, string>(Choices?.ToDictionary(k => k.Key, k => k.Value) ?? new Dictionary<string, string>(), StringComparer.Ordinal);
        if (choiceSlot != null && !choices.ContainsKey(choiceSlot)) choices[choiceSlot] = missionId;
        return this with { Completed = done, Difficulty = diff, TechSet = tech.ToList(), Choices = choices };
    }

    /// <summary>The record as TOML text (stable: completed in order, difficulty and techSet sorted).</summary>
    public string ToToml()
    {
        var sb = new StringBuilder();
        sb.AppendLine("# 40 Years After campaign progress. Delete this file to restart this faction's campaign.");
        sb.AppendLine("version = " + Version.ToString(CultureInfo.InvariantCulture));
        sb.AppendLine("faction = " + Quote(Faction));
        sb.AppendLine("completed = " + List(Completed));
        sb.AppendLine("techSet = " + List(TechSet.OrderBy(x => x, StringComparer.Ordinal)));
        sb.AppendLine();
        sb.AppendLine("[difficulty]");
        foreach (var kv in Difficulty.OrderBy(k => k.Key, StringComparer.Ordinal))
            sb.AppendLine(Quote(kv.Key) + " = " + kv.Value.ToString(CultureInfo.InvariantCulture));
        if (Choices is { Count: > 0 })
        {
            sb.AppendLine();
            sb.AppendLine("[choice]   # C-03: slot mission id = the mission won there");
            foreach (var kv in Choices.OrderBy(k => k.Key, StringComparer.Ordinal))
                sb.AppendLine(Quote(kv.Key) + " = " + Quote(kv.Value));
        }

        return sb.ToString();
    }

    /// <summary>Parses file text strictly. Throws <see cref="InvalidDataException"/> for bad TOML, a newer version, or wrong-typed or out-of-range values.</summary>
    public static CampaignProgress Parse(string text)
    {
        var warnings = new List<string>();
        CampaignProgress p = ParseTolerant(text, warnings);
        if (warnings.Count > 0) throw new InvalidDataException("campaign progress: " + warnings[0]);
        return p;
    }

    /// <summary>
    /// U-08 (GAMESYS-04): parses file text and keeps every valid entry. A bad completed or tech id, a bad difficulty entry or a list or table of
    /// the wrong type is skipped and described in <paramref name="warnings"/>. Structural faults (bad TOML, a missing or newer version, a
    /// missing faction) still throw <see cref="InvalidDataException"/>.
    /// </summary>
    internal static CampaignProgress ParseTolerant(string text, List<string> warnings)
    {
        TomlTable root;
        try { root = TomlSerializer.Deserialize<TomlTable>(text) ?? new TomlTable(); }
        catch (Exception e) { throw new InvalidDataException("campaign progress: " + e.Message, e); }
        if (!root.TryGetValue("version", out object? v) || v is not long version) throw new InvalidDataException("campaign progress: missing version");
        if (version < 1 || version > CurrentVersion) throw new InvalidDataException("campaign progress: unsupported version " + version);
        if (!root.TryGetValue("faction", out object? f) || f is not string { Length: > 0 } faction) throw new InvalidDataException("campaign progress: missing faction");

        var completed = new List<string>();
        foreach (string id in Strings(root, "completed", faction, warnings)) if (!completed.Contains(id)) completed.Add(id);
        var tech = new SortedSet<string>(Strings(root, "techSet", faction, warnings), StringComparer.Ordinal);
        var diff = new SortedDictionary<string, int>(StringComparer.Ordinal);
        if (root.TryGetValue("difficulty", out object? d))
        {
            if (d is not TomlTable dt)
            {
                warnings.Add($"{faction}: difficulty is not a table, so it was skipped");
            }
            else
            {
                foreach (var kv in dt)
                {
                    if (kv.Value is long tier && tier >= 1 && tier <= 5) diff[kv.Key] = (int)tier;
                    else warnings.Add($"{faction}: difficulty '{kv.Key}' must be 1..5, so that entry was skipped");
                }
            }
        }

        var choices = new SortedDictionary<string, string>(StringComparer.Ordinal);
        if (root.TryGetValue("choice", out object? c))
        {
            if (c is not TomlTable ct)
            {
                warnings.Add($"{faction}: choice is not a table, so it was skipped");
            }
            else
            {
                foreach (var kv in ct)
                {
                    if (kv.Key.Length > 0 && kv.Value is string { Length: > 0 } won) choices[kv.Key] = won;
                    else warnings.Add($"{faction}: choice '{kv.Key}' must be a mission id, so that entry was skipped");
                }
            }
        }

        return new CampaignProgress((int)version, faction, completed, diff, tech.ToList(), choices);
    }

    /// <summary>
    /// Loads the file; never throws. A missing or unreadable file, or one for another faction, gives an empty record. S18 GS-05: a file that
    /// exists but cannot be parsed (bad TOML, a newer version, bad values, another faction) is first renamed to <c>&lt;file&gt;.bad</c>, so the
    /// next save does not destroy it.
    /// </summary>
    public static CampaignProgress Load(string faction, string? path = null) => LoadWithWarnings(faction, path).Progress;

    /// <summary>
    /// U-08 (GAMESYS-04): loads the file like <see cref="Load"/>, but keeps every valid entry when only some entries are bad. A skipped
    /// entry is logged and returned in <c>Warnings</c> for the menu to show; a file that cannot be read at all (structural fault, or another
    /// faction) is set aside as <c>.bad</c> and gives an empty record, with a warning saying so. Never throws.
    /// </summary>
    public static (CampaignProgress Progress, IReadOnlyList<string> Warnings) LoadWithWarnings(string faction, string? path = null)
    {
        string file = path ?? DefaultPath(faction);
        var warnings = new List<string>();
        try
        {
            if (!File.Exists(file)) return (New(faction), warnings);
            CampaignProgress p;
            try
            {
                p = ParseTolerant(File.ReadAllText(file), warnings);
            }
            catch (InvalidDataException e)
            {
                return SetAside(faction, file, e.Message);
            }

            if (p.Faction != faction) return SetAside(faction, file, "it is for another faction");
            foreach (string w in warnings) Console.Error.WriteLine("campaign: " + w);
            return (p, warnings);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or System.Security.SecurityException)
        {
            return (New(faction), warnings);
        }
    }

    private static (CampaignProgress Progress, IReadOnlyList<string> Warnings) SetAside(string faction, string file, string reason)
    {
        KeepAsBad(file);
        return (New(faction), new List<string> { Describe(faction, file, reason) });
    }

    private static string Describe(string faction, string file, string reason)
    {
        string text = $"campaign progress for {faction} could not be read ({reason}); it was kept as {Path.GetFileName(file)}.bad and the campaign starts over";
        Console.Error.WriteLine("campaign: " + text);
        return text;
    }

    /// <summary>S18 GS-05: renames an unreadable profile file to <c>&lt;file&gt;.bad</c> (replacing an older one); never throws.</summary>
    internal static void KeepAsBad(string file)
    {
        try { File.Move(file, file + ".bad", overwrite: true); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
    }

    /// <summary>Writes the file (folders are created) through a temporary file. Returns false instead of throwing.</summary>
    public bool Save(string? path = null)
    {
        try
        {
            string file = path ?? DefaultPath(Faction);
            string? dir = Path.GetDirectoryName(file);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            AtomicFile.WriteAllText(file, ToToml());   // U-10: flushed to disk, then renamed over the old file
            return true;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    // U-08: the valid ids of a list; a list of the wrong type gives none, and each bad item is skipped with a warning.
    private static List<string> Strings(TomlTable root, string key, string faction, List<string> warnings)
    {
        var ids = new List<string>();
        if (!root.TryGetValue(key, out object? raw)) return ids;
        if (raw is not TomlArray a)
        {
            warnings.Add($"{faction}: {key} is not a list, so it was skipped");
            return ids;
        }

        foreach (object? item in a)
        {
            if (item is string { Length: > 0 } s) ids.Add(s);
            else warnings.Add($"{faction}: a {key} entry is not an id, so it was skipped");
        }

        return ids;
    }

    private static string List(IEnumerable<string> ids) => "[" + string.Join(", ", ids.Select(Quote)) + "]";

    internal static string Quote(string s) => "\"" + s.Replace("\\", "\\\\").Replace("\"", "\\\"") + "\"";
}
