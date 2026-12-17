// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Tomlyn;
using Tomlyn.Model;

namespace Rts.Game.Audio;

/// <summary>V-01: which crew voice a unit uses. Vehicles, ships and aircraft all use <see cref="Vehicle"/>.</summary>
public enum BarkSet
{
    /// <summary>Soldiers.</summary>
    Infantry,
    /// <summary>Vehicle, ship and aircraft crews.</summary>
    Vehicle,
}

/// <summary>V-01: what the player just did to the unit.</summary>
public enum BarkSituation
{
    /// <summary>The unit was selected.</summary>
    Select,
    /// <summary>A move (or other non-attack) order.</summary>
    Move,
    /// <summary>An attack order.</summary>
    Attack,
}

/// <summary>The faction and crew voice of the unit a bark is for.</summary>
public readonly record struct BarkVoice(string Faction, BarkSet Set)
{
    /// <summary>The voice for a unit of audio class <paramref name="unitClass"/> (infantry | vehicle | ship | air) and faction key; null for a neutral unit.</summary>
    public static BarkVoice? For(string unitClass, string? faction) =>
        faction is null ? null : new BarkVoice(faction, unitClass == "infantry" ? BarkSet.Infantry : BarkSet.Vehicle);
}

/// <summary>One line of data/audio/barks.toml.</summary>
public sealed record BarkLine(string Id, string Faction, BarkSet Set, BarkSituation Situation, string Text, string File);

/// <summary>V-01: data/audio/barks.toml, the unit voice lines (4 factions x 2 sets x 3 situations x 3 lines).</summary>
public sealed class BarkTable
{
    private readonly List<BarkLine> _lines;

    private BarkTable(List<BarkLine> lines) => _lines = lines;

    /// <summary>Every line in file order.</summary>
    public IReadOnlyList<BarkLine> Lines => _lines;

    /// <summary>An empty table (no barks).</summary>
    public static BarkTable Empty { get; } = new(new List<BarkLine>());

    /// <summary>Loads <paramref name="path"/>; an absent file gives <see cref="Empty"/>.</summary>
    public static BarkTable Load(string path) => File.Exists(path) ? Parse(File.ReadAllText(path)) : Empty;

    /// <summary>Parses barks.toml text. Throws <see cref="InvalidDataException"/> for a line with a missing or unknown field.</summary>
    public static BarkTable Parse(string text)
    {
        TomlTable root;
        try
        {
            root = TomlSerializer.Deserialize<TomlTable>(text) ?? new TomlTable();
        }
        catch (Exception e)
        {
            throw new InvalidDataException("barks.toml: " + e.Message, e);
        }

        var lines = new List<BarkLine>();
        if (root.TryGetValue("bark", out object? o) && o is System.Collections.IEnumerable items)
        {
            foreach (object? item in items)
            {
                if (item is not TomlTable t) continue;
                string id = Field(t, "id", "?");
                string faction = Field(t, "faction", id);
                string set = Field(t, "set", id);
                string situation = Field(t, "situation", id);
                BarkSet s = set switch { "infantry" => BarkSet.Infantry, "vehicle" => BarkSet.Vehicle, _ => throw new InvalidDataException($"barks.toml: '{id}' has unknown set '{set}'") };
                BarkSituation sit = situation switch
                {
                    "select" => BarkSituation.Select,
                    "move" => BarkSituation.Move,
                    "attack" => BarkSituation.Attack,
                    _ => throw new InvalidDataException($"barks.toml: '{id}' has unknown situation '{situation}'"),
                };
                lines.Add(new BarkLine(id, faction, s, sit, Field(t, "text", id), Field(t, "file", id)));
            }
        }

        return new BarkTable(lines);
    }

    /// <summary>The lines for one voice and situation, in file order.</summary>
    public IEnumerable<BarkLine> For(string faction, BarkSet set, BarkSituation situation) =>
        _lines.Where(l => l.Set == set && l.Situation == situation && string.Equals(l.Faction, faction, StringComparison.Ordinal));

    private static string Field(TomlTable t, string key, string id) =>
        t.TryGetValue(key, out object? v) && v is string s && s.Length > 0 ? s : throw new InvalidDataException($"barks.toml: '{id}' has no {key}");
}

