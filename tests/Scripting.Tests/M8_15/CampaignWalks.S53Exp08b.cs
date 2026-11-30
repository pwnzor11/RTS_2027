// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Sim;
using Rts.Sim.Core;
using Rts.Sim.Missions;
using Rts.Sim.Rules;

namespace Rts.Scripting.Tests.M8_15;

internal static partial class CampaignWalks
{
    /// <summary>S53 C-03: tick limit of the exp_08b walk (the hover cells run dry at 13200 at tier 1; a win needs the garrison down by about 2500 and then the 3000-tick listening count).</summary>
    private const int Exp08bLimit = 13200;

    /// <summary>
    /// S53 C-03 exp_08b "Listen": the party runs the river in attack-move legs as exp_08 does, the tanks then clear the plateau and park on the pad
    /// (the mast is neutral, so they never fire on it), a landed Pioneer walks into the mast, and the Survey Hover waits on the pad until the listening count is done.
    /// </summary>
    private static void Exp08b(MissionBot bot)
    {
        CellCoord[] legs = { new(15, 80), new(15, 62), new(15, 50), new(15, 41), new(14, 34), new(14, 26), new(14, 19) };
        string[] tanks = { "exp_glide_tank" };
        string[] scout = { "exp_survey_hover" };
        int leg = 0, lastLeg = 0;
        for (int t = 0; t < Exp08bLimit && !bot.Sim.GameOver && bot.Host.Outcome == MissionOutcome.None; t += 100)
        {
            CellCoord here = AverageCell(bot.Sim, "exp_glide_tank");
            if (leg < legs.Length - 1 && Math.Abs(here.X - legs[leg].X) + Math.Abs(here.Y - legs[leg].Y) <= 6) leg++;
            if (leg == legs.Length - 1) lastLeg++;
            // on the plateau: clear the guard first, then park the tanks beside the pad
            bool clear = lastLeg >= 6 && CountOwn(bot.Sim, "exp_pioneer") > 0;   // the Pioneers land only when the script finds the plateau garrison cleared
            // once the troops are down (the plateau garrison's guns are what is left), focus the tanks on one defence building at a time, the rad mortar first (its fallout kills hovers sitting on the plateau), then the nearest
            EntityId? gun = lastLeg >= 3 ? FindEnemyBuilding(bot.Sim, "dir_rad_mortar") ?? NearestGun(bot.Sim, here) : null;
            if (gun is not null) OrderAttack(bot, tanks, gun.Value);
            else OrderTypes(bot, tanks, CommandKind.AttackMove, clear ? new CellCoord(14, 14) : legs[leg]);
            OrderTypes(bot, scout, CommandKind.Move, clear ? new CellCoord(15, 13) : legs[Math.Max(0, leg - 1)]);
            // a Pioneer (landed once the plateau is clear) walks into the mast
            EntityId? mast = FindEnemyBuilding(bot.Sim, "dir_mast");
            if (mast is not null) OrderPioneers(bot, mast.Value);
            bot.Idle(99);
        }
    }

    // The nearest standing Directorate defence building (rocket nest, pillbox, rad mortar) to the cell.
    private static EntityId? NearestGun(Simulation s, CellCoord from)
    {
        int[] kinds = { SimRules.IndexOf(s.Setup.Rules.Buildings, "dir_rocket_nest", b => b.Id), SimRules.IndexOf(s.Setup.Rules.Buildings, "dir_pillbox", b => b.Id), SimRules.IndexOf(s.Setup.Rules.Buildings, "dir_rad_mortar", b => b.Id) };
        EntityId? best = null;
        int bestD = int.MaxValue;
        for (int i = 1; i < s.Buildings.Capacity; i++)
        {
            if (!s.Buildings.Slots.IsIndexAlive(i) || s.Buildings.Health[i] <= 0 || s.Buildings.Player[i] != 1 || Array.IndexOf(kinds, s.Buildings.TypeIndex[i]) < 0) continue;
            int d = Math.Abs(s.Buildings.Cell[i].X - from.X) + Math.Abs(s.Buildings.Cell[i].Y - from.Y);
            if (d < bestD) { bestD = d; best = s.Buildings.Slots.IdOf(i); }
        }
        return best;
    }

    private static int CountOwn(Simulation s, string infantryId)
    {
        int f = SimRules.IndexOf(s.Setup.Rules.Infantry, infantryId, x => x.Id);
        int n = 0;
        for (int i = 1; i < s.Infantry.Capacity; i++)
            if (s.Infantry.Slots.IsIndexAlive(i) && s.Infantry.Player[i] == 0 && s.Infantry.TypeIndex[i] == f) n++;
        return n;
    }

    private static void OrderPioneers(MissionBot bot, EntityId mast)
    {
        Simulation s = bot.Sim;
        int f = SimRules.IndexOf(s.Setup.Rules.Infantry, "exp_pioneer", x => x.Id);
        var cmds = new List<Command>();
        for (int i = 1; i < s.Infantry.Capacity; i++)
            if (s.Infantry.Slots.IsIndexAlive(i) && s.Infantry.Player[i] == 0 && s.Infantry.TypeIndex[i] == f)
                cmds.Add(new Command(s.Tick, 0, bot.NextSeq(), CommandKind.Enter, s.Infantry.Slots.IdOf(i), mast, default, (int)ActorKind.Infantry | ((int)ActorKind.Building << 8)));
        if (cmds.Count > 0) bot.Step(cmds);
    }
}
