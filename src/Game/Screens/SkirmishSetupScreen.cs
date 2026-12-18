// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Rts.Data;
using Rts.Game.Host;
using Rts.Game.Input;
using Rts.Game.Render;
using Rts.Game.Ui;
using Rts.Game.Sandbox;
using Rts.Game.Sprites;
using Rts.Sim.Rules;

namespace Rts.Game.Screens;

/// <summary>
/// Skirmish setup v2 (design 08 §2, M4-11): the map (curated, the player's own, or generated with biome, size and a seed that
/// can be typed or re-rolled), 2 to 4 slots (Closed, Human or AI, with faction, AI tier, team and colour each), and Start. With no
/// Human slot the button reads Spectate. Start opens the game through <see cref="GameScreen.CreateSkirmish"/>.
/// </summary>
public sealed class SkirmishSetupScreen : IScreen
{
    private const ulong MaxSeed = 999_999_999;
    private const int DefaultGeneratedSeed = 1;

    private readonly GameServices _s;
    private MenuPanel _panel = null!;
    private Point _mouse;
    private readonly string[] _tierNames;
    private readonly IReadOnlyList<MapEntry> _maps;
    private int _mapIndex;
    private Biome _biome = Biome.RustBelt;
    private MapSize _size = MapSize.Small;
    private ulong _seed = DefaultGeneratedSeed;
    private OceanEdges _ocean = OceanEdges.None;   // M7-14
    private bool _stamps;   // M12-13b: generator stamps (ruins, groves, craters); off by default
    private readonly List<SkirmishSlot> _slots;
    private MatchRules _rules = MatchRules.Default;   // QOL-07 (D-313): superweapon limit and reveal map; opt-in, the default is the usual game
    private readonly string? _lastPath;               // QOL-01 (D-313): where the last setup is kept; null = nothing is remembered (tests)
    private int _layout = MapGenerator.CurrentLayout;   // generator layout of the generated map (a layout-2 map defaults 4 players to teams 1+2 vs 3+4)
    private int _seedRow = -1;
    private int _styleRow = -1;   // M16-A-06: index of the "Map style" row (generated maps only), else -1
    private int _firstSlotRow;
    private string _error = "";
    private bool _setupRefusal;   // PT-110: the current _error is a refusal of the setup itself (not of a failed start)
    private bool _hasKey;                 // GS-13: whether an LLM key is stored, read once (the key store is a file read plus a decrypt)
    private readonly MapPreviewView _previewView = new();   // M10-18: the map thumbnail beside the panel
    private MapChoice? _previewFor;
    private MapPreviewImage? _preview;
    private Settings? _keyFor;            // the settings value _hasKey was read for; a new value (Settings changed) reads it again

    /// <summary>Creates the screen with <see cref="SkirmishSettings.Default"/> values (curated map, a human against a Regular AI).</summary>
    public SkirmishSetupScreen(GameServices services) : this(services, MapPicker.List(services.RulesDir), null, LastSkirmish.DefaultPath)
    {
    }

    /// <summary>Creates the screen with <paramref name="preselect"/> chosen as the map (M4-INT2: the editor's "Play this map"). A map file
    /// that is not in the list is added to it; generator parameters set the Generated entry's biome, size and seed.</summary>
    public SkirmishSetupScreen(GameServices services, MapChoice preselect) : this(services, MapPicker.List(services.RulesDir), preselect, LastSkirmish.DefaultPath)
    {
    }

    /// <summary>Creates the screen over a given map list (tests). <paramref name="lastSetupPath"/> is the file the last started setup is read from
    /// and written to (QOL-01); null remembers nothing, so the screen starts from the defaults.</summary>
    public SkirmishSetupScreen(GameServices services, IReadOnlyList<MapEntry> maps, MapChoice? preselect = null, string? lastSetupPath = null)
    {
        _s = services;
        _lastPath = lastSetupPath;
        SkirmishSettings? last = lastSetupPath is null ? null : LastSkirmish.Load(lastSetupPath);
        if (last is not null && preselect is null) preselect = RememberedMap(services.RulesDir, maps, last);   // an editor "Play this map" keeps its own map
        _maps = preselect is null ? maps : PreselectMap(services.RulesDir, maps, preselect, out _mapIndex);
        if (preselect?.Generated is { } g)
        {
            _biome = g.Biome;
            _size = g.Size;
            _seed = g.Seed;
            _ocean = g.OceanEdges;
            _layout = g.Layout;
            _stamps = g.Stamps;
        }
        _tierNames = LoadTierNames(services.RulesDir, out string? tierProblem);
        if (tierProblem is not null) _error = Shorten(tierProblem, 56);   // a broken difficulty.toml is shown here, and starting the game reports it again
        _slots = new List<SkirmishSlot>(last?.Slots ?? SkirmishSettings.Default.Slots);   // QOL-01
        if (last is not null) _rules = last.Rules;
        if (last?.Slots is { } lastSlots && lastSlots.Any(x => x.Kind == SlotKind.Ai && x.AiTier > _tierNames.Length))
            for (int i = 0; i < _slots.Count; i++) _slots[i] = _slots[i] with { AiTier = Math.Min(_slots[i].AiTier, _tierNames.Length) };   // a tier list that got shorter
        RefreshKey();
        _panel = BuildPanel();
    }

