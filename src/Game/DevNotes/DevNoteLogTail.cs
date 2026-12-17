// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
namespace Rts.Game.DevNotes;

/// <summary>S66-DEVCHAT: picks the recent error lines out of the end of the application log for a note. Never throws.</summary>
public static class DevNoteLogTail
{
    /// <summary>How many lines from the end of the log are looked at.</summary>
    public const int TailLines = 200;

    /// <summary>Most error lines kept.</summary>
    public const int MaxKept = 20;

    private static readonly string[] Needles = { "error", "exception", "failed", "fail" };

    /// <summary>True when <paramref name="line"/> mentions an error, an exception or a failure (any case).</summary>
    public static bool IsErrorLine(string line)
    {
        foreach (string needle in Needles)
            if (line.Contains(needle, StringComparison.OrdinalIgnoreCase)) return true;
        return false;
    }

    /// <summary>The last <see cref="MaxKept"/> error lines of the last <see cref="TailLines"/> of <paramref name="lines"/>, oldest first.</summary>
    public static IReadOnlyList<string> Filter(IReadOnlyList<string> lines)
    {
        int from = Math.Max(0, lines.Count - TailLines);
        var kept = new List<string>();
        for (int i = from; i < lines.Count; i++)
            if (IsErrorLine(lines[i])) kept.Add(lines[i].Length > 400 ? lines[i][..400] : lines[i]);
        return kept.Count > MaxKept ? kept.GetRange(kept.Count - MaxKept, MaxKept) : kept;
    }

    /// <summary>Reads the end of the log file and filters it; an empty list when the file is missing or unreadable.</summary>
    public static IReadOnlyList<string> Read(string path)
    {
        try
        {
            if (!File.Exists(path)) return Array.Empty<string>();
            var window = new Queue<string>();
            using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            using var reader = new StreamReader(stream);
            while (reader.ReadLine() is { } line)
            {
                window.Enqueue(line);
                if (window.Count > TailLines) window.Dequeue();
            }

            return Filter(window.ToList());
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or System.Security.SecurityException)
        {
            return Array.Empty<string>();
        }
    }
}
