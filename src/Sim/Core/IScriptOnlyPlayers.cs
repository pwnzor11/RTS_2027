// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
namespace Rts.Sim.Core;

/// <summary>
/// S67 (D-419): an <see cref="ISimExtension"/> that also says which player slots only the script drives (a mission slot with role "neutral": no human,
/// no built-in AI). The sim does not start work by itself for such a slot (an idle scraper stays where the script put it). Fixed by the mission
/// definition, so it is not state. A slot with team <see cref="Teams.Neutral"/> counts as well.
/// </summary>
public interface IScriptOnlyPlayers
{
    /// <summary>True when only the script drives <paramref name="player"/>.</summary>
    bool IsScriptOnly(byte player);
}
