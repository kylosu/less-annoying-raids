using HarmonyLib;
using UnityEngine;
using Verse;

namespace IncidentControl;

public class IncidentControlMod : Mod
{
    public const string HarmonyId = "kylemhb.incidentcontrol";

    public static IncidentControlSettings Settings { get; private set; }

    public IncidentControlMod(ModContentPack content) : base(content)
    {
        Settings = GetSettings<IncidentControlSettings>();
        new Harmony(HarmonyId).PatchAll(typeof(IncidentControlMod).Assembly);
    }

    public override string SettingsCategory() => "IncidentControl_SettingsCategory".Translate();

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

        Heading(listing, "IncidentControl_RaidsHeading");
        listing.CheckboxLabeled("IncidentControl_BlockDropPods".Translate(), ref Settings.blockDropPods, "IncidentControl_BlockDropPodsTip".Translate());
        DropPodsInBaseCheckbox(listing);
        listing.CheckboxLabeled("IncidentControl_BlockSieges".Translate(), ref Settings.blockSieges, "IncidentControl_BlockSiegesTip".Translate());
        listing.CheckboxLabeled("IncidentControl_BlockSappers".Translate(), ref Settings.blockSappers, "IncidentControl_BlockSappersTip".Translate());
        listing.CheckboxLabeled("IncidentControl_BlockBreachRaids".Translate(), ref Settings.blockBreachRaids, "IncidentControl_BlockBreachRaidsTip".Translate());
        if (Settings.AnyArrivalSwitch || Settings.AnyStrategySwitch)
        {
            GUI.color = Color.gray;
            listing.Label("IncidentControl_RaidFallbackNote".Translate());
            GUI.color = Color.white;
        }

        Heading(listing, "IncidentControl_EventsHeading");
        listing.CheckboxLabeled("IncidentControl_BlockMechClusters".Translate(), ref Settings.blockMechClusters, "IncidentControl_BlockMechClustersTip".Translate());

        Heading(listing, "IncidentControl_InfestationsHeading");
        listing.CheckboxLabeled("IncidentControl_DarknessRule".Translate(), ref Settings.darknessRule, "IncidentControl_DarknessRuleTip".Translate());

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
        string label = "IncidentControl_BlockDropPodsInBase".Translate();
        string tip = "IncidentControl_BlockDropPodsInBaseTip".Translate();
        if (!Settings.blockDropPods)
        {
            listing.CheckboxLabeled(label, ref Settings.blockDropPodsInBase, tip);
            return;
        }
        Rect rect = listing.GetRect(Text.LineHeight);
        bool covered = true;
        Widgets.CheckboxLabeled(rect, label, ref covered, disabled: true);
        TooltipHandler.TipRegion(rect, tip + "\n\n" + "IncidentControl_BlockDropPodsInBaseCovered".Translate());
        listing.Gap(listing.verticalSpacing);
    }
}