    // QOL-01: the remembered map as a choice the list can select: a generated map always, a file only when it is still in the list.
    private static MapChoice? RememberedMap(string rulesDir, IReadOnlyList<MapEntry> maps, SkirmishSettings last)
    {
        if (last.Map.Generated is not null) return last.Map;
        if (last.Map.File is not { } file) return null;
        try
        {
            foreach (MapEntry m in maps)
                if (m.File is { } f && SameFile(rulesDir, f, file)) return last.Map;
        }
        catch (Exception e) when (e is ArgumentException or NotSupportedException or PathTooLongException)
        {
            // a damaged file name in skirmish.toml: start from the default map
        }

        return null;
    }

    /// <summary>The map list with <paramref name="choice"/> selected: its index in <paramref name="index"/>, and the list with the map added
    /// when it is a file that was not in it (an editor map saved outside the user folder).</summary>
    public static IReadOnlyList<MapEntry> PreselectMap(string rulesDir, IReadOnlyList<MapEntry> maps, MapChoice choice, out int index)
    {
        if (choice.Generated is not null)
        {
            index = Math.Max(0, maps.ToList().FindIndex(m => m.IsGenerated));
            return maps;
        }

        string? file = choice.File;
        for (int i = 0; i < maps.Count; i++)
        {
            if (maps[i].File is { } f && file is not null && SameFile(rulesDir, f, file))
            {
                index = i;
                return maps;
            }
        }

        index = 0;
        if (file is null) return maps;
        try
        {
            (Rts.Sim.Map.MapData map, MapMeta meta) = MapFile.LoadWithMeta(MapPicker.ResolveFile(rulesDir, file));
            int max = meta.MaxPlayers > 0 ? Math.Min(meta.MaxPlayers, map.StartPositions.Count) : map.StartPositions.Count;
            var list = new List<MapEntry>(maps);
            int at = Math.Max(0, list.FindIndex(m => m.IsGenerated));
            list.Insert(at, new MapEntry($"{map.Name} {map.Width}x{map.Height}, {max} players (yours)", file, User: true, max));
            index = at;
            return list;
        }
        catch (MapFileException)
        {
            return maps;
        }
    }

    private static bool SameFile(string rulesDir, string a, string b) =>
        string.Equals(Path.GetFullPath(MapPicker.ResolveFile(rulesDir, a)), Path.GetFullPath(MapPicker.ResolveFile(rulesDir, b)), StringComparison.Ordinal);

    /// <summary>The choices as they stand now.</summary>
    public SkirmishSettings Current
    {
        get
        {
            MapEntry entry = _maps[_mapIndex];
            int open = _slots.Count(x => x.Kind != SlotKind.Closed);
            MapChoice map = entry.IsGenerated
                ? new MapChoice(null, new MapGenParams(_biome, _size, Math.Clamp(open, SkirmishSettings.MinPlayers, SkirmishSettings.MaxSlots), _seed, null, ResolvedOcean(out _), _layout, _stamps))
                : new MapChoice(entry.File, null);
            ulong simSeed = entry.IsGenerated ? _seed : SkirmishGame.CuratedSimSeed;
            return new SkirmishSettings(map, _slots.ToArray(), simSeed) { Rules = _rules };
        }
    }

