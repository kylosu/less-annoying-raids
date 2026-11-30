using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace LessAnnoyingRaids;

// When the player's switches leave a raid no strategy or arrival mode that fits its faction and map, that raid alone
// ignores some of the switches, so vanilla's selection still succeeds and never logs its "defaulting to" error.
//
// The flags are global state read by the filter postfixes. A leak would make every later raid silently ignore the
// player's switches, so they are cleared at entry to each prefix and by finalizers on the methods that set them and
// on TryGenerateRaidInfo. Progression storytellers, quests and Rim War call ResolveRaidStrategy outside
// TryGenerateRaidInfo, which is why the per-method finalizers exist.
public static class RaidFallback
{
    public static bool IgnoreArrivalSwitches;
    public static bool IgnoreStrategySwitches;

    public static void Clear()
    {
        IgnoreArrivalSwitches = false;
        IgnoreStrategySwitches = false;
    }

    // Steps tried in order when no strategy fits, keeping the strategy switches longest.
    private static readonly (bool ignoreArrival, bool ignoreStrategy)[] Steps = { (true, false), (false, true), (true, true) };

    public static void RelaxForStrategy(IncidentParms parms, PawnGroupKindDef groupKind)
    {
        LessAnnoyingRaidsSettings settings = LessAnnoyingRaidsMod.Settings;
        if (!settings.AnyArrivalSwitch && !settings.AnyStrategySwitch)
        {
            return;
        }
        // Checks the result rather than our own switches: an XML mod may have emptied the pool before our filters.
        if (AnyStrategyUsable(parms, groupKind))
        {
            return;
        }
        foreach ((bool ignoreArrival, bool ignoreStrategy) in Steps)
        {
            IgnoreArrivalSwitches = ignoreArrival;
            IgnoreStrategySwitches = ignoreStrategy;
            if (AnyStrategyUsable(parms, groupKind))
            {
                LogRelaxed(parms, ignoreArrival, ignoreStrategy);
                return;
            }
        }
        // Nothing fits even with every switch ignored: that is vanilla's own failure, so leave vanilla to handle it.
    }

    // Safety net for the arrival mode on its own (step 1 only), for raids whose strategy was already chosen.
    public static void RelaxForArrival(IncidentParms parms)
    {
        if (!LessAnnoyingRaidsMod.Settings.AnyArrivalSwitch || AnyArrivalModeUsable(parms))
        {
            return;
        }
        IgnoreArrivalSwitches = true;
        if (AnyArrivalModeUsable(parms))
        {
            LogRelaxed(parms, ignoreArrival: true, ignoreStrategy: false);
            return;
        }
        IgnoreArrivalSwitches = false;
    }

    // Mirrors vanilla's CanUseStrategy in IncidentWorker_RaidEnemy.ResolveRaidStrategy, plus the positive weight its
    // weighted pick needs.
    private static bool AnyStrategyUsable(IncidentParms parms, PawnGroupKindDef groupKind)
    {
        Map map = parms.target as Map;
        foreach (RaidStrategyDef def in DefDatabase<RaidStrategyDef>.AllDefsListForReading)
        {
            if (def == null || !def.Worker.CanUseWith(parms, groupKind))
            {
                continue;
            }
            if (parms.raidArrivalMode == null && (def.arriveModes == null || !def.arriveModes.Any(mode => mode.Worker.CanUseWith(parms))))
            {
                continue;
            }
            if (def.Worker.SelectionWeightForFaction(map, parms.faction, parms.points) > 0f)
            {
                return true;
            }
        }
        return false;
    }

    // Mirrors vanilla's TryResolveRaidArriveMode pick: a usable mode with a positive weight.
    private static bool AnyArrivalModeUsable(IncidentParms parms)
    {
        List<PawnsArrivalModeDef> modes = parms.raidStrategy.arriveModes;
        if (modes == null)
        {
            return false;
        }
        foreach (PawnsArrivalModeDef mode in modes)
        {
            if (mode.Worker.CanUseWith(parms) && ModeWeight(parms, mode) > 0f)
            {
                return true;
            }
        }
        return false;
    }

    // Same as vanilla's private IncidentWorker_Raid.ModeWeight.
    private static float ModeWeight(IncidentParms parms, PawnsArrivalModeDef mode)
    {
        float weight = mode.Worker.GetSelectionWeight(parms);
        if (parms.target is Map map && map.Tile.Valid && map.Tile.LayerDef.isSpace)
        {
            return Mathf.Max(weight, mode.minSpaceSelectionWeight);
        }
        return weight;
    }

    private static void LogRelaxed(IncidentParms parms, bool ignoreArrival, bool ignoreStrategy)
    {
        if (!Prefs.DevMode)
        {
            return;
        }
        IEnumerable<string> ignored = Enumerable.Empty<string>();
        if (ignoreArrival) ignored = ignored.Concat(RaidSwitches.TickedArrivalLabels());
        if (ignoreStrategy) ignored = ignored.Concat(RaidSwitches.TickedStrategyLabels());
        Log.Message($"[Less Annoying Raids] No allowed option fits a raid from {parms.faction?.Name ?? "no faction"}, so it ignores: {string.Join(", ", ignored)}"); // not translated
    }
}
