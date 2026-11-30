using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using Verse;

namespace LessAnnoyingRaids;

// Filters only ever set a result to false or 0, at Priority.Last, so another mod's veto is never overridden. They
// have no side effects, because progression storytellers call these methods to simulate raids.

[HarmonyPatch(typeof(PawnsArrivalModeWorker), nameof(PawnsArrivalModeWorker.CanUseWith))]
public static class PawnsArrivalModeWorker_CanUseWith_Patch
{
    [HarmonyPriority(Priority.Last)]
    public static void Postfix(PawnsArrivalModeWorker __instance, IncidentParms parms, ref bool __result)
    {
        if (__result && RaidSwitches.IsArrivalModeBlocked(__instance.def, parms))
        {
            __result = false;
        }
    }
}

// Also needed beside CanUseWith: on space maps vanilla raises a weight of 0 back to minSpaceSelectionWeight.
[HarmonyPatch(typeof(PawnsArrivalModeWorker), nameof(PawnsArrivalModeWorker.GetSelectionWeight))]
public static class PawnsArrivalModeWorker_GetSelectionWeight_Patch
{
    [HarmonyPriority(Priority.Last)]
    public static void Postfix(PawnsArrivalModeWorker __instance, IncidentParms parms, ref float __result)
    {
        if (__result > 0f && RaidSwitches.IsArrivalModeBlocked(__instance.def, parms))
        {
            __result = 0f;
        }
    }
}

// A weight of 0 also makes RaidStrategyWorker.CanUseWith false, so this one patch covers both.
[HarmonyPatch(typeof(RaidStrategyWorker), nameof(RaidStrategyWorker.SelectionWeightForFaction))]
public static class RaidStrategyWorker_SelectionWeightForFaction_Patch
{
    [HarmonyPriority(Priority.Last)]
    public static void Postfix(RaidStrategyWorker __instance, ref float __result)
    {
        if (__result > 0f && RaidSwitches.IsStrategyBlocked(__instance.def))
        {
            __result = 0f;
        }
    }
}

[HarmonyPatch(typeof(IncidentWorker_RaidEnemy), nameof(IncidentWorker_RaidEnemy.ResolveRaidStrategy))]
public static class IncidentWorker_RaidEnemy_ResolveRaidStrategy_Patch
{
    public static void Prefix(IncidentParms parms, PawnGroupKindDef groupKind)
    {
        RaidFallback.Clear();
        if (parms.raidStrategy != null)
        {
            return;
        }
        if (RaidSwitches.IsQuestRaid(parms))
        {
            // The strategy filter can't see parms, so a quest raid is exempted through the flags.
            RaidFallback.IgnoreStrategySwitches = true;
            RaidFallback.IgnoreArrivalSwitches = true;
            return;
        }
        RaidFallback.RelaxForStrategy(parms, groupKind);
    }

    public static void Finalizer() => RaidFallback.Clear();
}

// Picking a quest raid's faction asks every strategy CanUseWith(parms), before ResolveRaidStrategy runs, so the
// strategy filter needs the same flag exemption here. The previous value is restored so nothing leaks.
[HarmonyPatch(typeof(IncidentWorker_RaidEnemy), nameof(IncidentWorker_RaidEnemy.FactionCanBeGroupSource))]
public static class IncidentWorker_RaidEnemy_FactionCanBeGroupSource_Patch
{
    public static void Prefix(IncidentParms parms, out bool __state)
    {
        __state = RaidFallback.IgnoreStrategySwitches;
        if (RaidSwitches.IsQuestRaid(parms))
        {
            RaidFallback.IgnoreStrategySwitches = true;
        }
    }

    public static void Finalizer(bool __state) => RaidFallback.IgnoreStrategySwitches = __state;
}

[HarmonyPatch(typeof(IncidentWorker_Raid), nameof(IncidentWorker_Raid.TryResolveRaidArriveMode))]
public static class IncidentWorker_Raid_TryResolveRaidArriveMode_Patch
{
    public static void Prefix(IncidentParms parms)
    {
        RaidFallback.Clear();
        if (parms.raidArrivalMode != null || parms.raidStrategy == null || RaidSwitches.IsQuestRaid(parms))
        {
            return;
        }
        RaidFallback.RelaxForArrival(parms);
    }

    public static void Finalizer() => RaidFallback.Clear();
}

[HarmonyPatch(typeof(IncidentWorker_Raid), nameof(IncidentWorker_Raid.TryGenerateRaidInfo),
    new[] { typeof(IncidentParms), typeof(List<Pawn>), typeof(bool) },
    new[] { ArgumentType.Normal, ArgumentType.Out, ArgumentType.Normal })]
public static class IncidentWorker_Raid_TryGenerateRaidInfo_Patch
{
    public static void Finalizer() => RaidFallback.Clear();
}
