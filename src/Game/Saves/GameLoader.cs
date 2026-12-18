// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.AI;
using Rts.Data;
using Rts.Game.Sandbox;
using Rts.Scripting;
using Rts.Sim;
using Rts.Sim.Core;
using Rts.Sim.Map;

namespace Rts.Game.Saves;

/// <summary>Rebuilds a game around a saved simulation: rules and map are loaded, the sim and script state restored, and the AI attached afresh.</summary>
public static class GameLoader
{
    /// <summary>What the player is told when an older save is loaded: it holds no AI memory, so the computer players start afresh.</summary>
    public const string AiNote = "The computer players start thinking afresh from the saved position.";

    /// <summary>What the player is told when the save carried the computer players' memory (M3-21).</summary>
    public const string AiResumedNote = "The computer players carry on from where they were.";

    /// <summary>The message shown when the rules changed since a save (<paramref name="what"/> = "save") or replay ("replay") was made.</summary>
    public static string RulesMismatchMessage(ulong saved, ulong current, string what = "save") =>
        $"This {what} was made with different game data (rules 0x{saved:x16}, this game has 0x{current:x16}). " +
        $"It was probably made by another version of the game and cannot be {(what == "save" ? "loaded" : "played")}.";

    /// <summary>S65 (D-404): mid-mission saves and replays only work in the build that made them (version and commit). Returns the
    /// message for the player when <paramref name="savedBuild"/> differs from this build, or null when they match or either side is an
    /// unstamped development build ("dev" or empty). Campaign progress is a separate file and always carries over.</summary>
    public static string? BuildMismatchMessage(string savedBuild, string what = "save") => BuildMismatchMessage(savedBuild, BuildInfo.Version, what);

    /// <summary>As <see cref="BuildMismatchMessage(string, string)"/>, against <paramref name="currentBuild"/> (for tests).</summary>
    public static string? BuildMismatchMessage(string savedBuild, string currentBuild, string what)
    {
        static bool Unstamped(string b) => b.Length == 0 || b == "dev";
        if (Unstamped(savedBuild) || Unstamped(currentBuild) || savedBuild == currentBuild) return null;
        string tail = what == "save"
            ? "Saves only load in the version that made them. Your campaign progress is kept: start the mission again from the Campaign menu, or start a new skirmish."
            : "Replays only play in the version that recorded them.";
        return $"This {what} was made with version {savedBuild}; this is version {currentBuild}. {tail}";
    }

    /// <summary>Reads the save at <paramref name="path"/> and rebuilds the game from the rules in <paramref name="rulesDir"/>.</summary>
    /// <exception cref="SaveLoadException">The file cannot be read, does not fit this game's data, or is damaged.</exception>
    public static LoadedGame Load(string path, string rulesDir)
    {
        byte[] bytes;
        try { bytes = File.ReadAllBytes(path); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            throw new SaveLoadException("The save file could not be read: " + e.Message, e);
        }
        return Load(new MemoryStream(bytes), rulesDir);
    }

    /// <summary>As <see cref="Load(string, string)"/>, from a stream.</summary>
    public static LoadedGame Load(Stream input, string rulesDir)
    {
        GameSaveHeader header = GameSaveFile.ReadHeader(input);
        if (BuildMismatchMessage(header.Build) is string buildMsg) throw new SaveLoadException(buildMsg);   // S65 (D-404)
        RuleSet rules;
        try { rules = RulesLoader.Load(rulesDir); }
        catch (RulesException e) { throw new SaveLoadException("The game data could not be loaded: " + e.Message, e); }
        if (rules.RulesHash != header.RulesHash) throw new SaveLoadException(RulesMismatchMessage(header.RulesHash, rules.RulesHash));

        string dataDir = Path.GetFullPath(Path.Combine(rulesDir, ".."));
        try
        {
            return header.Mode == SaveMode.Mission ? LoadMission(input, header, rules, rulesDir, dataDir) : LoadSkirmish(input, header, rules, rulesDir, dataDir);
        }
        catch (Exception e) when (e is InvalidDataException or EndOfStreamException or InvalidOperationException or IOException or ArgumentException
            or MapFileException or FormatException or KeyNotFoundException or IndexOutOfRangeException)   // S18 GS-10
        {
            throw new SaveLoadException("The save could not be restored: " + e.Message, e);
        }
    }