/// <summary>What <see cref="UnitBarks.TryBark"/> did.</summary>
public enum BarkResult
{
    /// <summary>A line was played; the click sound is not needed.</summary>
    Played,
    /// <summary>Unit voices are off, nothing is selected, or no file exists for this unit: the caller plays the click as before.</summary>
    NoVoice,
    /// <summary>A bark started less than <see cref="UnitBarks.CooldownMs"/> ago, so this one was dropped (the caller still plays the click).</summary>
    Dropped,
}

/// <summary>
/// V-01: picks and plays unit voice barks. View-side only: the three lines of a voice and situation are used in turn by a counter here (never the
/// simulation RNG), one bark plays at a time (a bark within <see cref="CooldownMs"/> of the last one is dropped, so a box select or rapid clicks do not
/// stack voices), and a line whose file does not exist is never chosen, so until the audio is generated everything falls back to the click sounds.
/// </summary>
public sealed class UnitBarks
{
    /// <summary>A bark that starts less than this long after the previous one is dropped.</summary>
    public const int CooldownMs = 1200;

    private readonly BarkTable _table;
    private readonly Action<string> _play;
    private readonly Func<long> _clockMs;
    private readonly Dictionary<(string, BarkSet, BarkSituation), List<string>> _available = new();
    private readonly Dictionary<(string, BarkSet, BarkSituation), int> _next = new();
    private long _lastMs = long.MinValue / 2;

    /// <summary>
    /// Creates the picker. <paramref name="exists"/> says whether a bark file (a path under the audio folder, such as <c>voice/barks/authority/infantry_select_1.ogg</c>)
    /// is there; it is asked once per line, now. <paramref name="play"/> plays a file; <paramref name="clockMs"/> is a wall clock in milliseconds.
    /// </summary>
    public UnitBarks(BarkTable table, Func<string, bool> exists, Action<string> play, Func<long> clockMs)
    {
        _table = table;
        _play = play;
        _clockMs = clockMs;
        foreach (BarkLine l in table.Lines)
        {
            if (!exists(l.File)) continue;
            (string, BarkSet, BarkSituation) key = (l.Faction, l.Set, l.Situation);
            if (!_available.TryGetValue(key, out List<string>? files)) _available[key] = files = new List<string>();
            files.Add(l.File);
            AvailableCount++;
        }
    }

    /// <summary>Whether the "Unit voices" setting is on (default true).</summary>
    public bool Enabled { get; set; } = true;

    /// <summary>Gives the voice of the first selected unit of the local player, or null (nothing selected, a building, a neutral unit). Read only when a bark is wanted.</summary>
    public Func<BarkVoice?>? Lead { get; set; }

    /// <summary>How many of the lines in the table have their audio file.</summary>
    public int AvailableCount { get; }

    /// <summary>The number of lines in the table.</summary>
    public int TotalCount => _table.Lines.Count;

    /// <summary>The one line of text for the log at load: how many bark files are there.</summary>
    public string LoadSummary() =>
        AvailableCount == 0
            ? $"audio: unit barks: no bark files yet ({TotalCount} lines in barks.toml), the click sounds play"
            : $"audio: unit barks: {AvailableCount} of {TotalCount} bark files found";

    /// <summary>Plays a bark of the lead unit's voice for <paramref name="situation"/>, when there is one (see <see cref="BarkResult"/>).</summary>
    public BarkResult TryBark(BarkSituation situation)
    {
        if (!Enabled || _available.Count == 0 || Lead?.Invoke() is not { } voice) return BarkResult.NoVoice;
        return TryBark(voice, situation);
    }

    /// <summary>As <see cref="TryBark(BarkSituation)"/> for a known voice.</summary>
    public BarkResult TryBark(BarkVoice voice, BarkSituation situation)
    {
        if (!Enabled) return BarkResult.NoVoice;
        (string, BarkSet, BarkSituation) key = (voice.Faction, voice.Set, situation);
        if (!_available.TryGetValue(key, out List<string>? files) || files.Count == 0) return BarkResult.NoVoice;
        long now = _clockMs();
        if (now - _lastMs < CooldownMs) return BarkResult.Dropped;
        _next.TryGetValue(key, out int n);
        _next[key] = n + 1;
        _lastMs = now;
        _play(files[n % files.Count]);
        return BarkResult.Played;
    }
}
