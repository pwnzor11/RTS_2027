// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Rts.Game.DevNotes;

/// <summary>
/// S66-DEVCHAT: the game frame grabbed when the key was pressed, kept in memory (the PNG is written only on Send), plus the small copy
/// the window shows. The pixel work is plain arrays, so it is testable without a graphics device; only <see cref="Grab"/> and
/// <see cref="WritePng"/> touch one.
/// </summary>
public sealed class DevNoteCapture : IDisposable
{
    /// <summary>Width of the thumbnail in pixels.</summary>
    public const int ThumbWidth = 256;

    private Texture2D? _thumbTexture;

    /// <summary>Creates a capture of <paramref name="width"/> x <paramref name="height"/> opaque pixels.</summary>
    public DevNoteCapture(int width, int height, Color[] pixels)
    {
        Width = width;
        Height = height;
        Pixels = pixels;
    }

    /// <summary>Width in pixels.</summary>
    public int Width { get; }

    /// <summary>Height in pixels.</summary>
    public int Height { get; }

    /// <summary>The frame, row by row.</summary>
    public Color[] Pixels { get; }

    /// <summary>Reads the back buffer, which must hold the finished frame (call at the end of Draw, before the window is pushed). Null when it cannot be read.</summary>
    public static DevNoteCapture? Grab(GraphicsDevice device)
    {
        try
        {
            int w = device.PresentationParameters.BackBufferWidth, h = device.PresentationParameters.BackBufferHeight;
            var data = new Color[w * h];
            device.GetBackBufferData(data);
            for (int i = 0; i < data.Length; i++) data[i].A = 255;
            return new DevNoteCapture(w, h, data);
        }
        catch (Exception e) when (e is InvalidOperationException or NotSupportedException or ArgumentException)
        {
            AppLog.Line("dev note: screenshot failed: " + e.Message);
            return null;
        }
    }

    /// <summary>The frame shrunk to <paramref name="targetWidth"/> pixels wide (box average), keeping the proportions.</summary>
    public static (int Width, int Height, Color[] Pixels) Downscale(Color[] src, int width, int height, int targetWidth)
    {
        int tw = Math.Max(1, Math.Min(targetWidth, width));
        int th = Math.Max(1, (int)((long)height * tw / Math.Max(1, width)));
        var dst = new Color[tw * th];
        for (int y = 0; y < th; y++)
        {
            int y0 = (int)((long)y * height / th), y1 = Math.Max(y0 + 1, (int)((long)(y + 1) * height / th));
            for (int x = 0; x < tw; x++)
            {
                int x0 = (int)((long)x * width / tw), x1 = Math.Max(x0 + 1, (int)((long)(x + 1) * width / tw));
                long r = 0, g = 0, b = 0;
                int n = 0;
                for (int yy = y0; yy < y1; yy++)
                    for (int xx = x0; xx < x1; xx++)
                    {
                        Color c = src[yy * width + xx];
                        r += c.R; g += c.G; b += c.B; n++;
                    }

                dst[y * tw + x] = new Color((int)(r / n), (int)(g / n), (int)(b / n), 255);
            }
        }

        return (tw, th, dst);
    }

    /// <summary>The thumbnail as a texture (made on first use, freed by <see cref="Dispose"/>).</summary>
    public Texture2D ThumbnailTexture(GraphicsDevice device)
    {
        if (_thumbTexture is not null) return _thumbTexture;
        (int w, int h, Color[] data) = Downscale(Pixels, Width, Height, ThumbWidth);
        _thumbTexture = new Texture2D(device, w, h);
        _thumbTexture.SetData(data);
        return _thumbTexture;
    }

    /// <summary>Writes the frame as a PNG to <paramref name="path"/>.</summary>
    public void WritePng(GraphicsDevice device, string path)
    {
        using var texture = new Texture2D(device, Width, Height);
        texture.SetData(Pixels);
        using FileStream stream = File.Create(path);
        texture.SaveAsPng(stream, Width, Height);
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _thumbTexture?.Dispose();
        _thumbTexture = null;
    }
}
