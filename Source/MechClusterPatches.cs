using HarmonyLib;
using RimWorld;

namespace LessAnnoyingRaids;

// Only a CanFireNow postfix, no TryExecute prefix: nothing outside the storyteller and quests fires MechCluster
// (see the commit message), and a prefix would also block dev mode's "Execute incident". Like the raid filters it
// only ever sets a result to false, at Priority.Last, and has no side effects.
[HarmonyPatch(typeof(IncidentWorker), nameof(IncidentWorker.CanFireNow))]
public static class IncidentWorker_CanFireNow_MechCluster_Patch
{
    [HarmonyPriority(Priority.Last)]
    public static void Postfix(IncidentWorker __instance, IncidentParms parms, ref bool __result)
    {
        // def can be null on workers created by other mods (Rim War), so guard it.
        if (__result && LessAnnoyingRaidsMod.Settings.blockMechClusters && __instance.def?.defName == "MechCluster"
            && parms?.quest == null)
        {
            __result = false;
        }
    }
}
