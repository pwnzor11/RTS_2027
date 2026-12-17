// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Rts.Game.Input;
using Rts.Game.Stats;
using Rts.Game.Ui;

namespace Rts.Game.Screens;

/// <summary>
/// The game-over menu (Restart / Quit to menu), pushed by <see cref="GameScreen"/> when its
/// <see cref="GameScreen.IsGameOver"/> check turns true. Its title says "Victory" or "Defeat" (see <see cref="Headline"/>).
/// </summary>
public sealed class GameOverScreen : IScreen
{
    private readonly GameServices _s;
    private readonly MenuPanel _panel;
    private readonly IReadOnlyList<string> _statsLines;
    private Point _mouse;
    private bool _copied;   // S58: the "Copy result" row says so once it worked

    /// <summary>S66 U-13: the item that restarts with the same settings and a new seed.</summary>
    public const string PlayAgainText = "Play again (same settings, new seed)";

    /// <summary>Creates the screen. <paramref name="restart"/> builds a fresh game screen.</summary>
    /// <param name="services">Shared services.</param>
    /// <param name="restart">Builds a fresh game screen for Restart.</param>
    /// <param name="headline">The title (see <see cref="Headline"/>); "Game over" when null.</param>
    /// <param name="statsLines">M4-08: the final stats table for all players (header first), drawn above the menu; null for none.</param>
    /// <param name="spectator">True after an AI-vs-AI game: the menu offers Save replay, Watch again (same seed) and Menu.</param>
    /// <param name="saveReplay">Called by "Save replay" (spectator menu); null hides nothing, the item then does nothing.</param>
    /// <param name="timeline">M10-17: the match samples; when given the menu gets a Graphs item.</param>
    /// <param name="retry">C-04-04: the co-op host's "Retry" after a lost mission (restarts the same mission for both peers); null = no such item.</param>
    /// <param name="restartable">M9: false after a LAN match, which cannot be restarted or watched again: the menu has no Restart item.</param>
    /// <param name="playAgain">S66 U-13: a fresh game with the same settings and a new seed, next to Restart; null = no such item.</param>
    public GameOverScreen(GameServices services, Func<IScreen> restart, string? headline = null,
        IReadOnlyList<string>? statsLines = null, bool spectator = false, Action? saveReplay = null, MatchTimeline? timeline = null,
        bool restartable = true, Action? retry = null, Func<IScreen>? playAgain = null)
    {
        _s = services;
        Title = headline ?? "Game over";
        _statsLines = statsLines ?? Array.Empty<string>();
        var items = new List<MenuItem>();
        if (timeline is not null) items.Add(new MenuItem(() => "Graphs", () => _s.Screens.Push(GraphsScreen.For(_s, timeline))));
        if (_statsLines.Count > 0)   // S58 U-13: the table as text on the clipboard, to paste into a chat or a note
            items.Add(new MenuItem(() => _copied ? UiText.Get(UiText.ResultCopied) : "Copy result", () => _copied = Rts.Game.Ui.Llm.ClipboardText.Write(ResultText.Build(Title, _statsLines))));
        if (spectator)
        {
            items.Add(new MenuItem(() => "Save replay", () => saveReplay?.Invoke()));
            if (restartable) items.Add(new MenuItem(() => "Watch again", () => GameFlow.Restart(_s, restart)));
            items.Add(new MenuItem(() => "Menu", () => GameFlow.QuitToMenu(_s)));
        }
        else
        {
            if (restartable) items.Add(new MenuItem(() => "Restart", () => GameFlow.Restart(_s, restart)));
            if (restartable && playAgain is not null) items.Add(new MenuItem(() => PlayAgainText, () => GameFlow.Restart(_s, playAgain)));   // S66 U-13
            if (retry is not null) items.Add(new MenuItem(() => Rts.Game.Lan.CoopText.Retry, retry));
            items.Add(new MenuItem(() => "Quit to menu", () => GameFlow.QuitToMenu(_s)));
        }

        _panel = new MenuPanel(Title, items);
    }

    /// <summary>The title shown on the menu.</summary>
    public string Title { get; }

    /// <summary>
    /// "Victory" when the local player's team won, otherwise "Defeat" (the local player lost, or everyone was defeated at once).
    /// </summary>
    /// <param name="localDefeated">True if the local player has been defeated.</param>
    /// <param name="winningTeam">The winning team, or -1 for none.</param>
    /// <param name="localTeam">The local player's team.</param>
    public static string Headline(bool localDefeated, int winningTeam, int localTeam) =>
        !localDefeated && winningTeam >= 0 && winningTeam == localTeam ? "Victory" : "Defeat";

    /// <summary>The title after an AI-vs-AI game: "Team N wins" (N from 1), or "Draw" when no team won.</summary>
    /// <param name="winningTeam">The winning team id, or -1 for none.</param>
    public static string SpectatorHeadline(int winningTeam) => winningTeam >= 0 ? $"Team {winningTeam + 1} wins" : "Draw";

    /// <inheritdoc />
    public bool BlocksUpdateBelow => true;

    /// <inheritdoc />
    public bool BlocksDrawBelow => false;

    /// <inheritdoc />
    public void Enter()
    {
    }

    /// <inheritdoc />
    public void Exit()
    {
    }

    /// <inheritdoc />
    public void Update(InputFrame input, GameTime t)
    {
        _mouse = input.MousePosition;
        if (input.ConsumePressed(Keys.Escape))
        {
            // U-04: Esc asks first, as Pause > Quit to menu does (a stray Esc must not drop the player out of the result screen)
            _s.Screens.Push(new ConfirmScreen(_s, ConfirmScreen.QuitTitle, ConfirmScreen.QuitText, ConfirmScreen.QuitYes, () => GameFlow.QuitToMenu(_s)));
            return;
        }

        _panel.Update(input, _s.Viewport, _s.UiScale);
        input.ConsumeKeyboard();
        input.ConsumeMouse();
    }

    /// <inheritdoc />
    public void Draw(SpriteBatch sb)
    {
        Backdrop.FillDim(sb, _s);
        _panel.Draw(sb, _s.Pixel, _s.Viewport, _s.UiScale, _mouse);
        if (_statsLines.Count > 0)
        {
            var scale = _s.UiScale;
            int width = _statsLines.Max(line => BitmapFont.Measure(line, scale)) + 16;
            Hud.Panel(sb, _s.Pixel, new Point(Math.Max(0, (_s.Viewport.Width - width) / 2), 16), _statsLines, scale);
        }
    }
}
