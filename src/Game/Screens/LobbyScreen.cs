// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Rts.Data;
using Rts.Game.Input;
using Rts.Game.Lan;
using Rts.Game.Lan.Lobby;
using Rts.Game.Render;
using Rts.Game.Sprites;
using Rts.Game.Ui;
using Rts.Net;
using Rts.Net.Discovery;
using Rts.Sim.Rules;

namespace Rts.Game.Screens;

/// <summary>
/// The LAN lobby (M9-05, M9-06). Host view: every slot (open, closed, AI tier, faction, colour, team, options), kick, the map with a preview,
/// the command delay, chat, and Start once every player is ready. Guest view: the lobby as the host set it, with the guest's own faction,
/// colour and team, Ready, chat and Leave. The host answers LAN probes while the lobby is open. Start replaces this screen with the match
/// from <see cref="LanMatch.CreateScreen"/>.
/// </summary>
public sealed class LobbyScreen : IScreen
{
    private const ulong MaxSeed = 999_999_999;

    private readonly GameServices _s;
    private readonly LobbyHost? _host;
    private readonly LobbyClient? _client;
    private readonly DiscoveryResponder? _responder;
    private readonly int _gamePort;
    private readonly string[] _tiers;
    private readonly IReadOnlyList<MapEntry> _maps;
    private readonly MapPreviewView _previewView = new();
    private MenuPanel _panel;
    private Point _mouse;
    private int _mapIndex;
    private Biome _biome = Biome.RustBelt;
    private MapSize _size = MapSize.Small;
    private ulong _seed = 1;
    private bool _stamps;   // M12-13b: the host's "Map features" choice; it travels in the lobby blob with the other generator parameters
    private string _chat = "";
    private string _status = "";
    private int _shownRevision = -1;
    private int _seedRow = -1, _chatRow = -1;
    private bool _handedOver;
    private bool _startFailed;   // M9-14: a failed start is tried once; the lobby is left with a notice
    private MapChoice? _previewFor;
    private MapPreviewImage? _preview;

    /// <summary>Opens the host view over a lobby that is already listening. The screen owns <paramref name="responder"/> (may be null).</summary>
    public LobbyScreen(GameServices services, LobbyHost host, DiscoveryResponder? responder, int gamePort)
    {
        _s = services;
        _host = host;
        _responder = responder;
        _gamePort = gamePort;
        host.CoopContext ??= new CoopHostContext(CampaignFlow.DataDir(services), CoopFlow.Service(services));   // C-04-03: the host's own co-op files
        _tiers = LobbyText.TierNames(services.RulesDir);
        _maps = MapPicker.List(services.RulesDir);
        _panel = BuildPanel();
    }

    /// <summary>Opens the guest view over a connecting client.</summary>
    public LobbyScreen(GameServices services, LobbyClient client)
    {
        _s = services;
        _client = client;
        _tiers = LobbyText.TierNames(services.RulesDir);
        _maps = Array.Empty<MapEntry>();
        _panel = BuildPanel();
    }

