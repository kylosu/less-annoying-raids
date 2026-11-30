using HarmonyLib;
using RimWorld;
using Verse;

namespace LessAnnoyingRaids;

// The darkness rule. Both patches only ever turn a result into false or 0 at Priority.Last, so another mod's veto
// is never overridden, and they have no side effects. TrySpawnChildHive is deliberately not patched: map generation
// calls it too, and the rule must not change generated maps.
public static class DarknessRule
{
    // The same boundary as vanilla's PsychGlowAtGlow: above this a cell counts as lit.
    private const float LitGlowThreshold = 0.3f;

    public static bool IsLit(IntVec3 cell, Map map)
    {
        return LessAnnoyingRaidsMod.Settings.darknessRule && map.glowGrid.GroundGlowAt(cell) > LitGlowThreshold;
    }
}

// Vanilla treats light as a soft score factor here, so a lit cell is only made less likely. Zeroing the score
// rejects it, and the first tunnel of an infestation and the CanFireNow gate both see the same rule.
[HarmonyPatch(typeof(InfestationCellFinder), "GetScoreAt")]
public static class InfestationCellFinder_GetScoreAt_Patch
{
    [HarmonyPriority(Priority.Last)]
    public static void Postfix(IntVec3 cell, Map map, ref float __result)
    {
        if (__result > 0f && DarknessRule.IsLit(cell, map))
        {
            __result = 0f;
        }
    }
}

// Covers natural hive spreading and the second and later tunnels of an incident.
[HarmonyPatch(typeof(CompSpawnerHives), "CanSpawnHiveAt")]
public static class CompSpawnerHives_CanSpawnHiveAt_Patch
{
    [HarmonyPriority(Priority.Last)]
    public static void Postfix(IntVec3 c, Map map, ref bool __result)
    {
        if (__result && DarknessRule.IsLit(c, map))
        {
            __result = false;
        }
    }
}
