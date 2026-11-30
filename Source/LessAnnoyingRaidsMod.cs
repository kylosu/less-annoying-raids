using HarmonyLib;
using UnityEngine;
using Verse;

namespace LessAnnoyingRaids;

public class LessAnnoyingRaidsMod : Mod
{
    public const string HarmonyId = "kylemhb.lessannoyingraids";

    public static LessAnnoyingRaidsSettings Settings { get; private set; }

    public LessAnnoyingRaidsMod(ModContentPack content) : base(content)
    {
        Settings = GetSettings<LessAnnoyingRaidsSettings>();
        new Harmony(HarmonyId).PatchAll(typeof(LessAnnoyingRaidsMod).Assembly);
    }

    public override string SettingsCategory() => "LessAnnoyingRaids_SettingsCategory".Translate();

    public override void DoSettingsWindowContents(Rect inRect)
    {
        Listing_Standard listing = new();
        listing.Begin(inRect);

        bool anyNote = false;
        foreach (CompatibilityNotes.Note note in CompatibilityNotes.Active())
        {
            listing.Label(note.TextKey.Translate());
            anyNote = true;
        }
        if (anyNote)
        {
            listing.GapLine();
        }

        Heading(listing, "LessAnnoyingRaids_RaidsHeading");
        listing.CheckboxLabeled("LessAnnoyingRaids_BlockDropPods".Translate(), ref Settings.blockDropPods, "LessAnnoyingRaids_BlockDropPodsTip".Translate());
        DropPodsInBaseCheckbox(listing);
        listing.CheckboxLabeled("LessAnnoyingRaids_BlockSieges".Translate(), ref Settings.blockSieges, "LessAnnoyingRaids_BlockSiegesTip".Translate());
        listing.CheckboxLabeled("LessAnnoyingRaids_BlockSappers".Translate(), ref Settings.blockSappers, "LessAnnoyingRaids_BlockSappersTip".Translate());
        listing.CheckboxLabeled("LessAnnoyingRaids_BlockBreachRaids".Translate(), ref Settings.blockBreachRaids, "LessAnnoyingRaids_BlockBreachRaidsTip".Translate());
        if (Settings.AnyArrivalSwitch || Settings.AnyStrategySwitch)
        {
            GUI.color = Color.gray;
            listing.Label("LessAnnoyingRaids_RaidFallbackNote".Translate());
            GUI.color = Color.white;
        }

        Heading(listing, "LessAnnoyingRaids_EventsHeading");
        listing.CheckboxLabeled("LessAnnoyingRaids_BlockMechClusters".Translate(), ref Settings.blockMechClusters, "LessAnnoyingRaids_BlockMechClustersTip".Translate());

        Heading(listing, "LessAnnoyingRaids_InfestationsHeading");
        listing.CheckboxLabeled("LessAnnoyingRaids_DarknessRule".Translate(), ref Settings.darknessRule, "LessAnnoyingRaids_DarknessRuleTip".Translate());

        listing.End();
    }

    private static void Heading(Listing_Standard listing, string key)
    {
        listing.Gap();
        Text.Font = GameFont.Medium;
        listing.Label(key.Translate());
        Text.Font = GameFont.Small;
    }

    // Covered by "Block drop pod raids" while that is ticked, so it's shown ticked and greyed out. Its own saved value
    // is never passed by ref here, so it comes back when the wider switch is unticked.
    private static void DropPodsInBaseCheckbox(Listing_Standard listing)
    {
        string label = "LessAnnoyingRaids_BlockDropPodsInBase".Translate();
        string tip = "LessAnnoyingRaids_BlockDropPodsInBaseTip".Translate();
        if (!Settings.blockDropPods)
        {
            listing.CheckboxLabeled(label, ref Settings.blockDropPodsInBase, tip);
            return;
        }
        Rect rect = listing.GetRect(Text.LineHeight);
        bool covered = true;
        Widgets.CheckboxLabeled(rect, label, ref covered, disabled: true);
        TooltipHandler.TipRegion(rect, tip + "\n\n" + "LessAnnoyingRaids_BlockDropPodsInBaseCovered".Translate());
        listing.Gap(listing.verticalSpacing);
    }
}
