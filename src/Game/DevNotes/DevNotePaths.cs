// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
namespace Rts.Game.DevNotes;

/// <summary>S66-DEVCHAT: where the notes go and what the files are called.</summary>
public static class DevNotePaths
{
    /// <summary>The solution file that marks the repository root.</summary>
    public const string RootMarker = "RTS_2027.slnx";

    /// <summary>The folder name inside the repository.</summary>
    public const string FolderName = ".devnotes";

    /// <summary>The folder name used under the user's data folder when no repository is found.</summary>
    public const string FallbackFolderName = "devnotes";

    /// <summary>The first folder at or above <paramref name="start"/> that holds <see cref="RootMarker"/>, or null.</summary>
    public static string? FindRepoRoot(string start)
    {
        try
        {
            for (DirectoryInfo? dir = new DirectoryInfo(start); dir is not null; dir = dir.Parent)
                if (File.Exists(Path.Combine(dir.FullName, RootMarker))) return dir.FullName;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            // an unreadable start folder: no repository
        }

        return null;
    }

    /// <summary>The notes folder for a build running from <paramref name="baseDirectory"/>: <c>.devnotes</c> in the repository, else <c>devnotes</c> under <paramref name="fallbackRoot"/>.</summary>
    public static string NotesFolder(string baseDirectory, string fallbackRoot) =>
        FindRepoRoot(baseDirectory) is { } root ? Path.Combine(root, FolderName) : Path.Combine(fallbackRoot, FallbackFolderName);

    /// <summary>The notes folder of this running build.</summary>
    public static string DefaultFolder => NotesFolder(AppContext.BaseDirectory, Rts.Game.UserDirs.Root);

    /// <summary>The file stem for a note taken at <paramref name="local"/>: <c>20261217_142530</c>.</summary>
    public static string Stem(DateTime local) => FormattableString.Invariant($"{local:yyyyMMdd_HHmmss}");

    /// <summary>
    /// A stem for a note taken at <paramref name="local"/> whose PNG and JSON do not exist in <paramref name="folder"/> yet (a second note in the
    /// same second gets <c>_2</c>, <c>_3</c> ...).
    /// </summary>
    public static string FreeStem(string folder, DateTime local)
    {
        string stem = Stem(local);
        string candidate = stem;
        for (int n = 2; Taken(folder, candidate) && n < 1000; n++) candidate = stem + FormattableString.Invariant($"_{n}");
        return candidate;
    }

    private static bool Taken(string folder, string stem) =>
        File.Exists(Path.Combine(folder, stem + ".png")) || File.Exists(Path.Combine(folder, stem + ".json"));
}
