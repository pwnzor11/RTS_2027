// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.AI;
using Rts.Data;

namespace Rts.Scripting;

/// <summary>
/// D-061 / D-420: builds the computer player of a campaign mission (one AI per "ai" slot of the mission, the tier's profile, the mission
/// seed, the script hooks), in one place so the game (MissionGame) and the campaign walk tests start it the same way.
/// </summary>
public static class MissionAi
{
    /// <summary>
    /// The AI driver for the mission's AI slots, with the mission hooks attached; null when the mission has no AI slot.
    /// </summary>
    /// <param name="session">The mission session.</param>
    /// <param name="rulesDir">The data/rules directory (data/ai/difficulty.toml sits beside it).</param>
    /// <param name="aiTier">AI difficulty tier 1..5 (clamped to the tiers the data has).</param>
    /// <param name="aiId">Registered AI id (the game uses its ChooseAiId; <see cref="AiRegistry.RecruitId"/>).</param>
    /// <param name="aiSeed">Seed of the driver; null = the mission's own seed (solo play).</param>
    /// <exception cref="InvalidOperationException">The AI id is not registered.</exception>
    public static AiDriver? Create(MissionSession session, string rulesDir, int aiTier, string aiId, ulong? aiSeed = null)
    {
        ArgumentNullException.ThrowIfNull(session);
        AiDriver? driver = null;
        foreach (byte slot in session.AiSlots)
        {
            DifficultyProfile profile = LoadProfile(rulesDir, aiTier);
            if (!AiRegistry.TryCreate(aiId, profile, out IAiPlayer? ai))
                throw new InvalidOperationException($"AI '{aiId}' is not registered");
            driver ??= new AiDriver(aiSeed ?? session.Def.Seed);
            driver.Add(slot, ai, profile);
        }

        return driver;
    }

    /// <summary>M8-06: gives the driver the read-only AI.* script hooks of <paramref name="host"/> (D-051). Null driver = nothing to do.</summary>
    public static void AttachHooks(AiDriver? driver, MissionHost host, string rulesDir) =>
        driver?.SetMissionHooks(new MissionAiHooks(host, MissionAiHooks.LoadTiers(rulesDir)));

    /// <summary><see cref="Create"/> plus <see cref="AttachHooks"/>: the driver exactly as a campaign mission runs it.</summary>
    public static AiDriver? CreateWithHooks(MissionSession session, string rulesDir, int aiTier, string aiId, ulong? aiSeed = null)
    {
        AiDriver? driver = Create(session, rulesDir, aiTier, aiId, aiSeed);
        AttachHooks(driver, session.Host, rulesDir);
        return driver;
    }

    /// <exception cref="RulesException">data/ai/difficulty.toml is missing or invalid (the message names the file and key).</exception>
    private static DifficultyProfile LoadProfile(string rulesDir, int tier)
    {
        IReadOnlyList<DifficultyProfile> all = DifficultyLoader.Load(DifficultyLoader.PathBesideRules(rulesDir));
        return all[Math.Clamp(tier, 1, all.Count) - 1];
    }
}
