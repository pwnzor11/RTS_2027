// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using MoonSharp.Interpreter;
using Rts.Sim;
using Rts.Sim.Core;

namespace Rts.Scripting;

// M8-06 owns this file: AI script hooks (D-051). These run inside the tick, so they ONLY set flags in the hashed mission state
// (_aiHooks, saved in the version-2 tail); the built-in AI reads them on its next decision, outside Step, via MissionHost.AiHookOf.
// M8-02 contract: the flag setters below are complete; M8-06 adds the AI-side reader and any further hook kinds.
public sealed partial class MissionHost
{
    private void RegisterAiApi(Script s)
    {
        NewApiTable(s, "AI",
            ("Attack", a => { int p = AiPlayerArg(a, 0); string z = ZoneName(a, 1); _aiHooks[p] = _aiHooks[p] with { AttackZone = z }; return DynValue.Nil; }),
            ("Defend", a => { int p = AiPlayerArg(a, 0); string z = ZoneName(a, 1); _aiHooks[p] = _aiHooks[p] with { DefendZone = z }; return DynValue.Nil; }),
            ("SetTier", a => { int p = AiPlayerArg(a, 0); int t = Int(a, 1, 1, 5); _aiHooks[p] = _aiHooks[p] with { Tier = t }; return DynValue.Nil; }),
            ("Wave", a =>
            {
                int p = AiPlayerArg(a, 0);
                string id = IdArg(a, 1, "wave id");
                string z = ZoneName(a, 2);
                // S73: a burst in one tick longer than the list would lose its first calls before the AI could ever read them
                if (_waveBurstTick[p] != _sim!.Tick) { _waveBurstTick[p] = _sim.Tick; _waveBurst[p] = 0; }
                if (++_waveBurst[p] > AiHookState.MaxWaves) throw Err("more than " + AiHookState.MaxWaves + " AI.Wave calls for player " + p + " in one tick");
                _aiHooks[p] = _aiHooks[p] with { WaveSeq = _aiHooks[p].WaveSeq + 1, WaveId = id, WaveZone = z };
                if (_aiWaves[p].Count == AiHookState.MaxWaves) _aiWaves[p].RemoveAt(0);
                _aiWaves[p].Add(new AiWaveCall(_aiHooks[p].WaveSeq, id, z));
                ReleaseOf(p, buildings: false);   // S67 D-419: a scripted wave is "the army the AI has": the script's units of that slot join it
                return DynValue.Nil;
            }),
            ("Release", a =>
            {
                // S67 D-419: hands script-placed actors to the built-in AI. A tag, a tag prefix ("raid" releases raid1, raid2 ...) or a list of tags.
                DynValue v = a[0];
                if (v.Type == DataType.Table)
                {
                    for (int k = 1; k <= v.Table.Length; k++)
                    {
                        DynValue e = v.Table.Get(k);
                        if (e.Type != DataType.String) throw Err("Release entries must be tag strings");
                        if (!ReleaseTag(e.String) && !TryTag(e.String, out _)) throw Err("unknown actor tag '" + e.String + "'");
                    }
                    return DynValue.Nil;
                }
                string name = Str(a, 0);
                if (TryTag(name, out _)) { ReleaseTag(name); return DynValue.Nil; }
                bool any = false;
                for (int i = 0; i < _tags.Count; i++)
                    if (_tags[i].Key.StartsWith(name, StringComparison.Ordinal)) { any = true; ReleaseTag(_tags[i].Key); }
                if (!any) throw Err("no actor tag or tag prefix '" + name + "'");
                return DynValue.Nil;
            }),
            ("ReleaseAll", a =>
            {
                // S67 D-419: hands every script-placed actor of an AI slot (alive or not) to the AI.
                ReleaseOf(AiPlayerArg(a, 0), buildings: true);
                return DynValue.Nil;
            }),
            ("Clear", a => { int p = AiPlayerArg(a, 0); _aiHooks[p] = AiHookState.None with { WaveSeq = _aiHooks[p].WaveSeq }; _aiWaves[p].Clear(); return DynValue.Nil; }));
    }

    private void ReleaseOf(int player, bool buildings)
    {
        for (int i = 0; i < _tags.Count; i++)
            if ((buildings || _tags[i].Value.Kind != ActorKind.Building) && OwnerOfTagged(_tags[i].Value) == player) ReleaseTag(_tags[i].Key);
    }

    /// <summary>The owner slot of a standing tagged actor, or -1 when it is gone.</summary>
    private int OwnerOfTagged(ActorRef r)
    {
        Simulation sim = _sim!;
        if (!sim.TryResolve(r)) return -1;
        int i = r.Id.Index;
        return r.Kind switch { ActorKind.Vehicle => sim.Units.Player[i], ActorKind.Infantry => sim.Infantry.Player[i], _ => sim.Buildings.Player[i] };
    }
}
