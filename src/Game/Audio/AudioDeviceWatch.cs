// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
namespace Rts.Game.Audio;

/// <summary>
/// U-13 (S66) audio device notice. When the game starts without a sound device the main menu shows one plain line, and this class
/// retries opening the device when the window regains focus or every <see cref="RetrySeconds"/> of real time while a menu is up.
/// The line goes away once a retry works. Pure: the device probe is passed in, so tests can drive it with a fake.
/// </summary>
public sealed class AudioDeviceWatch
{
    /// <summary>Seconds of real time between retries while on a menu.</summary>
    public const float RetrySeconds = 30f;

    /// <summary>The one line the main menu shows while there is no sound device.</summary>
    public const string NoticeText = "No sound device found: the game is running without sound.";

    private readonly Func<bool> _tryOpen;
    private float _sinceTry;

    /// <summary>Creates the watch. <paramref name="missing"/> is true when the game started without a device; <paramref name="tryOpen"/> returns true when the device opens.</summary>
    public AudioDeviceWatch(bool missing, Func<bool> tryOpen)
    {
        _tryOpen = tryOpen;
        Missing = missing;
    }

    /// <summary>True while the game has no sound device (the notice is shown).</summary>
    public bool Missing { get; private set; }

    /// <summary>Adds real time. While on a menu and the device is missing, a retry runs every <see cref="RetrySeconds"/>.</summary>
    /// <param name="dt">Real seconds since the last call.</param>
    /// <param name="onMenu">True when no game screen is on the stack.</param>
    public void Update(float dt, bool onMenu)
    {
        if (!Missing) return;
        _sinceTry += dt;
        if (onMenu && _sinceTry >= RetrySeconds) TryNow();
    }

    /// <summary>The window regained focus: retry at once if the device is still missing.</summary>
    public void FocusRegained()
    {
        if (Missing) TryNow();
    }

    private void TryNow()
    {
        _sinceTry = 0f;
        if (_tryOpen()) Missing = false;
    }
}