    /// <summary>Builds the match screen from the setup (the game uses <see cref="LanMatch.CreateScreen"/>; tests replace it).</summary>
    public Func<GameServices, LanMatchSetup, IScreen> MatchFactory { get; init; } = LanMatch.CreateScreen;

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
        _previewView.Dispose();
        _responder?.Dispose();
        if (_handedOver) return;   // the match owns the transport now
        _client?.Leave();
        _client?.Transport.Dispose();
        _host?.Transport.Dispose();
    }

    // the shared network clock: the match polls the same transport on it after the handover (M9-14)
    private long NowMicros => _s.NetMicros();

    private LobbyData? Data => _host?.Data ?? _client?.Data;

    /// <inheritdoc />
    public void Update(InputFrame input, GameTime t)
    {
        _mouse = input.MousePosition;
        long now = NowMicros;
        if (_host is not null)
        {
            _host.Poll(now);
            if (_responder is not null) { _responder.Info = _host.Announcement(_gamePort); _responder.Poll(); }
        }
        else if (_client is not null)
        {
            _client.Poll(now);
            if (!CheckClient()) return;
        }

        int revision = _host?.Revision ?? _client!.Revision;
        if (revision != _shownRevision) { _shownRevision = revision; Rebuild(); }

        if (input.ConsumePressed(Keys.Escape)) { Leave(); return; }
        if (_panel.Selected == _seedRow) TypeSeed(input);
        else if (_panel.Selected == _chatRow) TypeChat(input);
        _panel.Update(input, _s.Viewport, _s.UiScale);
    }

    // false when the screen has left the stack
    private bool CheckClient()
    {
        switch (_client!.State)
        {
            case LobbyClientState.Rejected:
                _s.Screens.Replace(new NoticeScreen(_s, "Cannot join", _client.Reason));
                return false;
            case LobbyClientState.Disconnected when _client.Reason.Length > 0:
                _s.Screens.Replace(new NoticeScreen(_s, "Left the lobby", _client.Reason));
                return false;
            case LobbyClientState.Disconnected:
                _s.Screens.Pop();
                return false;
            case LobbyClientState.Started:
                if (!_startFailed) BeginMatch(_client.Setup!);
                return false;
        }

        return true;
    }

    // C-04-03: a co-op mission shows the briefing on both machines first; its Ready (host starts when both are ready) then builds the match.
    private void BeginMission(LanMatchSetup setup)
    {
        try
        {
            var screen = new BriefingScreen(_s, new CoopBriefing(setup), (s, m) => MatchFactory(s, m));
            _handedOver = true;
            _s.Screens.Replace(screen);
        }
        catch (Exception ex) when (ex is InvalidDataException or IOException or InvalidOperationException or RulesException
            or ArgumentException or UnauthorizedAccessException)
        {
            _startFailed = true;
            LanMatch.Abandon(setup);
            _s.Screens.Replace(new NoticeScreen(_s, LobbyText.StartFailedTitle, ex.Message));
        }
    }

    private void BeginMatch(LanMatchSetup setup)
    {
        if (setup.IsMission) { BeginMission(setup); return; }
        try
        {
            IScreen game = MatchFactory(_s, setup);
            _handedOver = true;
            _s.Screens.Replace(game);
        }
        catch (Exception ex) when (ex is InvalidDataException or IOException or InvalidOperationException or RulesException
            or ArgumentException or UnauthorizedAccessException)
        {
            // A bad map or rules file on this machine: the transport is gone with the failed match (the others were told), so leave the
            // lobby and say why instead of crashing or rebuilding the match every frame.
            _startFailed = true;
            LanMatch.Abandon(setup);
            _s.Screens.Replace(new NoticeScreen(_s, LobbyText.StartFailedTitle, ex.Message));
        }
    }

    private void Leave()
    {
        if (_client is not null) _client.Leave();
        _s.Screens.Pop();
    }

    /// <inheritdoc />
    public void Draw(SpriteBatch sb)
    {
        Backdrop.FillOpaque(sb, _s);
        _panel.Draw(sb, _s.Pixel, _s.Viewport, _s.UiScale, _mouse);
        DrawPreview(sb);
    }

    private MapPreviewImage? Preview
    {
        get
        {
            MapChoice? choice = CurrentChoice();
            if (!Equals(choice, _previewFor))
            {
                _previewFor = choice;
                _preview = choice is null ? null : MapPreviewCache.For(_s.RulesDir, choice);
            }

            return _preview;
        }
    }

    // The map as this machine would play it (null while a custom map is still downloading); a generated map shows the player count of the open slots.
    private MapChoice? CurrentChoice()
    {
        if (Data is not { } d) return null;
        MapChoice? choice = d.Map.Resolve(MapPicker.UserMapsDir, LanBrowserScreen.DownloadedMapsDir);
        if (choice?.Generated is { } g)
            choice = choice with { Generated = g with { Players = Math.Clamp(d.Slots.Count(x => x.Slot.Kind != SlotKind.Closed), SkirmishSettings.MinPlayers, SkirmishSettings.MaxSlots) } };
        return choice;
    }

    private void DrawPreview(SpriteBatch sb)
    {
        Rectangle panel = _panel.PanelRect;
        UiUnit scale = _s.UiScale;
        int side = 48 * scale;
        int gap = 3 * scale;
        int x;
        if (_s.Viewport.Width - panel.Right - gap >= side) x = panel.Right + gap;
        else if (panel.X - gap >= side) x = panel.X - gap - side;
        else return;
        _previewView.Draw(sb, _s.Pixel, new Rectangle(x, panel.Y, side, side), Preview, scale);
    }

    private void Rebuild() => _panel = BuildPanel();

    // ---- rows ----

    private MenuPanel BuildPanel()
    {
        var rows = new List<MenuItem>();
        _seedRow = -1;
        _chatRow = -1;
        LobbyData? d = Data;
        if (d is null)
        {
            rows.Add(new(() => "Connecting to the host") { Info = true });
            rows.Add(new(() => "Leave", Leave));
            return Panel(rows);
        }

        if (_host is not null) AddHostRows(rows, d);
        else AddGuestRows(rows, d);

        rows.Add(new(() => LobbyText.DelayLabel(d.CommandDelay), null, _host is null ? null : (Action<int>)StepDelay,
            _host is null ? Array.Empty<MenuButton>() : new[] { new MenuButton("<", () => StepDelay(-1)), new MenuButton(">", () => StepDelay(1)) }));
        rows.Add(new(() => LobbyText.SpectatorLine(d.Spectators)) { Info = true });
        IReadOnlyList<string> lines = _host?.Lines ?? _client!.Lines;
        foreach (string line in lines.Skip(Math.Max(0, lines.Count - 3)))
        {
            string l = line;
            rows.Add(new(() => SkirmishSetupScreen.Shorten(l, 60)) { Info = true });
        }

        _chatRow = rows.Count;
        rows.Add(new(() => $"Chat: {_chat}_", SendChat) { WidthTexts = new[] { "Chat: " + new string('W', 40) } });
        rows.Add(new(() => _status.Length > 0 ? _status : StatusText(d)) { Info = true });
        if (_host is not null) rows.Add(new(() => "Start", StartGame));
        else if (!d.IsCoop && d.SlotOf(_client!.LocalPeer) is var me && me >= 0)   // C-04-03: co-op readies on the briefing
            rows.Add(new(() => MyReady() ? "Ready: yes (Enter to cancel)" : "Ready: no (Enter to get ready)", () => _client.SetReady(!MyReady())));
        rows.Add(new(() => "Leave", Leave));
        return Panel(rows);
    }

    private MenuPanel Panel(List<MenuItem> rows)
    {
        var panel = new MenuPanel(_host is not null ? "LAN Lobby (host)" : "LAN Lobby", rows);
        if (_panel is not null) panel.Selected = Math.Min(_panel.Selected, rows.Count - 1);
        return panel;
    }

    private string StatusText(LobbyData d)
    {
        if (d.IsCoop)
            return _host is not null ? (_host.CanStart(out string? coopWhy) ? (d.Slots[0].HasCo ? "Your partner is here. Start when you like." : "Start now, or wait for a partner to join.") : SkirmishSetupScreen.Shorten(coopWhy ?? "", 60))
                : "Waiting for the host to start the mission. You get ready on the briefing.";
        if (_host is not null)
            return _host.CanStart(out string? why) ? "Everyone is ready. Start when you like." : SkirmishSetupScreen.Shorten(why ?? "", 60);
        if (!_client!.HasMap) return $"Downloading the map from the host: {_client.MapPercent}%";
        return d.SlotOf(_client.LocalPeer) < 0 ? "You are watching this game." : "Choose your side, then press Ready.";
    }

    private void AddHostRows(List<MenuItem> rows, LobbyData d)
    {
        // C-04-03 (D-364, design 24 §3.11): the mode switch "Skirmish / Co-op campaign"
        rows.Add(new(() => CoopText.ModeLabel(_host!.Data.IsCoop), null, _ => ToggleCoop(), new MenuButton("Toggle", ToggleCoop))
        { WidthTexts = new[] { CoopText.ModeLabel(false), CoopText.ModeLabel(true) } });
        if (d.IsCoop)
        {
            AddCoopHostRows(rows);
            return;
        }

        if (_mapIndex == 0 && !d.Map.IsCustom && d.Map.File is null) _mapIndex = Math.Max(0, _maps.ToList().FindIndex(m => m.IsGenerated));
        rows.Add(new(() => $"Map: {LobbyText.MapLabel(_host!.Data.Map)}", null, StepMap, new MenuButton("<", () => StepMap(-1)), new MenuButton(">", () => StepMap(1)))
        { WidthTexts = _maps.Select(m => $"Map: {m.Label} xxxxxxxx").ToArray() });
        if (d.Map.Generated is not null)
        {
            rows.Add(new(() => $"Biome: {MapPicker.BiomeName(_biome)}", null, d2 => { _biome = (Biome)(((int)_biome + d2 + 4) % 4); ApplyGenerated(); },
                new MenuButton("<", () => { _biome = (Biome)(((int)_biome + 3) % 4); ApplyGenerated(); }), new MenuButton(">", () => { _biome = (Biome)(((int)_biome + 1) % 4); ApplyGenerated(); })));
            rows.Add(new(() => $"Size: {MapPicker.SizeName(_size)}", null, d2 => { _size = (MapSize)(((int)_size + d2 + 3) % 3); ApplyGenerated(); },
                new MenuButton("<", () => { _size = (MapSize)(((int)_size + 2) % 3); ApplyGenerated(); }), new MenuButton(">", () => { _size = (MapSize)(((int)_size + 1) % 3); ApplyGenerated(); })));
            rows.Add(new(() => StampChoice.Label(_stamps), null, d2 => { _stamps = StampChoice.Step(_stamps, d2); ApplyGenerated(); },
                new MenuButton("<", () => { _stamps = StampChoice.Step(_stamps, -1); ApplyGenerated(); }), new MenuButton(">", () => { _stamps = StampChoice.Step(_stamps, 1); ApplyGenerated(); }))
            { WidthTexts = new[] { StampChoice.Label(false), StampChoice.Label(true) } });
            _seedRow = rows.Count;
            rows.Add(new(() => $"Seed: {_seed}", null, d2 => { _seed = d2 < 0 ? (_seed > 0 ? _seed - 1 : 0) : Math.Min(MaxSeed, _seed + 1); ApplyGenerated(); },
                new MenuButton("Reroll", () => { _seed = (ulong)Random.Shared.NextInt64(1, (long)MaxSeed + 1); ApplyGenerated(); }))
            { WidthTexts = new[] { $"Seed: {MaxSeed}" } });
        }

        // QOL-07 (D-313): the host's match rules (opt-in; the defaults are the usual game). Guests see them as a line below.
        rows.Add(new(() => MatchRules.LimitLabel(_host!.Data.Rules.SuperweaponLimit), null, d2 => _host!.SetRules(_host.Data.Rules.StepSuperweapons(d2)),
            new MenuButton("<", () => _host!.SetRules(_host.Data.Rules.StepSuperweapons(-1))), new MenuButton(">", () => _host!.SetRules(_host.Data.Rules.StepSuperweapons(1))))
        { WidthTexts = MatchRules.LimitSteps.Select(MatchRules.LimitLabel).ToArray() });
        rows.Add(new(() => MatchRules.RevealLabel(_host!.Data.Rules.RevealMap), null, _ => _host!.SetRules(_host.Data.Rules.ToggleReveal()),
            new MenuButton("Toggle", () => _host!.SetRules(_host.Data.Rules.ToggleReveal())))
        { WidthTexts = new[] { MatchRules.RevealLabel(false), MatchRules.RevealLabel(true) } });
        // C-04-01 (D-364): the host lets a second human share a slot (co-op); off keeps the lobby exactly as a skirmish lobby
        rows.Add(new(() => LobbyText.SharedSlotsLabel(_host!.Data.AllowSharedSlots), null, _ => _host!.SetAllowSharedSlots(!_host.Data.AllowSharedSlots),
            new MenuButton("Toggle", () => _host!.SetAllowSharedSlots(!_host.Data.AllowSharedSlots)))
        { WidthTexts = new[] { LobbyText.SharedSlotsLabel(false), LobbyText.SharedSlotsLabel(true) } });

        for (int i = 0; i < d.Slots.Count; i++)
        {
            int slot = i;
            var buttons = new List<MenuButton>();
            if (slot > 0) buttons.Add(new MenuButton("Kind", () => StepKind(slot)));
            buttons.Add(new MenuButton("Fac", () => _host!.UpdateSlot(slot, s => s with { Faction = SkirmishSetupScreen.NextFaction(s.Faction, 1) })));
            if (d.Slots[slot].Slot.Kind == SlotKind.Ai) buttons.Add(new MenuButton("Tier", () => _host!.UpdateSlot(slot, s => s.Kind == SlotKind.Ai ? s with { AiTier = s.AiTier % _tiers.Length + 1 } : s)));   // S67 PT-112: only a computer slot has a tier
            buttons.Add(new MenuButton("Team", () => _host!.UpdateSlot(slot, s => s with { Team = (s.Team + 1) % SkirmishSettings.MaxSlots })));
            buttons.Add(new MenuButton("Col", () => _host!.CycleColour(slot)));
            if (d.Slots[slot].IsTaken && d.Slots[slot].Peer != 0) buttons.Add(new MenuButton("Kick", () => _host!.Kick(d.Slots[slot].Peer)));
            if (d.Slots[slot].HasCo) buttons.Add(new MenuButton("Kick co", () => _host!.Kick(d.Slots[slot].CoPeer)));
            rows.Add(new(() => LobbyText.SlotLine(_host!.Data.Slots[slot], slot, _tiers, isLocal: slot == 0), null, null, buttons.ToArray())
            {
                WidthTexts = new[] { "4 " + new string('W', 12) + " (host) + " + new string('W', 12) + " not ready Overseas Expedition T4 not ready" },
                Swatch = () => _host!.Data.Slots[slot].Slot.Kind == SlotKind.Closed ? null : PlayerColours.Choice(_host.Data.Slots[slot].Slot.Colour),
            });
        }

        for (int i = 0; i < d.Slots.Count; i++)
        {
            int slot = i;
            if (d.Slots[slot].Slot.Kind == SlotKind.Closed) continue;
            rows.Add(new(() => LobbyText.OptionsLine(_host!.Data.Slots[slot], slot), null, null,
                new MenuButton(UiText.Get(UiText.OptHandicapButton), () => _host!.UpdateSlot(slot, s => s with { Handicap = SlotOptions.NextHandicap(s.Handicap, s.Kind == SlotKind.Ai) })),
                new MenuButton(UiText.Get(UiText.OptCreditsButton), () => _host!.UpdateSlot(slot, s => s with { CreditsPreset = SlotOptions.NextCredits(s.CreditsPreset) })),
                new MenuButton(UiText.Get(UiText.OptStartButton), () => _host!.UpdateSlot(slot, s => s with { SmallArmy = !s.SmallArmy }))));
        }
    }

    private void AddGuestRows(List<MenuItem> rows, LobbyData d)
    {
        if (d.Coop is { } coop)
        {
            AddCoopGuestRows(rows, d, coop);
            return;
        }

        rows.Add(new(() => $"Map: {LobbyText.MapLabel(d.Map)}" + (_client!.HasMap ? "" : $" (downloading {_client.MapPercent}%)")) { Info = true });
        if (!d.Rules.IsDefault)   // QOL-07 (D-313): say what the host changed
            rows.Add(new(() => $"{MatchRules.LimitLabel(d.Rules.SuperweaponLimit)}, {MatchRules.RevealLabel(d.Rules.RevealMap)}") { Info = true });
        int me = d.SlotOf(_client!.LocalPeer);
        for (int i = 0; i < d.Slots.Count; i++)
        {
            int slot = i;
            var buttons = new List<MenuButton>();
            if (slot == me && !d.IsCoPeer(_client.LocalPeer))
            {
                buttons.Add(new MenuButton("Fac", () => Ask(slot, s => s with { Faction = SkirmishSetupScreen.NextFaction(s.Faction, 1) })));
                buttons.Add(new MenuButton("Team", () => Ask(slot, s => s with { Team = (s.Team + 1) % SkirmishSettings.MaxSlots })));
                buttons.Add(new MenuButton("Col", () => Ask(slot, s => s with { Colour = (s.Colour + 1) % PlayerColours.Count })));
            }
            else if (d.AllowSharedSlots && slot != me && me >= 0 && !d.Slots[me].HasCo && d.Slots[slot].IsTaken && !d.Slots[slot].HasCo)
                buttons.Add(new MenuButton("Share", () => _client.RequestJoinAsCo(slot)));   // C-04-01: join as co-commander of that slot
            else if (d.Slots[slot].IsOpen && me >= 0) buttons.Add(new MenuButton("Move", () => _client.Request(new SlotChange(d.Slots[me].Slot.Faction, d.Slots[me].Slot.Colour, d.Slots[me].Slot.Team, slot))));
            // PT-84: a joiner in slot 0 is the lieutenant there, so "(you)" goes on that name, not on the host's.
            rows.Add(new(() => LobbyText.SlotLine(d.Slots[slot], slot, _tiers, isLocal: slot == me && slot != 0, coIsLocal: slot == me && slot == 0), null, null, buttons.ToArray())
            {
                WidthTexts = new[] { "4 " + new string('W', 12) + " (host) + " + new string('W', 12) + " not ready Overseas Expedition T4 not ready" },
                Swatch = () => d.Slots[slot].Slot.Kind == SlotKind.Closed ? null : PlayerColours.Choice(d.Slots[slot].Slot.Colour),
            });
        }
    }

    // C-04-01: our own ready flag (the co-commander of a shared slot has a flag of its own).
    private bool MyReady()
    {
        LobbyData? d = _client?.Data;
        int me = d?.SlotOf(_client!.LocalPeer) ?? -1;
        return d is not null && me >= 0 && (d.Slots[me].CoPeer == _client!.LocalPeer ? d.Slots[me].CoReady : d.Slots[me].Ready);
    }

    // A guest asks for a change of their own slot; the host decides and sends the lobby back.
    private void Ask(int slot, Func<SkirmishSlot, SkirmishSlot> change)
    {
        SkirmishSlot s = change(_client!.Data!.Slots[slot].Slot);
        _client.Request(new SlotChange(s.Faction, s.Colour, s.Team));
    }

    // ---- C-04-03: co-op campaign mode ----

    private string CoopMissionTitle(CoopLobby c) => CoopMissions.TitleOf(CampaignFlow.DataDir(_s), c.MissionId);

    private string TierName(int tier) => _tiers[Math.Clamp(tier, 1, _tiers.Length) - 1];

    private void ToggleCoop()
    {
        if (!_host!.SetCoopMode(!_host.Data.IsCoop) && !_host.Data.IsCoop) _status = "No co-op mission is open yet. Play one in the co-op campaign first.";
        else _status = "";
        Rebuild();
    }

    private void AddCoopHostRows(List<MenuItem> rows)
    {
        CoopHostContext ctx = _host!.CoopContext!;
        rows.Add(new(() => CoopText.FactionRow(FactionPickModel.NameOf(_host.Data.Coop?.Faction ?? "authority")), null, StepCoopFaction,
            new MenuButton("<", () => StepCoopFaction(-1)), new MenuButton(">", () => StepCoopFaction(1)))
        { WidthTexts = new[] { CoopText.FactionRow("Overseas Expedition") } });
        rows.Add(new(() => CoopText.MissionRow(CoopMissionLabel(ctx)), null, StepCoopMission,
            new MenuButton("<", () => StepCoopMission(-1)), new MenuButton(">", () => StepCoopMission(1)))
        { WidthTexts = new[] { CoopText.MissionRow(new string('W', 44)) } });
        rows.Add(new(() => CoopText.TierRow(TierName(_host.Data.Coop?.Tier ?? CoopLobby.DefaultTier)), null, d2 => _host.SetCoopTier((_host.Data.Coop?.Tier ?? 3) + d2),
            new MenuButton("<", () => _host.SetCoopTier((_host.Data.Coop?.Tier ?? 3) - 1)), new MenuButton(">", () => _host.SetCoopTier((_host.Data.Coop?.Tier ?? 3) + 1)))
        { WidthTexts = _tiers.Select(CoopText.TierRow).ToArray() });
        rows.Add(new(() => CoopLobby.TierHint) { Info = true });
        // C-04-05 (Q-111 b): an inline C-03 choice view: the host picks, the guest's marked option is shown
        if (_host.Data.Coop is { } coop && CoopChoiceView.Build(ctx.DataDir, coop) is { } view)
        {
            foreach (string line in view.PromptLines(56)) rows.Add(new(() => line) { Info = true });
            foreach (ChoiceOption option in view.Options)
            {
                ChoiceOption o = option;
                Func<string> text = () => o.Text + (coop.ChoiceOpen && o.Id == coop.MissionId ? CoopText.HostPickMark : "");
                if (coop.ChoiceOpen && o.CanStart) rows.Add(new(text, () => _host.SetCoopMission(coop.Faction, o.Id), null, new MenuButton("Pick", () => _host.SetCoopMission(coop.Faction, o.Id))) { WidthTexts = new[] { new string('W', 60) } });
                else rows.Add(new(text) { Info = true });
            }

            if (coop.ChoiceOpen)
            {
                string? preferred = CoopChoiceView.PreferredTitle(ctx.DataDir, coop);
                rows.Add(new(() => !_host.Data.Slots[0].HasCo ? "" : preferred is null ? CoopText.NoPreferenceLine : CoopText.PrefersLine(preferred)) { Info = true });
            }
        }

        LobbySlotState s0 = _host.Data.Slots[0];
        var buttons = new List<MenuButton>();
        if (s0.HasCo) buttons.Add(new MenuButton("Kick co", () => _host.Kick(_host.Data.Slots[0].CoPeer)));
        rows.Add(new(() => LobbyText.CoopSlotLine(_host.Data.Slots[0], isLocal: true), null, null, buttons.ToArray())
        {
            WidthTexts = new[] { "Commander " + new string('W', 12) + " (host) + Lieutenant " + new string('W', 12) },
        });
    }

    private string CoopMissionLabel(CoopHostContext ctx)
    {
        CoopLobby? c = _host!.Data.Coop;
        if (c is null) return "";
        CoopMissionOption? o = CoopMissions.Options(ctx.Service, ctx.DataDir, c.Faction).FirstOrDefault(x => x.MissionId == c.MissionId);
        return o?.Label ?? CoopMissionTitle(c);
    }

    private void StepCoopFaction(int delta)
    {
        CoopHostContext ctx = _host!.CoopContext!;
        IReadOnlyList<string> open = CoopMissions.OpenFactions(ctx.Service);
        if (open.Count == 0 || _host.Data.Coop is not { } c) return;
        int at = Math.Max(0, open.ToList().IndexOf(c.Faction));
        string next = open[((at + delta) % open.Count + open.Count) % open.Count];
        IReadOnlyList<CoopMissionOption> options = CoopMissions.Options(ctx.Service, ctx.DataDir, next);
        CoopMissionOption? pick = options.FirstOrDefault(o => o.State == Rts.Game.Campaign.CampaignMissionState.Next) ?? options.FirstOrDefault();
        if (pick is not null) _host.SetCoopMission(next, pick.MissionId);
    }

    private void StepCoopMission(int delta)
    {
        CoopHostContext ctx = _host!.CoopContext!;
        if (_host.Data.Coop is not { } c) return;
        IReadOnlyList<CoopMissionOption> options = CoopMissions.Options(ctx.Service, ctx.DataDir, c.Faction);
        if (options.Count == 0) return;
        int at = Math.Max(0, options.ToList().FindIndex(o => o.MissionId == c.MissionId));
        _host.SetCoopMission(c.Faction, options[((at + delta) % options.Count + options.Count) % options.Count].MissionId);
    }

    private void AddCoopGuestRows(List<MenuItem> rows, LobbyData d, CoopLobby coop)
    {
        rows.Add(new(() => CoopText.GuestLine(FactionPickModel.NameOf(coop.Faction), CoopMissionTitle(coop), TierName(coop.Tier))) { Info = true });
        rows.Add(new(() => CoopLobby.TierHint) { Info = true });
        // C-04-05 (Q-111 b): the same choice view, read-only, with a "Prefer" toggle per option while the slot is open
        if (CoopChoiceView.Build(CampaignFlow.DataDir(_s), coop) is { } view)
        {
            foreach (string line in view.PromptLines(56)) rows.Add(new(() => line) { Info = true });
            if (coop.ChoiceOpen) rows.Add(new(() => CoopText.GuestChoiceLine) { Info = true });
            foreach (ChoiceOption option in view.Options)
            {
                ChoiceOption o = option;
                bool marked = coop.ChoiceOpen && coop.Prefer == o.Id;
                string text = o.Text + (marked ? CoopText.PreferredMark : "");
                if (coop.ChoiceOpen && o.CanStart)
                    rows.Add(new(() => text, () => _client!.SetPreference(marked ? "" : o.Id), null, new MenuButton(CoopText.PreferButton(marked), () => _client!.SetPreference(marked ? "" : o.Id))) { WidthTexts = new[] { new string('W', 60) } });
                else rows.Add(new(() => text) { Info = true });
            }
        }

        int me = d.SlotOf(_client!.LocalPeer);
        rows.Add(new(() => LobbyText.CoopSlotLine(d.Slots[0], isLocal: false, coIsLocal: me == 0), null, null, Array.Empty<MenuButton>())
        {
            WidthTexts = new[] { "Commander " + new string('W', 12) + " (host) + Lieutenant " + new string('W', 12) },
        });
    }

    // ---- host actions ----

    private void StepKind(int slot)
    {
        SlotKind now = _host!.Data.Slots[slot].Slot.Kind;
        _host.SetSlotKind(slot, now switch { SlotKind.Human => SlotKind.Ai, SlotKind.Ai => SlotKind.Closed, _ => SlotKind.Human });
    }

    private void StepDelay(int delta)
    {
        IReadOnlyList<int> choices = NetProtocol.DelayChoices;
        int at = Math.Max(0, choices.ToList().IndexOf(_host!.Data.CommandDelay));
        _host.SetDelay(choices[((at + delta) % choices.Count + choices.Count) % choices.Count]);
    }

    private void StepMap(int delta)
    {
        _mapIndex = ((_mapIndex + delta) % _maps.Count + _maps.Count) % _maps.Count;
        if (_maps[_mapIndex].IsGenerated) ApplyGenerated();
        else _host!.SetMap(LobbyMap.FromEntry(_maps[_mapIndex], null));
        Rebuild();
    }

    private void ApplyGenerated()
    {
        int players = Math.Clamp(_host!.Data.Slots.Count(x => x.Slot.Kind != SlotKind.Closed), SkirmishSettings.MinPlayers, SkirmishSettings.MaxSlots);
        _host.SetMap(LobbyMap.FromGenerated(StampChoice.Params(_biome, _size, players, _seed, _stamps)));
    }

    private void StartGame()
    {
        if (!_host!.CanStart(out string? why)) { _status = SkirmishSetupScreen.Shorten(why ?? "", 60); Rebuild(); return; }
        if (_host.Data.IsCoop)
        {
            LanMatchSetup? mission = _host.Start(out why);
            if (mission is null) { _status = SkirmishSetupScreen.Shorten(why ?? "", 60); Rebuild(); return; }
            BeginMatch(mission);
            return;
        }

        MapEntry? entry = _mapIndex < _maps.Count ? _maps[_mapIndex] : null;
        int open = _host.Data.Slots.Count(s => s.Slot.Kind != SlotKind.Closed && !s.IsOpen);
        if (entry is { IsGenerated: false } && entry.File == _host.Data.Map.File && open > entry.MaxPlayers)
        {
            _status = $"This map has room for {entry.MaxPlayers} players.";
            Rebuild();
            return;
        }

        LanMatchSetup? setup = _host.Start(out why);
        if (setup is null) { _status = SkirmishSetupScreen.Shorten(why ?? "", 60); Rebuild(); return; }
        BeginMatch(setup);
    }

    // ---- typing ----

    private void TypeSeed(InputFrame input)
    {
        bool typed = false;
        foreach (char ch in input.ConsumeText())
        {
            if (ch < '0' || ch > '9') continue;
            ulong next = _seed * 10 + (ulong)(ch - '0');
            if (next <= MaxSeed) { _seed = next; typed = true; }
        }

        if (input.ConsumePressed(Keys.Back)) { _seed /= 10; typed = true; }
        if (typed) ApplyGenerated();
    }

    private void TypeChat(InputFrame input)
    {
        foreach (char ch in input.ConsumeText())
            if (ch >= ' ' && ch != 127 && _chat.Length < NetCodec.MaxChatChars) _chat += ch;
        if (input.ConsumePressed(Keys.Back) && _chat.Length > 0) _chat = _chat[..^1];
    }

    private void SendChat()
    {
        string text = _chat.Trim();
        _chat = "";
        if (text.Length == 0) return;
        if (_host is not null) _host.Say(0, text);
        else _client!.Say(text);
    }
}
