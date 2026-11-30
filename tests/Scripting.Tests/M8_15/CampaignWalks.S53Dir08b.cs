// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Sim;
using Rts.Sim.Core;
using Rts.Sim.Missions;
using Rts.Sim.Rules;

namespace Rts.Scripting.Tests.M8_15;

internal static partial class CampaignWalks
{
    /// <summary>S53 C-03: tick limit of the dir_08b walk (the helper sets it).</summary>
    private const int Dir08bLimit = 30000;

    /// <summary>S53 C-03: the bot walk of dir_08b (stub until the mission exists).</summary>
    private static void Dir08b(MissionBot bot)
    {
    }
}
