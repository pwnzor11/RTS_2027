// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using System.Text;

namespace Rts.Game.DevNotes;

/// <summary>
/// S66-DEVCHAT: the text of the note being typed. Pure (no drawing, no input device): the window feeds it the typed characters and
/// Backspace, and asks for the wrapped lines to draw. Printable characters only, at most <see cref="MaxChars"/>.
/// </summary>
public sealed class DevNoteText
{
    /// <summary>The longest note in characters.</summary>
    public const int MaxChars = 500;

    private readonly StringBuilder _text = new();

    /// <summary>The note so far.</summary>
    public string Value => _text.ToString();

    /// <summary>Number of characters so far.</summary>
    public int Length => _text.Length;

    /// <summary>
    /// Adds the typed characters. Control characters (Enter, Tab, Escape, Backspace as a character) are ignored, and anything past
    /// <see cref="MaxChars"/> is dropped. Returns the number of characters kept.
    /// </summary>
    public int Append(IEnumerable<char> typed)
    {
        int kept = 0;
        foreach (char c in typed)
        {
            if (_text.Length >= MaxChars) break;
            if (char.IsControl(c) || char.IsSurrogate(c)) continue;
            _text.Append(c);
            kept++;
        }

        return kept;
    }

    /// <summary>Deletes the last character. Returns false when the note was empty.</summary>
    public bool Backspace()
    {
        if (_text.Length == 0) return false;
        _text.Length--;
        return true;
    }

    /// <summary>
    /// The note broken into lines no wider than <paramref name="maxWidth"/> as <paramref name="measure"/> reports: at spaces, and inside a
    /// word that is wider than a line by itself. Always at least one (possibly empty) line, so the cursor has a place to sit.
    /// </summary>
    public IReadOnlyList<string> Wrap(int maxWidth, Func<string, int> measure)
    {
        var lines = new List<string>();
        var line = new StringBuilder();
        foreach (string word in _text.ToString().Split(' '))
        {
            string trial = line.Length == 0 ? word : line + " " + word;
            if (measure(trial) <= maxWidth)
            {
                line.Clear().Append(trial);
                continue;
            }

            if (line.Length > 0) lines.Add(line.ToString());
            line.Clear();
            foreach (char c in word)   // a word wider than the line: hard break
            {
                if (line.Length > 0 && measure(line.ToString() + c) > maxWidth)
                {
                    lines.Add(line.ToString());
                    line.Clear();
                }

                line.Append(c);
            }
        }

        lines.Add(line.ToString());
        return lines;
    }
}