    /// <summary>True when no slot is Human, so Start reads Spectate.</summary>
    public bool IsSpectate => _slots.All(x => x.Kind != SlotKind.Human);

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
        SaveSpeed();
        _previewView.Dispose();
    }

    /// <summary>M10-18: the preview picture of the map as it is chosen now (null when it cannot be made). Updates when the map, biome, size, seed or slot count changes.</summary>
    public MapPreviewImage? Preview
    {
        get
        {
            MapChoice choice = Current.Map;
            if (!Equals(choice, _previewFor))
            {
                _previewFor = choice;
                _preview = MapPreviewCache.For(_s.RulesDir, choice);
            }

            return _preview;
        }
    }

    /// <inheritdoc />
    public void Update(InputFrame input, GameTime t)
    {
        _mouse = input.MousePosition;
        if (!ReferenceEquals(_keyFor, _s.Settings)) RefreshKey();   // the settings were changed (and saved) since: read the key state again
        if (input.ConsumePressed(Keys.Escape))
        {
            _s.Screens.Pop();
            return;
        }

        if (_seedRow >= 0 && _panel.Selected == _seedRow) TypeSeed(input);
        _panel.Update(input, _s.Viewport, _s.UiScale);
    }

    /// <inheritdoc />
    public void Draw(SpriteBatch sb)
    {
        Backdrop.FillOpaque(sb, _s);
        _panel.Draw(sb, _s.Pixel, _s.Viewport, _s.UiScale, _mouse);
        DrawPreview(sb);
    }

    // M10-18: to the right of the panel when there is room, else to the left; skipped on a narrow window.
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

    // The key store is read here and nowhere else while the screen is open (it is a file read and a decrypt).
    private void RefreshKey()
    {
        _keyFor = _s.Settings;
        _hasKey = HasCommanderKey(_s.Settings);
    }

    // The rows depend on the map kind and the slot count, so the panel is rebuilt when either changes; the highlighted row is kept.
    private MenuPanel BuildPanel()
    {
        var rows = new List<MenuItem>
        {
            new(() => $"Map: {_maps[_mapIndex].Label}", null, StepMap, new MenuButton("<", () => StepMap(-1)), new MenuButton(">", () => StepMap(1)))
            {
                WidthTexts = _maps.Select(m => $"Map: {m.Label}").ToArray(),   // the panel keeps one width whichever map is shown
            },
        };
        _seedRow = -1;
        _styleRow = -1;
        if (_maps[_mapIndex].IsGenerated)
        {
            rows.Add(new(() => $"Biome: {MapPicker.BiomeName(_biome)}", null, StepBiome,
                new MenuButton("<", () => StepBiome(-1)), new MenuButton(">", () => StepBiome(1)))
            { WidthTexts = Enum.GetValues<Biome>().Select(b => $"Biome: {MapPicker.BiomeName(b)}").ToArray() });
            rows.Add(new(SizeText, null, StepSize, new MenuButton("<", () => StepSize(-1)), new MenuButton(">", () => StepSize(1)))
            { WidthTexts = Enum.GetValues<MapSize>().Select(z => SizeTextFor(z, 4)).ToArray() });
            _styleRow = rows.Count;
            rows.Add(new(() => MapStyleLabel(_layout), null, StepMapStyle,
                new MenuButton("<", () => StepMapStyle(-1)), new MenuButton(">", () => StepMapStyle(1)))
            { WidthTexts = new[] { MapStyleLabel(MapGenerator.CurrentLayout), MapStyleLabel(MapGenerator.ZonedLayout) } });
            rows.Add(new(() => OceanChoices.Label(_ocean), null, d => _ocean = OceanChoices.Step(_ocean, d),
                new MenuButton("<", () => _ocean = OceanChoices.Step(_ocean, -1)), new MenuButton(">", () => _ocean = OceanChoices.Step(_ocean, 1)))
            { WidthTexts = OceanChoices.All.Select(OceanChoices.Label).ToArray() });
            rows.Add(new(() => StampChoice.Label(_stamps), null, d => _stamps = StampChoice.Step(_stamps, d),
                new MenuButton("<", () => _stamps = StampChoice.Step(_stamps, -1)), new MenuButton(">", () => _stamps = StampChoice.Step(_stamps, 1)))
            { WidthTexts = new[] { StampChoice.Label(false), StampChoice.Label(true) } });
            _seedRow = rows.Count;
            rows.Add(new(() => $"Seed: {_seed}", null, d => StepSeed(d),
                new MenuButton("-", () => StepSeed(-1)), new MenuButton("+", () => StepSeed(1)), new MenuButton("Reroll", RerollSeed))
            { WidthTexts = new[] { $"Seed: {MaxSeed}" } });
        }

        rows.Add(new(() => $"Slots: {_slots.Count}", null, StepSlotCount,
            new MenuButton("-", () => StepSlotCount(-1)), new MenuButton("+", () => StepSlotCount(1))));
        _firstSlotRow = rows.Count;
        for (int i = 0; i < _slots.Count; i++)
        {
            int slot = i;
            // A fixed label column (cut with "..." when a label is longer), the colour swatch in a column of its own, then the buttons.
            // The panel is sized for the widest label there can be, so it keeps one width while the choices change (S18 UX-LM-03).
            rows.Add(new(() => SlotText(slot), null, d => StepKind(slot, d),
                new MenuButton("Kind", () => StepKind(slot, 1)), new MenuButton("Fac", () => StepSlotFaction(slot)),
                new MenuButton("Tier", () => StepSlotTier(slot)), new MenuButton("Cmdr", () => ToggleSlotCommander(slot)),
                new MenuButton("Team", () => StepSlotTeam(slot)),
                new MenuButton("Col", () => StepSlotColour(slot)))
            {
                WidthTexts = WidestSlotTexts(_tierNames),
                Swatch = () => _slots[slot].Kind == SlotKind.Closed ? null : PlayerColours.Choice(_slots[slot].Colour),
            });
        }

        // S19 (M13-15): one options row per slot after the slot rows: handicap, starting credits, start units (see SlotOptions).
        for (int i = 0; i < _slots.Count; i++)
        {
            int slot = i;
            rows.Add(new(() => OptionsText(slot), null, null,
                new MenuButton(UiText.Get(UiText.OptHandicapButton), () => StepSlotHandicap(slot)),
                new MenuButton(UiText.Get(UiText.OptCreditsButton), () => StepSlotCredits(slot)),
                new MenuButton(UiText.Get(UiText.OptStartButton), () => ToggleSlotArmy(slot)),
                new MenuButton(SetupText.SuperHardButton, () => ApplySlotSuperHard(slot)))
            { WidthTexts = WidestOptionsTexts() });
        }

        // S47 cnc#49: one button picks a random faction for every open slot (the Fac buttons still step one by one).
        rows.Add(new(() => "Random factions", RollFactions, _ => RollFactions(), new MenuButton("Roll", RollFactions)));

        // QOL-07 (D-313): opt-in match rules; the defaults (unlimited, fog of war) are the usual game.
        rows.Add(new(() => MatchRules.LimitLabel(_rules.SuperweaponLimit), null, d => _rules = _rules.StepSuperweapons(d),
            new MenuButton("<", () => _rules = _rules.StepSuperweapons(-1)), new MenuButton(">", () => _rules = _rules.StepSuperweapons(1)))
        { WidthTexts = MatchRules.LimitSteps.Select(MatchRules.LimitLabel).ToArray() });
        rows.Add(new(() => MatchRules.RevealLabel(_rules.RevealMap), null, _ => _rules = _rules.ToggleReveal(),
            new MenuButton("Toggle", () => _rules = _rules.ToggleReveal()))
        { WidthTexts = new[] { MatchRules.RevealLabel(false), MatchRules.RevealLabel(true) } });

        rows.Add(new(() => UiText.Format(UiText.SpeedSetup, "speed", GameSpeed.Label(_s.Settings.GameSpeedPercent)), null, StepSpeed,   // M13-15
            new MenuButton("<", () => StepSpeed(-1)), new MenuButton(">", () => StepSpeed(1)))
        {
            WidthTexts = GameSpeed.Percents.Select(p => UiText.Format(UiText.SpeedSetup, "speed", GameSpeed.Label(p))).ToArray(),
        });
        rows.Add(new(() =>
        {
            // PT-110: a refusal from the setup itself goes once the setup is valid again (a refused start is kept until the next change).
            if (_setupRefusal && _error.Length > 0 && Current.Validate().Count == 0) { _error = ""; _setupRefusal = false; }
            return _error.Length > 0 ? _error : NoteText() ?? HintText();
        }) { Info = true });
        if (_lastPath is not null) rows.Add(new(() => "Reset setup", ResetSetup));   // QOL-01
        rows.Add(new(() => IsSpectate ? "Spectate" : "Start", Start));
        rows.Add(new(() => "Back", () => _s.Screens.Pop()));

        var panel = new MenuPanel("Skirmish", rows);
        if (_panel is not null) panel.Selected = Math.Min(_panel.Selected, rows.Count - 1);
        return panel;
    }

    private void Rebuild() => _panel = BuildPanel();

    // QOL-01: back to the defaults (slots, match rules, the first map) and forget what was kept.
    private void ResetSetup()
    {
        _slots.Clear();
        _slots.AddRange(SkirmishSettings.Default.Slots);
        _rules = MatchRules.Default;
        _mapIndex = 0;
        _error = "";
        if (_lastPath is not null) LastSkirmish.Clear(_lastPath);
        Rebuild();
    }

    // M13-15: the single-player game speed is a setting (kept for the next game); keys + and - change it in play.
    private void StepSpeed(int delta)
    {
        _s.Settings = _s.Settings with { GameSpeedPercent = GameSpeed.Step(_s.Settings.GameSpeedPercent, delta) };
        _speedChanged = true;
    }

    private bool _speedChanged;

    /// <summary>Where the game speed is saved (tests point it at a temp file); null = the default settings file. Saved when the screen is left or a game starts.</summary>
    public string? SettingsPath { get; set; }

    private void SaveSpeed()
    {
        if (!_speedChanged) return;
        _speedChanged = false;
        _s.Settings.Save(SettingsPath);
    }

    private string SizeText() => SizeTextFor(_size, _slots.Count(x => x.Kind != SlotKind.Closed));

    private static string SizeTextFor(MapSize size, int open)
    {
        int cells = MapGenerator.CellsFor(size);
        string tight = size == MapSize.Small && open == 4 ? " (tight for 4)" : "";
        return $"Size: {MapPicker.SizeName(size)} {cells}x{cells}{tight}";
    }

    /// <summary>M7-14: the one-line note about the Expedition's ocean edge, or null.</summary>
    private string? NoteText()
    {
        ResolvedOcean(out string? note);
        return note;
    }

    /// <summary>M7-14: the ocean choice the generated map gets (an Expedition slot forces one edge), with its note.</summary>
    private OceanEdges ResolvedOcean(out string? note) =>
        ExpeditionSetup.ResolveOcean(_ocean, _maps[_mapIndex].IsGenerated && ExpeditionSetup.HasExpedition(_slots), out note);

    // The highlighted slot says when its LLM commander has no key (it used to be appended to the row, which made the row grow).
    private string HintText() =>
        _panel is not null && _styleRow >= 0 && _panel.Selected == _styleRow
            ? MapStyleHint(_layout)
            : _panel is not null && _panel.Selected >= _firstSlotRow + _slots.Count && _panel.Selected < _firstSlotRow + 2 * _slots.Count
            ? (IsSuperHard(_slots[_panel.Selected - _firstSlotRow - _slots.Count]) ? SetupText.SuperHardHint : SetupText.SuperHardOptionsHint)
            : _panel is not null && _panel.Selected >= _firstSlotRow && _panel.Selected < _firstSlotRow + _slots.Count && NoKeyFor(_slots[_panel.Selected - _firstSlotRow])
            ? (_slots[_panel.Selected - _firstSlotRow].Handicap > SlotOptions.NoHandicap ? SetupText.NoKeyEdgeHint(_slots[_panel.Selected - _firstSlotRow].Handicap) : SetupText.NoKeyHint)   // S67 #70
            : IsSpectate ? "(no Human slot: you will watch)" : "(Kind Fac Tier Cmdr Team Col cycle each choice)";

    private bool NoKeyFor(SkirmishSlot x) => x.Kind == SlotKind.Ai && x.Commander && !_hasKey;

    private string SlotText(int i) => SlotLabel(_slots[i], i, _tierNames);

    /// <summary>Every slot label there can be, longest first in effect: the panel is sized for the widest, so it never changes width when a choice changes.</summary>
    public static IReadOnlyList<string> WidestSlotTexts(IReadOnlyList<string> tierNames)
    {
        var texts = new List<string>();
        foreach (Faction f in RuleCounts.PlayableOrder)
            foreach (bool commander in new[] { false, true })
                foreach (string tier in tierNames)
                    texts.Add($"4 AI {(commander ? SetupText.CommanderLabel + " " : "")}{tier}{SetupText.EdgeTag(SlotOptions.AiHandicapSteps[^1])} {FactionName(f)} T4");
        return texts;
    }

    /// <summary>True when an LLM provider is chosen in the settings and a key is stored for it (<see cref="Rts.Game.Ui.Llm.LlmHooks.Keys"/>).</summary>
    public static bool HasCommanderKey(Settings settings) =>
        settings.ProviderKind != Rts.Llm.LlmProviderKind.None
        && (!string.IsNullOrEmpty(Rts.Game.Ui.Llm.LlmHooks.Keys.Load(settings.ProviderKind)) || KeylessLocalServer(settings));

    /// <summary>S67 #60: true for an OpenAI-compatible provider whose endpoint is a server on this machine or home network (loopback, a private address or a
    /// .local name): such servers need no key, <c>ProviderFactory.Create</c> builds the commander without one, so the setup must not say "no key" for it.</summary>
    public static bool KeylessLocalServer(Settings settings)
    {
        if (settings.ProviderKind != Rts.Llm.LlmProviderKind.OpenAiCompatible) return false;
        Rts.Llm.LlmConfig cfg = Rts.Game.Ui.Llm.LlmHooks.Defaults.Resolve(settings.ProviderKind, settings.LlmBaseUrl, settings.LlmModel);
        return IsLocalUrl(cfg.BaseUrl);
    }

    /// <summary>S67 #60: true when the URL's host is localhost, a loopback or private (10.x, 172.16-31.x, 192.168.x) address, or ends in .local or .lan.</summary>
    public static bool IsLocalUrl(string url)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out Uri? uri)) return false;
        string host = uri.Host;
        if (host.Equals("localhost", StringComparison.OrdinalIgnoreCase) || host.EndsWith(".local", StringComparison.OrdinalIgnoreCase) || host.EndsWith(".lan", StringComparison.OrdinalIgnoreCase)) return true;
        if (!System.Net.IPAddress.TryParse(host, out System.Net.IPAddress? ip)) return false;
        if (System.Net.IPAddress.IsLoopback(ip)) return true;
        if (ip.AddressFamily != System.Net.Sockets.AddressFamily.InterNetwork) return false;
        byte[] b = ip.GetAddressBytes();
        return b[0] == 10 || (b[0] == 172 && b[1] >= 16 && b[1] <= 31) || (b[0] == 192 && b[1] == 168);
    }

    /// <summary>The slot with its Commander flag flipped; Human and Closed slots come back unchanged.</summary>
    public static SkirmishSlot ToggleCommander(SkirmishSlot slot) =>
        slot.Kind == SlotKind.Ai ? slot with { Commander = !slot.Commander } : slot;

    /// <summary>True when flipping <paramref name="before"/> to <paramref name="after"/> switches a commander on although no key is set (S19 D-205: say so first).</summary>
    public static bool NeedsNoKeyNotice(SkirmishSlot before, SkirmishSlot after, bool hasKey) =>
        before.Kind == SlotKind.Ai && !before.Commander && after.Commander && !hasKey;

    /// <summary>S38 (M5-15): true for an AI slot that is the "Super hard (LLM)" preset (top tier, commander, an edge above 100).</summary>
    public static bool IsSuperHard(SkirmishSlot slot) =>
        slot.Kind == SlotKind.Ai && slot.Commander && slot.AiTier >= SlotOptions.SuperHardTier && slot.Handicap > SlotOptions.NoHandicap;

    /// <summary>S38 (M5-15): the slot as the "Super hard (LLM)" preset: tier 5, Commander on, Handicap = <see cref="SlotOptions.SuperHardEdge"/>.
    /// Human and Closed slots come back unchanged.</summary>
    public static SkirmishSlot ApplySuperHard(SkirmishSlot slot) =>
        slot.Kind == SlotKind.Ai ? slot with { AiTier = SlotOptions.SuperHardTier, Commander = true, Handicap = SlotOptions.SuperHardEdge } : slot;

    private void ApplySlotSuperHard(int i)
    {
        SkirmishSlot before = _slots[i];
        _slots[i] = ApplySuperHard(before);
        if (NeedsNoKeyNotice(before, _slots[i], _hasKey))
            _s.Screens.Push(new NoticeScreen(_s, SetupText.NoKeyNoticeTitle, SetupText.NoKeyEdgeNotice(_slots[i].Handicap)));   // S67 #70: the edge stays without a key
    }

    private void ToggleSlotCommander(int i)
    {
        SkirmishSlot before = _slots[i];
        _slots[i] = ToggleCommander(before);
        if (NeedsNoKeyNotice(before, _slots[i], _hasKey))
            _s.Screens.Push(new NoticeScreen(_s, SetupText.NoKeyNoticeTitle, _slots[i].Handicap > SlotOptions.NoHandicap ? SetupText.NoKeyEdgeNotice(_slots[i].Handicap) : SetupText.NoKeyNotice));
    }

    /// <summary>The row text of a slot: "1 Human Authority T1", "2 AI Directorate tier 3 Veteran T2", "3 Closed".</summary>
    public static string SlotLabel(SkirmishSlot slot, int index, IReadOnlyList<string> tierNames)
    {
        string head = $"{index + 1} ";
        string tier = tierNames[Math.Clamp(slot.AiTier, 1, tierNames.Count) - 1];
        if (slot.Commander) tier = SetupText.CommanderLabel + " " + tier;
        if (slot.Kind == SlotKind.Ai) tier += SetupText.EdgeTag(slot.Handicap);
        return slot.Kind switch
        {
            SlotKind.Closed => head + "Closed",
            SlotKind.Human => $"{head}Human {FactionName(slot.Faction)} T{slot.Team + 1}",
            _ => $"{head}AI {tier} {FactionName(slot.Faction)} T{slot.Team + 1}",
        };
    }

    /// <summary>The tier labels; when difficulty.toml is broken the labels fall back to "Tier N" and <paramref name="problem"/> carries the message.</summary>
    private static string[] LoadTierNames(string rulesDir, out string? problem)
    {
        var names = new string[DifficultyLoader.TierIds.Count];
        for (int i = 0; i < names.Length; i++) names[i] = $"Tier {i + 1}";
        problem = null;
        try
        {
            foreach (DifficultyProfile profile in DifficultyLoader.Load(DifficultyLoader.PathBesideRules(rulesDir)))
            {
                if (profile.Tier >= 1 && profile.Tier <= names.Length && profile.Id.Length > 0)
                    names[profile.Tier - 1] = char.ToUpperInvariant(profile.Id[0]) + profile.Id[1..];
            }
        }
        catch (RulesException e)
        {
            problem = e.Message;
        }
        return names;
    }

    // Digits typed while the seed row is highlighted replace the number; Backspace removes the last digit.
    private void TypeSeed(InputFrame input)
    {
        foreach (char ch in input.ConsumeText())
        {
            if (ch < '0' || ch > '9') continue;
            ulong next = _seed * 10 + (ulong)(ch - '0');
            if (next <= MaxSeed) _seed = next;
        }

        if (input.ConsumePressed(Keys.Back)) _seed /= 10;
    }

    private void StepSeed(int delta) => _seed = delta < 0 ? (_seed > 0 ? _seed - 1 : 0) : Math.Min(MaxSeed, _seed + 1);

    // The seed is a front-end choice (it is shown and saved), so the UI random source is fine here.
    private void RerollSeed() => _seed = (ulong)Random.Shared.NextInt64(1, (long)MaxSeed + 1);

    private void StepMap(int delta)
    {
        _mapIndex = ((_mapIndex + delta) % _maps.Count + _maps.Count) % _maps.Count;
        Rebuild();
    }

    private void StepBiome(int delta) => _biome = (Biome)(((int)_biome + delta + 4) % 4);

    /// <summary>M16-A-06: the "Map style" row text: Classic (generator layout 1) or Zoned (layout 2).</summary>
    public static string MapStyleLabel(int layout) => layout == MapGenerator.ZonedLayout ? "Map style: Zoned" : "Map style: Classic";

    /// <summary>The one-line hint shown while the Map style row is highlighted.</summary>
    public static string MapStyleHint(int layout) => layout == MapGenerator.ZonedLayout
        ? "Zoned: lanes, chokepoints and a main field per player; 4-player games default to 2 v 2."
        : "Classic: the original generator, open ground with scattered features.";

    /// <summary>The other style: the two values swap (any non-zero <paramref name="delta"/>; 0 keeps it).</summary>
    public static int NextMapStyle(int layout, int delta) =>
        delta == 0 ? layout : layout == MapGenerator.ZonedLayout ? MapGenerator.CurrentLayout : MapGenerator.ZonedLayout;

    /// <summary>The generator layout the generated map gets (1 Classic, 2 Zoned); a saved setup's layout is kept until the row is changed.</summary>
    public int MapStyle => _layout;

    /// <summary>True when the Map style row is on the panel (generated maps only).</summary>
    public bool HasMapStyleRow => _styleRow >= 0;

    /// <summary>Switches Classic and Zoned and gives every slot the default team of the new style (Zoned 4-player games: 1+2 against 3+4).</summary>
    public void StepMapStyle(int delta)
    {
        _layout = NextMapStyle(_layout, delta);
        for (int i = 0; i < _slots.Count; i++) _slots[i] = _slots[i] with { Team = SkirmishSettings.DefaultTeam(i, _slots.Count, _layout) };
    }

    private void StepSize(int delta) => _size = (MapSize)(((int)_size + delta + 3) % 3);

    /// <summary>Adds or removes slots (2 to 4); a Zoned map re-applies its default teams.</summary>
    public void StepSlotCount(int delta)
    {
        int n = Math.Clamp(_slots.Count + delta, SkirmishSettings.MinPlayers, SkirmishSettings.MaxSlots);
        while (_slots.Count > n) _slots.RemoveAt(_slots.Count - 1);
        while (_slots.Count < n) _slots.Add(NewSlot(_slots.Count));
        if (_layout == MapGenerator.ZonedLayout)
            for (int i = 0; i < _slots.Count; i++) _slots[i] = _slots[i] with { Team = SkirmishSettings.DefaultTeam(i, _slots.Count, _layout) };
        Rebuild();
    }

    private SkirmishSlot NewSlot(int index) =>
        new(SlotKind.Ai, Faction.Authority, SkirmishSettings.DefaultAiTier, FreeColour(index, -1), Math.Min(index, SkirmishSettings.MaxSlots - 1));

    private int FreeColour(int from, int except)
    {
        for (int k = 0; k < PlayerColours.Count; k++)
        {
            int c = (from + k) % PlayerColours.Count;
            if (!_slots.Where((x, i) => i != except && x.Kind != SlotKind.Closed).Any(x => x.Colour == c)) return c;
        }
        return from % PlayerColours.Count;
    }

    // Closed -> Human -> AI -> Closed. Only one slot may be Human: choosing Human turns the previous one into an AI.
    private void StepKind(int i, int delta)
    {
        var next = (SlotKind)(((int)_slots[i].Kind + delta + 3) % 3);
        if (next == SlotKind.Human)
            for (int k = 0; k < _slots.Count; k++)
                if (k != i && _slots[k].Kind == SlotKind.Human) _slots[k] = _slots[k] with { Kind = SlotKind.Ai };
        _slots[i] = _slots[i] with { Kind = next };
        if (next == SlotKind.Human) _slots[i] = _slots[i] with { Handicap = SlotOptions.ForHuman(_slots[i].Handicap) };   // S38: an edge is for AI slots only
        if (next != SlotKind.Closed && _slots.Where((x, k) => k != i && x.Kind != SlotKind.Closed).Any(x => x.Colour == _slots[i].Colour))
            _slots[i] = _slots[i] with { Colour = FreeColour(_slots[i].Colour, i) };
        _error = "";
    }

    // ---- S19 (M13-15): per-slot handicap, starting credits and start units ----

    /// <summary>The options row of a slot: "1  Handicap 75%  Credits 10000  Start: small army" (a Closed slot says so).</summary>
    public static string OptionsLabel(SkirmishSlot slot, int index) =>
        slot.Kind == SlotKind.Closed
            ? $"{index + 1} Closed"
            : $"{index + 1} {SlotOptions.HandicapLabel(slot.Handicap)}, {SlotOptions.CreditsLabel(slot.CreditsPreset)}, {SlotOptions.StartLabel(slot.SmallArmy)}";

    private string OptionsText(int i) => OptionsLabel(_slots[i], i);

    private static IReadOnlyList<string> WidestOptionsTexts() =>
        new[] { OptionsLabel(new SkirmishSlot(SlotKind.Ai, Faction.Authority, 1, 0, 0, false, 50, 3, true), 3), OptionsLabel(new SkirmishSlot(SlotKind.Ai, Faction.Authority, 1, 0, 0, false, SlotOptions.AiHandicapSteps[^1], 3, true), 3) };

    private void StepSlotHandicap(int i)
    {
        if (_slots[i].Kind != SlotKind.Closed) _slots[i] = _slots[i] with { Handicap = SlotOptions.NextHandicap(_slots[i].Handicap, _slots[i].Kind == SlotKind.Ai) };
    }

    private void StepSlotCredits(int i)
    {
        if (_slots[i].Kind != SlotKind.Closed) _slots[i] = _slots[i] with { CreditsPreset = SlotOptions.NextCredits(_slots[i].CreditsPreset) };
    }

    private void ToggleSlotArmy(int i)
    {
        if (_slots[i].Kind != SlotKind.Closed) _slots[i] = _slots[i] with { SmallArmy = !_slots[i].SmallArmy };
    }

    private void StepSlotFaction(int i) => _slots[i] = _slots[i] with { Faction = NextFaction(_slots[i].Faction, 1) };

    private void StepSlotTier(int i)
    {
        if (_slots[i].Kind != SlotKind.Ai) return;
        _slots[i] = _slots[i] with { AiTier = _slots[i].AiTier % _tierNames.Length + 1 };
    }

    private void StepSlotTeam(int i) => _slots[i] = _slots[i] with { Team = (_slots[i].Team + 1) % SkirmishSettings.MaxSlots };

    private void StepSlotColour(int i)
    {
        for (int k = 1; k <= PlayerColours.Count; k++)
        {
            int c = (_slots[i].Colour + k) % PlayerColours.Count;
            if (_slots.Where((x, j) => j != i && x.Kind != SlotKind.Closed).Any(x => x.Colour == c)) continue;
            _slots[i] = _slots[i] with { Colour = c };
            return;
        }
    }

    private void RollFactions()
    {
        IReadOnlyList<SkirmishSlot> rolled = RandomFactions(_slots, n => Random.Shared.Next(n));   // front-end choice: the UI random source is fine here
        for (int i = 0; i < _slots.Count; i++) _slots[i] = rolled[i];
    }

    /// <summary>
    /// S47 cnc#49: the slots with a random playable faction in every slot that is not closed. <paramref name="next"/> returns a number in
    /// [0, n) (<c>Random.Shared.Next</c> in play, a fixed one in tests).
    /// </summary>
    public static IReadOnlyList<SkirmishSlot> RandomFactions(IReadOnlyList<SkirmishSlot> slots, Func<int, int> next)
    {
        IReadOnlyList<Faction> order = RuleCounts.PlayableOrder;
        var result = new List<SkirmishSlot>(slots.Count);
        foreach (SkirmishSlot slot in slots)
            result.Add(slot.Kind == SlotKind.Closed || order.Count == 0 ? slot : slot with { Faction = order[Math.Clamp(next(order.Count), 0, order.Count - 1)] });
        return result;
    }

    /// <summary>The faction after <paramref name="faction"/> in the pick list, wrapping round (Authority, Directorate, Left Behind; Neutral is
    /// never offered, Q-37). A faction that is not in the list steps from the start of it.</summary>
    public static Faction NextFaction(Faction faction, int delta)
    {
        IReadOnlyList<Faction> order = RuleCounts.PlayableOrder;
        int n = order.Count;
        int at = 0;
        for (int i = 0; i < n; i++) if (order[i] == faction) at = i;
        return order[((at + delta) % n + n) % n];
    }

    /// <summary>The name shown for a faction on the setup screen.</summary>
    public static string FactionName(Faction faction) => faction switch { Faction.Directorate => "Directorate", Faction.LeftBehind => "Left Behind", Faction.Expedition => "Overseas Expedition", Faction.Neutral => "Neutral", _ => "Authority" };

    /// <summary>Cuts text to at most <paramref name="max"/> characters, ending in "..." when it was cut.</summary>
    public static string Shorten(string text, int max) => text.Length <= max ? text : text[..(max - 3)] + "...";

    private IReadOnlyList<string>? MapErrors(string file)
    {
        try { return MapCheck.Errors(_s.RulesDir, file); }
        catch (MapFileException e) { return new[] { e.Message }; }
    }

    // ASSUMED (M3-08): a faction whose start kit names types the rules do not have yet does not crash the menu; the setup screen stays
    // open and says why.
    private void Start()
    {
        SkirmishSettings settings = Current;
        IReadOnlyList<string> problems = settings.Validate();
        if (problems.Count == 0 && !_maps[_mapIndex].IsGenerated && settings.PlayerCount > _maps[_mapIndex].MaxPlayers)
            problems = new[] { $"This map has room for {_maps[_mapIndex].MaxPlayers} players." };
        // M7-14: an Expedition slot needs a hand-made map with a landing coast (D-127)
        if (problems.Count == 0 && settings.Map.File is { } mapFile && ExpeditionSetup.LandingProblem(settings, ExpeditionSetup.ReadMeta(_s.RulesDir, mapFile)) is { } landing)
            problems = new[] { landing };
        if (problems.Count > 0)
        {
            _error = Shorten(problems[0], 56);
            _setupRefusal = settings.Validate().Count > 0;   // only a rule of the setup itself clears when the setup is fixed
            return;
        }

        // S18 DATA-TOOLS-03: a hand-made map is checked by the map validator; an error names the map in a Notice (generated maps are checked when made).
        if (!_maps[_mapIndex].IsGenerated && settings.Map.File is { } handMade && MapErrors(handMade) is { Count: > 0 } mapErrors)
        {
            _s.Screens.Push(new NoticeScreen(_s, "This map cannot be played",
                $"{_maps[_mapIndex].Label}\n" + string.Join("\n", mapErrors.Take(4)) + (mapErrors.Count > 4 ? $"\nand {mapErrors.Count - 4} more" : "")));
            return;
        }

        // M10-20: a loading screen builds the game (it draws one frame first); a data error comes back here, as it did before (S18 GS-10).
        SaveSpeed();
        if (_lastPath is not null) LastSkirmish.Save(settings, _lastPath);   // QOL-01: remembered for the next time the screen opens
        _error = "";
        _setupRefusal = false;
        var factions = settings.Slots.Where(x => x.Kind != SlotKind.Closed).Select(x => LoadingArt.IdOf(x.Faction)).OfType<string>().Distinct().ToArray();
        _s.Screens.Push(LoadingScreen.For(_s, SkirmishGame.DescribeMap(settings.Map), factions, null,
            () => GameScreen.CreateSkirmish(_s, settings), e => _error = Shorten("Cannot start: " + e.Message, 56)));
    }
}
