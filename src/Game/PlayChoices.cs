// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
namespace Rts.Game;

/// <summary>
/// S56 U-13: the few-step choices of the Settings > Play options rows (edge-scroll band, double-click speed, hover delay): the allowed values,
/// snapping a saved value to the nearest one, stepping with wrap-around, and the row texts. Pure.
/// </summary>
public static class PlayChoices
{
    /// <summary>Edge-scroll band widths in pixels: narrow, normal (today), wide.</summary>
    public static readonly IReadOnlyList<int> EdgeBands = new[] { 6, 12, 24 };

    /// <summary>The allowed value nearest to <paramref name="value"/>.</summary>
    public static int Snap(IReadOnlyList<int> choices, int value)
    {
        int best = choices[0];
        foreach (int c in choices) if (Math.Abs(c - value) < Math.Abs(best - value)) best = c;
        return best;
    }

    /// <summary>The allowed value <paramref name="direction"/> places on from <paramref name="value"/>, wrapping round the list.</summary>
    public static int Step(IReadOnlyList<int> choices, int value, int direction)
    {
        int at = 0;
        int snapped = Snap(choices, value);
        for (int i = 0; i < choices.Count; i++) if (choices[i] == snapped) at = i;
        int n = choices.Count;
        return choices[((at + direction) % n + n) % n];
    }

    /// <summary>The edge-scroll band snapped to a choice.</summary>
    public static int SnapEdgeBand(int px) => Snap(EdgeBands, px);

    /// <summary>"Narrow (6 px)", "Normal (12 px)" or "Wide (24 px)".</summary>
    public static string EdgeBandText(int px) => SnapEdgeBand(px) switch
    {
        6 => "Narrow (6 px)",
        24 => "Wide (24 px)",
        _ => "Normal (12 px)",
    };

    /// <summary>Double-click windows in milliseconds: fast, normal (today, 350) and slow.</summary>
    public static readonly IReadOnlyList<int> DoubleClickMs = new[] { 250, 350, 500 };

    /// <summary>The double-click window snapped to a choice.</summary>
    public static int SnapDoubleClick(int ms) => Snap(DoubleClickMs, ms);

    /// <summary>"Fast (250 ms)", "Normal (350 ms)" or "Slow (500 ms)".</summary>
    public static string DoubleClickText(int ms) => SnapDoubleClick(ms) switch
    {
        250 => "Fast (250 ms)",
        500 => "Slow (500 ms)",
        _ => "Normal (350 ms)",
    };

    /// <summary>Hover info delays in milliseconds: 0 = off, fast, normal (today, 500) and slow.</summary>
    public static readonly IReadOnlyList<int> HoverDelays = new[] { 0, 250, 500, 1000 };

    /// <summary>The hover delay snapped to a choice.</summary>
    public static int SnapHoverDelay(int ms) => Snap(HoverDelays, ms);

    /// <summary>"Off", "Fast (0.25 s)", "Normal (0.5 s)" or "Slow (1 s)".</summary>
    public static string HoverDelayText(int ms) => SnapHoverDelay(ms) switch
    {
        0 => "Off",
        250 => "Fast (0.25 s)",
        1000 => "Slow (1 s)",
        _ => "Normal (0.5 s)",
    };

    /// <summary>S57: frame rate limits in frames a second: 30, 60 (today) and 120.</summary>
    public static readonly IReadOnlyList<int> FrameRates = new[] { 30, 60, 120 };

    /// <summary>The frame rate limit snapped to a choice.</summary>
    public static int SnapFrameRate(int fps) => Snap(FrameRates, fps);

    /// <summary>"30 a second", "60 a second" (normal) or "120 a second".</summary>
    public static string FrameRateText(int fps) => SnapFrameRate(fps) switch
    {
        30 => "30 a second",
        120 => "120 a second",
        _ => "60 a second",
    };

    /// <summary>The time between frames, in 100-nanosecond ticks, for a frame rate limit (60 gives the 166 667 the game always used).</summary>
    public static long FrameTicks(int fps) => (long)Math.Round(10_000_000.0 / SnapFrameRate(fps));

    /// <summary>S57: how long alert lines stay, in percent of normal: short, normal (today) and long.</summary>
    public static readonly IReadOnlyList<int> AlertTimes = new[] { 67, 100, 200 };

    /// <summary>The alert time snapped to a choice.</summary>
    public static int SnapAlertTime(int percent) => Snap(AlertTimes, percent);

