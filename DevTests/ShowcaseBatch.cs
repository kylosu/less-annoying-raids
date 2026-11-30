using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using RimWorldDevTests;
using UnityEngine;
using Verse;

namespace LessAnnoyingRaids.DevTests;

// Films a drop pod raid landing inside a small walled yard, for the Workshop preview's background. Run with --record --frames;
// every switch is off, so the raid arrives the vanilla way. Run with --show-ui --keep-open instead to take screenshots of
// the settings window by hand; it stays open until closed. Not a gameplay test: the case passes when the raid was sent.
public sealed class ShowcaseBatch : Batch
{
    private const string Filmed = "lessannoyingraids.showcase.drop-pods-filmed";

    public override string Id => "lessannoyingraids-showcase";
    public override bool IsShowcase => true;
    public override int SegmentCount => 1;
    public override TimeSpan WallLimit => TimeSpan.FromMinutes(30);
    public override IReadOnlyList<PlannedCase> Plan { get; } = new[] { new PlannedCase(Filmed, Levels.Evidence) };

    public override IEnumerable<Wait> Segment(int index, BatchContext ctx)
    {
        var map = ctx.Map;
        ModHarness.Switches();
        map.weatherManager.curWeather = WeatherDefOf.Clear;
        map.weatherManager.lastWeather = WeatherDefOf.Clear;
        Find.Selector.ClearSelection();
        ctx.Setup("Developer set clear weather; every switch off, so the raid arrives the vanilla way");

        // A yard with granite-block walls and a wooden floor, open to the sky so the pods land in view.
        var yard = Kit.Area(ctx, 19, 13);
        var wood = DefDatabase<TerrainDef>.GetNamed("WoodPlankFloor");
        var blocks = DefDatabase<ThingDef>.GetNamed("BlocksGranite");
        foreach (var c in yard.ContractedBy(1).Cells) map.terrainGrid.SetTerrain(c, wood);
        var gate = new IntVec3(yard.maxX, 0, yard.CenterCell.z);
        foreach (var c in yard.EdgeCells)
            if (c != gate) Kit.Place(ctx, ThingDefOf.Wall, c, Rot4.North, blocks, quiet: true);
        Kit.Place(ctx, ThingDefOf.Door, gate, Rot4.East, ThingDefOf.WoodLog, quiet: true);
        Kit.Place(ctx, "Table2x2c", new IntVec3(yard.minX + 3, 0, yard.maxZ - 3), null, ThingDefOf.WoodLog);
        Kit.Place(ctx, "Bed", new IntVec3(yard.minX + 2, 0, yard.minZ + 3), Rot4.North, ThingDefOf.WoodLog);
        Kit.Place(ctx, "Bed", new IntVec3(yard.minX + 4, 0, yard.minZ + 3), Rot4.North, ThingDefOf.WoodLog);
        Kit.Place(ctx, "Shelf", new IntVec3(yard.maxX - 3, 0, yard.maxZ - 1), Rot4.South, ThingDefOf.WoodLog);
        ctx.Setup("God-mode built a granite-block walled yard with a wooden floor, a door, a table, two beds and a shelf");

        var look = yard.CenterCell.ToVector3Shifted();
        Action frame = () => Find.CameraDriver.SetRootPosAndSize(look, 13f);
        frame();
        Find.TickManager.CurTimeSpeed = TimeSpeed.Normal;

        if (RunRecording.Enabled)
        {
            RunRecording.Ready();
            yield return Wait.Recorder();
        }
        frame();
        yield return Wait.Seconds(0.5, true);

        var parms = StorytellerUtility.DefaultParmsNow(IncidentCategoryDefOf.ThreatBig, map);
        parms.faction = RaidKit.Pirates;
        parms.points = 900f;
        parms.raidArrivalMode = PawnsArrivalModeDefOf.CenterDrop;
        parms.raidStrategy = RaidStrategyDefOf.ImmediateAttack;
        parms.spawnCenter = yard.CenterCell + new IntVec3(1, 0, 0);
        bool raided = parms.faction != null && IncidentDefOf.RaidEnemy.Worker.TryExecute(parms);
        frame();
        yield return Wait.Seconds(3.6, true);

        // The mod's own settings window over the landing pods, for a real screenshot of it. Needs --show-ui, since
        // recordings hide all GUI otherwise. The raid is already on the map, so ticking the switches now changes nothing in it.
        Find.TickManager.CurTimeSpeed = TimeSpeed.Paused;
        ModHarness.Switches(s => { s.blockDropPods = true; s.blockSieges = true; s.blockMechClusters = true; });
        float scale = Prefs.UIScale;
        bool tutor = Prefs.AdaptiveTrainingEnabled;
        Prefs.AdaptiveTrainingEnabled = false;
        foreach (var letter in Find.LetterStack.LettersListForReading.ToList()) Find.LetterStack.RemoveLetter(letter);
        // The window takes the left of the screen, so the camera moves west to keep the yard in view on the right.
        look += new Vector3(-11f, 0f, 0f);
        Dialog_ModSettings window = null;
        try
        {
            window = new Dialog_ModSettings(LoadedModManager.GetMod<LessAnnoyingRaidsMod>());
            Find.WindowStack.Add(window);
            // UI scale 2 so the window's text survives the shrink to a Workshop tile.
            Prefs.UIScale = 2f;
            // The rect was placed at the old scale, so it is placed again once the new scale is in, sized to its contents.
            yield return Wait.Frames(2);
            window.windowRect = new Rect(60f, 100f, 530f, 470f);
            // The game opens the Options window under mod settings; it moves off screen so only the mod's window shows.
            foreach (var options in Find.WindowStack.Windows.OfType<Dialog_Options>())
                options.windowRect = new Rect(-5000f, -5000f, options.windowRect.width, options.windowRect.height);
            frame();
            yield return Wait.Seconds(3.0);
            // Run without --record, the window stays up for hand-taken screenshots until it is closed.
            while (!RunRecording.Enabled && window.IsOpen) yield return Wait.Seconds(0.5);
        }
        finally
        {
            // Closing the window writes the test game's settings file; the batch end puts the original values back in it.
            ModHarness.SettingsFileTouched = true;
            window?.Close(false);
            Prefs.UIScale = scale;
            Prefs.AdaptiveTrainingEnabled = tutor;
        }

        ctx.Begin(Filmed).Observe("raided", raided).Observe("faction", parms.faction?.def.defName ?? "none")
            .Check(raided, "the drop pod raid was not sent");
    }
}
