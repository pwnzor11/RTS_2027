// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Rts.Game.Input;
using Rts.Game.Render;
using Rts.Game.Screens;
using Rts.Game.Ui;
using Rts.Game.Ui.Fonts;
using Rts.Data;

namespace Rts.Game.DevNotes;

/// <summary>
/// S66-DEVCHAT: the small note window (Debug builds only): a thumbnail of the frame grabbed when the key was pressed, a text field, Send and
/// Cancel. It sits on the screen stack with <see cref="BlocksUpdateBelow"/> set, so the game below is paused (in a LAN match the host
/// wraps it in a <c>LanCover</c> instead and the match keeps running) and takes every key and click itself (<see cref="DevNoteController"/>).
/// </summary>
public sealed class DevNoteScreen : IScreen
{
    private static readonly Color PanelColour = new(0x1A, 0x1D, 0x16);
    private static readonly Color BorderColour = new(0xD8, 0xC8, 0x8A);
    private static readonly Color TextColour = new(0xE6, 0xE6, 0xDC);
    private static readonly Color HintColour = new(0x9A, 0x9A, 0x8C);
    private static readonly Color FieldColour = new(0x0E, 0x10, 0x0C);
    private static readonly Color ButtonColour = new(0x35, 0x3C, 0x2A);
    private static readonly Color ButtonHot = new(0x55, 0x60, 0x40);
    private static readonly Color ErrorColour = new(0xE0, 0x70, 0x60);

    private readonly GameServices _s;
    private readonly DevNoteCapture _capture;
    private readonly DevNoteContext _context;
    private readonly Action<string> _notify;
    private readonly DevNoteController _controller = new();
    private Point _mouse;
    private int _frames;
    private string _error = "";

    /// <summary>Creates the window over a captured frame; <paramref name="notify"/> gets a one-line result ("saved ...") after Send.</summary>
    public DevNoteScreen(GameServices services, DevNoteCapture capture, DevNoteContext context, Action<string> notify)
    {
        _s = services;
        _capture = capture;
        _context = context;
        _notify = notify;
    }

    /// <inheritdoc />
    public bool BlocksUpdateBelow => true;

    /// <inheritdoc />
    public bool BlocksDrawBelow => false;

    /// <inheritdoc />
    public void Enter()
    {
    }

    /// <inheritdoc />
    public void Exit() => _capture.Dispose();

    /// <inheritdoc />
    public void Update(InputFrame input, GameTime t)
    {
        _mouse = input.MousePosition;
        _frames++;
        Layout(out _, out _, out _, out Rectangle send, out Rectangle cancel);
        switch (_controller.Step(input, send, cancel))
        {
            case DevNoteAction.Cancel:
                _s.Screens.Pop();
                break;
            case DevNoteAction.Send:
                Send();
                break;
        }
    }

    /// <inheritdoc />
    public void Draw(SpriteBatch sb)
    {
        UiUnit u = _s.UiScale;
        Layout(out Rectangle panel, out Rectangle thumb, out Rectangle field, out Rectangle send, out Rectangle cancel);
        sb.Draw(_s.Pixel, new Rectangle(0, 0, _s.Viewport.Width, _s.Viewport.Height), new Color(0, 0, 0, 110));
        Shapes.Fill(sb, _s.Pixel, panel, PanelColour);
        Shapes.Outline(sb, _s.Pixel, panel, BorderColour, Math.Max(1, u / 2));
        int pad = 5 * u;
        int line = Line(u);
        BitmapFont.Draw(sb, _s.Pixel, "Developer note (Debug build)", new Vector2(panel.X + pad, panel.Y + pad), BorderColour, u, FontWeight.Bold);

        sb.Draw(_capture.ThumbnailTexture(_s.Graphics), thumb, Color.White);
        Shapes.Outline(sb, _s.Pixel, thumb, HintColour, 1);
        BitmapFont.Draw(sb, _s.Pixel, "The screenshot is saved with your note.", new Vector2(thumb.X, thumb.Bottom + u), HintColour, u);

        Shapes.Fill(sb, _s.Pixel, field, FieldColour);
        Shapes.Outline(sb, _s.Pixel, field, HintColour, 1);
        int textPad = 3 * u;
        IReadOnlyList<string> lines = _controller.Note.Wrap(field.Width - 2 * textPad - 4 * u, s => BitmapFont.Measure(s, u));
        int rows = Math.Max(1, (field.Height - 2 * textPad) / line);
        int first = Math.Max(0, lines.Count - rows);
        for (int i = first; i < lines.Count; i++)
        {
            string shown = lines[i] + (i == lines.Count - 1 && _frames / 30 % 2 == 0 ? "_" : "");
            BitmapFont.Draw(sb, _s.Pixel, shown, new Vector2(field.X + textPad, field.Y + textPad + (i - first) * line), TextColour, u);
        }

        string count = _controller.Note.Length + "/" + DevNoteText.MaxChars;
        BitmapFont.Draw(sb, _s.Pixel, count, new Vector2(field.Right - BitmapFont.Measure(count, u) - textPad, field.Bottom + u), HintColour, u);
        BitmapFont.Draw(sb, _s.Pixel, _error.Length > 0 ? _error : "Type what is wrong. Enter sends, Esc cancels.",
            new Vector2(field.X, field.Bottom + u), _error.Length > 0 ? ErrorColour : HintColour, u);
        DrawButton(sb, send, "Send", u);
        DrawButton(sb, cancel, "Cancel", u);
    }