    /// <summary>"Short (3 s)", "Normal (4.5 s)" or "Long (9 s)".</summary>
    public static string AlertTimeText(int percent) => SnapAlertTime(percent) switch
    {
        67 => "Short (3 s)",
        200 => "Long (9 s)",
        _ => "Normal (4.5 s)",
    };

    /// <summary>S57: bank reminder levels in credits: 0 = off, then 2000, 5000 and 10000.</summary>
    public static readonly IReadOnlyList<int> BankReminders = new[] { 0, 2000, 5000, 10000 };

    /// <summary>The bank reminder level snapped to a choice.</summary>
    public static int SnapBankReminder(int credits) => Snap(BankReminders, credits);

    /// <summary>"Off", "2000 credits", "5000 credits" or "10000 credits".</summary>
    public static string BankReminderText(int credits) => SnapBankReminder(credits) switch
    {
        0 => "Off",
        2000 => "2000 credits",
        10000 => "10000 credits",
        _ => "5000 credits",
    };

    /// <summary>S57: camera glide speed in percent of normal: slow, normal (today) and fast.</summary>
    public static readonly IReadOnlyList<int> GlideSpeeds = new[] { 50, 100, 200 };

    /// <summary>The glide speed snapped to a choice.</summary>
    public static int SnapGlideSpeed(int percent) => Snap(GlideSpeeds, percent);

    /// <summary>"Slow", "Normal" or "Fast".</summary>
    public static string GlideSpeedText(int percent) => SnapGlideSpeed(percent) switch
    {
        50 => "Slow",
        200 => "Fast",
        _ => "Normal",
    };

    /// <summary>S57: sidebar tooltip delays in milliseconds: 0 = instant (today), short, long, and -1 = off.</summary>
    public static readonly IReadOnlyList<int> TipDelays = new[] { 0, 400, 800, -1 };

    /// <summary>The tooltip delay snapped to a choice.</summary>
    public static int SnapTipDelay(int ms) => Snap(TipDelays, ms);

    /// <summary>"Instant", "Short (0.4 s)", "Long (0.8 s)" or "Off".</summary>
    public static string TipDelayText(int ms) => SnapTipDelay(ms) switch
    {
        400 => "Short (0.4 s)",
        800 => "Long (0.8 s)",
        -1 => "Off",
        _ => "Instant",
    };
    /// <summary>S58: how much faster Shift makes the view scroll: 1 (no change), 2 (today), 3 and 4.</summary>
    public static readonly IReadOnlyList<int> ShiftScrolls = new[] { 1, 2, 3, 4 };

    /// <summary>The Shift scroll multiplier snapped to a choice.</summary>
    public static int SnapShiftScroll(int times) => Snap(ShiftScrolls, times);

    /// <summary>"Off (x1)", "x2 (normal)", "x3" or "x4".</summary>
    public static string ShiftScrollText(int times) => SnapShiftScroll(times) switch
    {
        1 => "Off (x1)",
        3 => "x3",
        4 => "x4",
        _ => "x2 (normal)",
    };

    /// <summary>S58: how long the mouse must rest at the window edge before the view scrolls, in milliseconds: 0 (today), 200 and 500.</summary>
    public static readonly IReadOnlyList<int> EdgeDelays = new[] { 0, 200, 500 };

    /// <summary>The edge scroll delay snapped to a choice.</summary>
    public static int SnapEdgeDelay(int ms) => Snap(EdgeDelays, ms);

    /// <summary>"None", "Short (0.2 s)" or "Long (0.5 s)".</summary>
    public static string EdgeDelayText(int ms) => SnapEdgeDelay(ms) switch
    {
        200 => "Short (0.2 s)",
        500 => "Long (0.5 s)",
        _ => "None",
    };

    /// <summary>S58: most alert lines on screen at once: 2, 4 (today) and 6.</summary>
    public static readonly IReadOnlyList<int> AlertLineCounts = new[] { 2, 4, 6 };

    /// <summary>The alert line count snapped to a choice.</summary>
    public static int SnapAlertLines(int lines) => Snap(AlertLineCounts, lines);

    /// <summary>"2 lines", "4 lines (normal)" or "6 lines".</summary>
    public static string AlertLinesText(int lines) => SnapAlertLines(lines) switch
    {
        2 => "2 lines",
        6 => "6 lines",
        _ => "4 lines (normal)",
    };
}
