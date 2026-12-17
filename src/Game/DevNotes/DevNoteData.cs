// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using System.Globalization;
using System.Text.Encodings.Web;
using System.Text.Json;

namespace Rts.Game.DevNotes;

/// <summary>What is being played, as far as it is known. A value that is not known is null (never guessed).</summary>
/// <param name="Kind">skirmish, mission, sandbox, demo, replay or menu.</param>
/// <param name="MissionId">The mission id for a campaign mission.</param>
/// <param name="Map">The map's name.</param>
/// <param name="Biome">The generated map's biome.</param>
/// <param name="MapSeed">The generated map's seed.</param>
/// <param name="SimSeed">The simulation seed.</param>
/// <param name="Layout">The map generator layout version.</param>
/// <param name="AiTier">The tier of the first AI slot.</param>
/// <param name="PlayerFaction">The local player's faction.</param>
/// <param name="Tick">The simulation tick.</param>
public sealed record DevNoteScene(string Kind, string? MissionId = null, string? Map = null, string? Biome = null, ulong? MapSeed = null,
    ulong? SimSeed = null, int? Layout = null, int? AiTier = null, string? PlayerFaction = null, int? Tick = null);

/// <summary>The middle of the view in map cells and the zoom factor.</summary>
public sealed record DevNoteCamera(double X, double Y, double Zoom);

/// <summary>A cell of the map.</summary>
public sealed record DevNoteCell(int X, int Y);

/// <summary>One selected unit: its rules id, its entity id and the cell it stands in.</summary>
public sealed record DevNoteUnit(string Type, string Id, int X, int Y);

/// <summary>Filled in later by the agent that fixes the note.</summary>
public sealed record DevNoteProcessed(string At, string Summary, string Commit);

/// <summary>What the game knows when the key is pressed: gathered once, so the note describes the frame of the screenshot.</summary>
/// <param name="Screen">Class name of the screen the note window opened over.</param>
/// <param name="Scene">What is played, or null on a screen with no scene.</param>
/// <param name="Camera">The view, or null.</param>
/// <param name="Selection">Up to <see cref="Max"/> selected units.</param>
/// <param name="CursorCell">The cell under the mouse, or null.</param>
public sealed record DevNoteContext(string Screen, DevNoteScene? Scene, DevNoteCamera? Camera, IReadOnlyList<DevNoteUnit> Selection, DevNoteCell? CursorCell)
{
    /// <summary>Most selected units listed.</summary>
    public const int Max = 20;

    /// <summary>A context with only the screen name (a menu).</summary>
    public static DevNoteContext ForScreen(string screen) => new(screen, new DevNoteScene("menu"), null, Array.Empty<DevNoteUnit>(), null);
}

/// <summary>The JSON file of one note. Property order is the file's key order (snake_case names).</summary>
public sealed class DevNoteFile
{
    /// <summary>The file stem (also the PNG's name without extension).</summary>
    public string Id { get; init; } = "";

    /// <summary>Local time, ISO 8601 with the UTC offset.</summary>
    public string Created { get; init; } = "";

    /// <summary>new, processed or needs_owner.</summary>
    public string Status { get; init; } = "new";

    /// <summary>The owner's text.</summary>
    public string Note { get; init; } = "";

    /// <summary>The PNG's file name.</summary>
    public string Screenshot { get; init; } = "";

    /// <summary>Version and git sha of the build.</summary>
    public string Build { get; init; } = "";

    /// <summary>Class name of the screen under the note window.</summary>
    public string Screen { get; init; } = "";

    /// <summary>What was being played.</summary>
    public DevNoteScene? Scene { get; init; }

    /// <summary>The view.</summary>
    public DevNoteCamera? Camera { get; init; }

    /// <summary>Selected units.</summary>
    public IReadOnlyList<DevNoteUnit> Selection { get; init; } = Array.Empty<DevNoteUnit>();

    /// <summary>The cell under the mouse.</summary>
    public DevNoteCell? CursorCell { get; init; }

    /// <summary>Recent error lines of the application log.</summary>
    public IReadOnlyList<string> RecentErrors { get; init; } = Array.Empty<string>();

    /// <summary>Null until the agent has handled the note.</summary>
    public DevNoteProcessed? Processed { get; init; }
}

/// <summary>S66-DEVCHAT: builds and saves a note. The PNG is written through a callback so this is testable without a graphics device.</summary>
public static class DevNoteWriter
{
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    /// <summary>Local time as ISO 8601 with the offset, e.g. <c>2026-12-17T14:25:30-06:00</c>.</summary>
    public static string Iso(DateTimeOffset local) => local.ToString("yyyy-MM-dd'T'HH:mm:sszzz", CultureInfo.InvariantCulture);

    /// <summary>The note file for the given facts.</summary>
    public static DevNoteFile Build(string stem, DateTimeOffset local, string note, string build, DevNoteContext context, IReadOnlyList<string> recentErrors) => new()
    {
        Id = stem,
        Created = Iso(local),
        Status = "new",
        Note = note,
        Screenshot = stem + ".png",
        Build = build,
        Screen = context.Screen,
        Scene = context.Scene,
        Camera = context.Camera,
        Selection = context.Selection,
        CursorCell = context.CursorCell,
        RecentErrors = recentErrors,
        Processed = null,
    };

    /// <summary>The JSON text of a note file (indented, snake_case, key order of <see cref="DevNoteFile"/>).</summary>
    public static string ToJson(DevNoteFile file) => JsonSerializer.Serialize(file, Options) + "\n";

    /// <summary>
    /// Saves a note into <paramref name="folder"/>: first the PNG (<paramref name="writePng"/> gets its path), then the JSON, atomically, so a
    /// JSON file never points at a missing picture. Returns the stem. Throws the usual I/O exceptions.
    /// </summary>
    public static string Save(string folder, DateTimeOffset local, string note, string build, DevNoteContext context, IReadOnlyList<string> recentErrors,
        Action<string> writePng)
    {
        Directory.CreateDirectory(folder);
        string stem = DevNotePaths.FreeStem(folder, local.DateTime);
        writePng(Path.Combine(folder, stem + ".png"));
        AtomicFile.WriteAllText(Path.Combine(folder, stem + ".json"), ToJson(Build(stem, local, note, build, context, recentErrors)));
        return stem;
    }
}