    private static LoadedGame LoadSkirmish(Stream input, GameSaveHeader header, RuleSet rules, string rulesDir, string dataDir)
    {
        Screens.SkirmishSettings settings = header.Skirmish ?? throw new SaveLoadException("The save is damaged (no skirmish setup).");
        (MapData map, MapMeta meta) = ResolveMapWithMeta(header.MapId, dataDir, settings);
        // The same setup the new game was built with (players, neutral slot, teams, factions), whatever the player count.
        SimSetup setup = SkirmishGame.MakeSetup(rules, settings, map, meta);
        Simulation sim = Simulation.Load(input, setup);
        AiDriver? ai = BuildAi(rulesDir, header.Ai);
        if (ai is not null) { ai.MapLayout = SkirmishGame.MapLayoutOf(settings, meta); ai.MapBiome = SkirmishGame.MapBiomeOf(settings, meta); }   // S51 D-353: the same layout + matchup AI keys as the new game
        return new LoadedGame(header, sim, map, ai, null, rulesDir, NoteFor(header), GameSaveFile.ReadStatsBlock(input));
    }

    private static LoadedGame LoadMission(Stream input, GameSaveHeader header, RuleSet rules, string rulesDir, string dataDir)
    {
        string folder = MissionLoader.FolderOf(dataDir, header.MissionId);
        if (header.MissionId.Length == 0 || header.MissionId != Path.GetFileName(header.MissionId) || !Directory.Exists(folder))
            throw new SaveLoadException($"This save belongs to the mission '{header.MissionId}', which is not in this game's data.");
        MissionDef def = MissionLoader.Load(folder);
        string script = File.ReadAllText(Path.Combine(folder, def.ScriptFile));
        var host = new MissionHost(def, script);
        if (host.SourceHash != header.ScriptHash)
            throw new SaveLoadException($"The script of mission '{header.MissionId}' has changed since this save was made, so the save cannot be loaded.");
        MapData map = MapFile.Load(Path.Combine(dataDir, "maps", def.MapFile));
        Simulation sim = Simulation.Load(input, MissionSession.MakeSetup(def, map, rules, host));
        AiDriver? ai = BuildAi(rulesDir, header.Ai);
        return new LoadedGame(header, sim, map, ai, host, rulesDir, NoteFor(header), GameSaveFile.ReadStatsBlock(input));
    }

    private static string NoteFor(GameSaveHeader header) =>
        header.Ai.Count == 0 ? "" : header.Ai.All(a => a.State is not null) ? AiResumedNote : AiNote;

    /// <summary>The map a save names (<c>file:NAME</c> or <c>user:PATH</c>, <c>gen:BIOME:SIZE:PLAYERS:SEED</c>, or the old <c>generated:SIZE:SEED</c>).</summary>
    public static MapData ResolveMap(string mapId, string dataDir) => ResolveMapWithMeta(mapId, dataDir, null).Map;

