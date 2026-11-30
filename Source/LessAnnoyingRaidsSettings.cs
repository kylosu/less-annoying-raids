using Verse;

namespace LessAnnoyingRaids;

// Global settings, saved by the game's mod settings file. Every switch defaults to false, which is vanilla.
// The Scribe names are stable: renaming one would reset that switch for every player.
public class LessAnnoyingRaidsSettings : ModSettings
{
    public bool blockDropPods;
    public bool blockDropPodsInBase;
    public bool blockSieges;
    public bool blockSappers;
    public bool blockBreachRaids;
    public bool blockMechClusters;
    public bool darknessRule;

    public bool AnyArrivalSwitch => blockDropPods || blockDropPodsInBase;

    public bool AnyStrategySwitch => blockSieges || blockSappers || blockBreachRaids;

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref blockDropPods, "blockDropPods", false);
        Scribe_Values.Look(ref blockDropPodsInBase, "blockDropPodsInBase", false);
        Scribe_Values.Look(ref blockSieges, "blockSieges", false);
        Scribe_Values.Look(ref blockSappers, "blockSappers", false);
        Scribe_Values.Look(ref blockBreachRaids, "blockBreachRaids", false);
        Scribe_Values.Look(ref blockMechClusters, "blockMechClusters", false);
        Scribe_Values.Look(ref darknessRule, "darknessRule", false);
    }
}
