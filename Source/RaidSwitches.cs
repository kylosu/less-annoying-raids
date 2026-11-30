using System.Collections.Generic;
using RimWorld;
using RimWorld.QuestGen;
using Verse;

namespace IncidentControl;

// Which arrival modes and raid strategies the player's switches block, matched by defName so a mod that removes or
// renames a def leaves nothing to crash on.
public static class RaidSwitches
{
    private static readonly HashSet<string> DropPodModes = new() { "EdgeDrop", "EdgeDropGroups", "CenterDrop", "RandomDrop" };
    private static readonly HashSet<string> InBaseDropPodModes = new() { "CenterDrop", "RandomDrop" };
    private static readonly HashSet<string> BreachStrategies = new() { "ImmediateAttackBreaching", "ImmediateAttackBreachingSmart" };

    public static bool IsArrivalModeBlocked(PawnsArrivalModeDef def, IncidentParms parms)
    {
        IncidentControlSettings settings = IncidentControlMod.Settings;
        if (!settings.AnyArrivalSwitch || def == null || RaidFallback.IgnoreArrivalSwitches || IsQuestRaid(parms))
        {
            return false;
        }
        return (settings.blockDropPods && DropPodModes.Contains(def.defName))
            || (settings.blockDropPodsInBase && InBaseDropPodModes.Contains(def.defName));
    }

    // SelectionWeightForFaction gets no parms, so a quest raid at fire time is exempted by the ResolveRaidStrategy
    // prefix setting IgnoreStrategySwitches instead.
    public static bool IsStrategyBlocked(RaidStrategyDef def)
    {
        IncidentControlSettings settings = IncidentControlMod.Settings;
        if (!settings.AnyStrategySwitch || def == null || RaidFallback.IgnoreStrategySwitches || QuestGen.Working)
        {
            return false;
        }
        return (settings.blockSieges && def.defName == "Siege")
            || (settings.blockSappers && def.defName == "ImmediateAttackSappers")
            || (settings.blockBreachRaids && BreachStrategies.Contains(def.defName));
    }

    // A quest picks its raid's strategy and arrival mode when it's generated, and quest events are never blocked.
    public static bool IsQuestRaid(IncidentParms parms) => QuestGen.Working || parms?.quest != null;

    // Labels of the ticked switches in each group, for the dev-mode fallback log line.
    public static IEnumerable<string> TickedArrivalLabels()
    {
        IncidentControlSettings settings = IncidentControlMod.Settings;
        if (settings.blockDropPods) yield return "IncidentControl_BlockDropPods".Translate();
        if (settings.blockDropPodsInBase) yield return "IncidentControl_BlockDropPodsInBase".Translate();
    }

    public static IEnumerable<string> TickedStrategyLabels()
    {
        IncidentControlSettings settings = IncidentControlMod.Settings;
        if (settings.blockSieges) yield return "IncidentControl_BlockSieges".Translate();
        if (settings.blockSappers) yield return "IncidentControl_BlockSappers".Translate();
        if (settings.blockBreachRaids) yield return "IncidentControl_BlockBreachRaids".Translate();
    }
}
