// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Data;
using Rts.Game.Archive;
using Rts.Game.Campaign;
using Rts.Game.Lan;
using Rts.Game.Lan.Lobby;
using Rts.Game.Tests.M9;

namespace Rts.Game.Tests.S55;

/// <summary>
/// C-04-03: two machines of a co-op campaign in one process: a lobby host with ITS co-op progress folder, a guest with its own, and (once
/// started) the briefing waits and the two sessions. Virtual clock, iteration caps (T-12).
/// </summary>
internal sealed class Coop03Machines : IDisposable
{
    public static readonly string RulesDir = RulesLocator.FindRulesDir(AppContext.BaseDirectory) ?? throw new InvalidOperationException("data/rules not found");
    public static string DataDir => Path.GetFullPath(Path.Combine(RulesDir, ".."));

    public readonly string Root = Path.Combine(Path.GetTempPath(), "rts_coop03_" + Guid.NewGuid().ToString("N"));

    public string ProfileOf(int machine) => Path.Combine(Root, "profile" + machine);

    public string ArchiveOf(int machine) => Path.Combine(Root, "archive" + machine + ".toml");

    public string MedalsOf(int machine) => Path.Combine(Root, "medals" + machine + ".toml");

    public string CoopFile(int machine, string faction) => Path.Combine(ProfileOf(machine), "campaign_coop_" + faction + ".toml");

    public string SoloFile(int machine, string faction) => Path.Combine(ProfileOf(machine), "campaign_" + faction + ".toml");

    public CampaignService Coop(int machine) => new(DataDir, ProfileOf(machine), new ArchiveProgress(), ArchiveOf(machine), coop: true);

    public CampaignService Solo(int machine) => new(DataDir, ProfileOf(machine), new ArchiveProgress(), ArchiveOf(machine));

    public static CampaignProgress Done(string faction, string[] done, string[] tech, IDictionary<string, string>? choices = null) =>
        new(CampaignProgress.CurrentVersion, faction, done, new SortedDictionary<string, int>(done.ToDictionary(d => d, _ => 3), StringComparer.Ordinal), tech,
            choices is null ? null : new SortedDictionary<string, string>(choices, StringComparer.Ordinal));

    public void Dispose()
    {
        try { Directory.Delete(Root, recursive: true); }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }
}
