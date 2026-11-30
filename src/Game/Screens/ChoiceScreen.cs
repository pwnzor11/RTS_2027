// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Rts.Game.Campaign;
using Rts.Game.Input;
using Rts.Game.Ui;

namespace Rts.Game.Screens;

/// <summary>C-03: the choice view of a campaign slot: the prompt, then one button per option; picking one opens that mission's normal briefing.</summary>
public sealed class ChoiceScreen : IScreen
{
    private const int WrapChars = 56;

    private readonly GameServices _s;
    private readonly CampaignService _svc;
    private readonly string _faction;
    private readonly ChoiceModel _model;
    private readonly Func<string, BriefingScreen> _openBriefing;
    private readonly MenuPanel _panel;
    private Point _mouse;

    /// <summary>Creates the screen.</summary>
    /// <param name="services">Game services.</param>
    /// <param name="campaign">The campaign service.</param>
    /// <param name="faction">Campaign faction.</param>
    /// <param name="model">The choice view model.</param>
    /// <param name="openBriefing">Builds the briefing of a picked mission id.</param>
    public ChoiceScreen(GameServices services, CampaignService campaign, string faction, ChoiceModel model, Func<string, BriefingScreen> openBriefing)
    {
        _s = services;
        _svc = campaign;
        _faction = faction;
        _model = model;
        _openBriefing = openBriefing;
        var items = new List<MenuItem>();
        foreach (string line in model.PromptLines(WrapChars)) items.Add(new MenuItem(() => line) { Info = true });
        foreach (ChoiceOption option in model.Options)
        {
            ChoiceOption o = option;
            items.Add(new MenuItem(() => o.Text, o.CanStart ? () => _s.Screens.Push(_openBriefing(o.Id)) : null));
        }

        items.Add(new MenuItem(() => "Back", () => _s.Screens.Pop()));
        _panel = new MenuPanel(model.Open ? "Choose your orders" : "Your orders", items);
    }

    /// <summary>The model the screen shows.</summary>
    public ChoiceModel Model => _model;

    /// <inheritdoc />
    public bool BlocksUpdateBelow => true;

    /// <inheritdoc />
    public bool BlocksDrawBelow => true;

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
        if (input.ConsumePressed(Keys.Escape)) { _s.Screens.Pop(); return; }
        _panel.Update(input, _s.Viewport, _s.UiScale);
    }

    /// <inheritdoc />
    public void Draw(SpriteBatch sb)
    {
        Backdrop.FillOpaque(sb, _s);
        _panel.Draw(sb, _s.Pixel, _s.Viewport, _s.UiScale, _mouse);
    }
}