    /// <summary>
    /// As <see cref="ResolveMap"/>, with the map's metadata (the generator's for a <c>gen:</c> map). When <paramref name="settings"/> is given
    /// its generator parameters win over the id for a generated map, so a custom map name is kept.
    /// </summary>
    public static (MapData Map, MapMeta Meta) ResolveMapWithMeta(string mapId, string dataDir, Screens.SkirmishSettings? settings)
    {
        if (mapId.StartsWith("file:", StringComparison.Ordinal))
        {
            string name = mapId[5..];
            if (name.Length == 0 || name != Path.GetFileName(name)) throw new SaveLoadException("The save names an invalid map file.");
            string path = Path.Combine(dataDir, "maps", name);
            if (!File.Exists(path)) throw new SaveLoadException($"The map '{name}' this save was made on is not in this game's data.");
            return LoadFile(path);
        }
        if (mapId.StartsWith("user:", StringComparison.Ordinal))
        {
            string file = mapId[5..];
            if (file.Length == 0) throw new SaveLoadException("The save names an invalid map file.");
            // S67 PT-80: a relative name is a map in the user maps folder (saves made before PT-80 stored a rooted path, still read below).
            // A bare name that is not there is a map under data/maps.
            string path;
            if (Path.IsPathRooted(file)) path = file;
            else
            {
                if (file.Split('/', '\\').Contains("..")) throw new SaveLoadException("The save names an invalid map file.");
                string own = Path.Combine(Rts.Game.Screens.MapPicker.UserMapsDir, file);
                path = File.Exists(own) ? own : Path.Combine(dataDir, "maps", Path.GetFileName(file));
            }
            if (!File.Exists(path)) throw new SaveLoadException($"The map '{Path.GetFileName(file)}' this save was made on is no longer there.");
            return LoadFile(path);
        }
        string[] parts = mapId.Split(':');
        if (parts.Length == 5 && parts[0] == "gen")
        {
            int biome = Array.IndexOf(MapFile.BiomeKeys, parts[1]);
            if (biome >= 0 && int.TryParse(parts[2], out int size) && Enum.IsDefined((MapSize)size) &&
                int.TryParse(parts[3], out int players) && ulong.TryParse(parts[4], out ulong seed))
            {
                var gen = new MapGenParams((Biome)biome, (MapSize)size, players, seed);
                if (settings?.ResolvedGenerator is { } own && SkirmishGame.GeneratedMapId(own) == mapId) gen = own;
                // M12-05 (D-180 D4): the generator was replaced, so a save made with another layout would rebuild a different map. Refuse it.
                if (gen.Layout != MapGenerator.CurrentLayout) throw new SaveLoadException(MapGenerator.OldGeneratorMessage);
                try { return MapGenerator.GenerateWithMeta(gen); }
                catch (Exception e) when (e is InvalidOperationException or ArgumentException)
                {
                    throw new SaveLoadException("The generated map of this save could not be rebuilt: " + e.Message, e);
                }
            }
        }
        if (parts.Length == 3 && parts[0] == "generated" && int.TryParse(parts[1], out int oldSize) && ulong.TryParse(parts[2], out ulong oldSeed))
        {
            MapData old = MapGenerator.Generate(oldSize, oldSeed);
            return (old, MapMeta.DefaultFor(old));
        }
        throw new SaveLoadException($"The save names a map this game does not know ('{mapId}').");
    }

    private static (MapData Map, MapMeta Meta) LoadFile(string path)
    {
        try { return MapFile.LoadWithMeta(path); }
        catch (MapFileException e) { throw new SaveLoadException("The map of this save could not be read: " + e.Message, e); }
    }

    private static AiDriver? BuildAi(string rulesDir, IReadOnlyList<SavedAi> slots)
    {
        if (slots.Count == 0) return null;
        var driver = new AiDriver(slots[0].Seed);
        foreach (SavedAi slot in slots)
        {
            DifficultyProfile profile = LoadProfile(rulesDir, slot.Tier);
            if (!AiRegistry.TryCreate(slot.AiId, profile, out IAiPlayer? ai))
                throw new SaveLoadException($"This save uses the computer player '{slot.AiId}', which this game does not have.");
            driver.Add(slot.Slot, ai, profile);
            driver.RestoreState(slot.Slot, slot.State);   // M3-21: older saves carry none and the AI starts fresh
        }
        return driver;
    }

    /// <exception cref="RulesException">data/ai/difficulty.toml is missing or invalid (the message names the file and key).</exception>
    private static DifficultyProfile LoadProfile(string rulesDir, int tier)
    {
        IReadOnlyList<DifficultyProfile> all = DifficultyLoader.Load(DifficultyLoader.PathBesideRules(rulesDir));
        return all[Math.Clamp(tier, 1, all.Count) - 1];
    }
}