    private void DrawButton(SpriteBatch sb, Rectangle area, string label, UiUnit u)
    {
        Shapes.Fill(sb, _s.Pixel, area, area.Contains(_mouse) ? ButtonHot : ButtonColour);
        Shapes.Outline(sb, _s.Pixel, area, BorderColour, 1);
        int w = BitmapFont.Measure(label, u);
        BitmapFont.Draw(sb, _s.Pixel, label, new Vector2(area.X + (area.Width - w) / 2, area.Y + (area.Height - BitmapFont.LineHeight(u, FontWeight.Regular)) / 2), TextColour, u);
    }

    private static int Line(UiUnit u) => BitmapFont.LineHeight(u, FontWeight.Regular) + u;

    // The window: a title row, the thumbnail (left) and the text field (right of it), a hint row and the two buttons.
    private void Layout(out Rectangle panel, out Rectangle thumb, out Rectangle field, out Rectangle send, out Rectangle cancel)
    {
        UiUnit u = _s.UiScale;
        Viewport vp = _s.Viewport;
        int pad = 5 * u, line = Line(u);
        int width = Math.Min(vp.Width - 2 * pad, 260 * u);
        int thumbW = Math.Min(width / 3, 80 * u);
        int thumbH = Math.Max(1, (int)((long)thumbW * _capture.Height / Math.Max(1, _capture.Width)));
        int fieldH = Math.Max(thumbH, 6 * line + 6 * u);
        int buttonH = line + 4 * u, buttonW = Math.Min(60 * u, width / 3);
        int height = pad + line + pad + fieldH + line + pad + buttonH + pad;
        panel = new Rectangle((vp.Width - width) / 2, (vp.Height - height) / 2, width, height);
        int top = panel.Y + pad + line + pad;
        thumb = new Rectangle(panel.X + pad, top, thumbW, thumbH);
        field = new Rectangle(thumb.Right + pad, top, panel.Right - pad - thumb.Right - pad, fieldH);
        int buttonsY = panel.Bottom - pad - buttonH;
        send = new Rectangle(panel.Right - pad - buttonW, buttonsY, buttonW, buttonH);
        cancel = new Rectangle(send.X - pad - buttonW, buttonsY, buttonW, buttonH);
    }

    // Saves the PNG and the JSON; a failure is shown in the window (it stays open, the note is not lost).
    private void Send()
    {
        try
        {
            string stem = DevNoteWriter.Save(DevNotePaths.DefaultFolder, DateTimeOffset.Now, _controller.Note.Value, BuildInfo.Version, _context,
                DevNoteLogTail.Read(AppLog.Shared.Path), path => _capture.WritePng(_s.Graphics, path));
            _s.Screens.Pop();
            _notify("dev note saved: " + stem);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or InvalidOperationException or NotSupportedException)
        {
            AppLog.Line("dev note failed: " + e.Message);
            _error = "Could not save: " + e.Message;
        }
    }
}
