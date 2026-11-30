using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RimWorld;
using RimWorldDevTests;
using Verse;

namespace LessAnnoyingRaids.DevTests;

// A roofed room with one powered lamp: roofed, so the sky adds no light, and the lamp lights some cells above the 0.3 line
// and leaves the far cells below it. Glow is measured, never assumed, so the cases hold whatever the time of day.
public sealed class DarknessFixture
{
    public Map Map;
    public CellRect Interior;
    public List<IntVec3> Lit = new();
    public List<IntVec3> Dark = new();
    public IntVec3 HiveParent;
}

public static class DarknessKit
{
    public const float LitLine = 0.3f;

    // Cells the infestation score double rewards: the room's interior (see ScoreDouble).
    private static HashSet<IntVec3> doubleCells = new();
    private static bool doubleEverywhere;

    public static DarknessFixture Build(BatchContext ctx)
    {
        var area = Kit.Area(ctx, 27, 13);
        Kit.Room(ctx, area);
        var interior = area.ContractedBy(1);
        var lamp = Kit.Place(ctx, "StandingLamp", interior.CenterCell);
        Kit.HoldPower(ctx, lamp, true);
        return new DarknessFixture { Map = ctx.Map, Interior = interior };
    }

    // Call after a few ticks and frames, once the glow grid has taken the lamp.
    public static void Measure(DarknessFixture f)
    {
        f.Lit.Clear();
        f.Dark.Clear();
        foreach (var cell in f.Interior.Cells)
        {
            if (!cell.Walkable(f.Map)) continue;
            (f.Map.glowGrid.GroundGlowAt(cell) > LitLine ? f.Lit : f.Dark).Add(cell);
        }
        // A hive's parent at the dark cell nearest the light, so lit cells lie inside its spawn radius.
        var centre = f.Interior.CenterCell;
        f.HiveParent = f.Dark.Count > 0 ? f.Dark.OrderBy(c => c.DistanceToSquared(centre)).First() : IntVec3.Invalid;
    }

    public static bool Roofed(DarknessFixture f) => f.Interior.Cells.All(c => c.Roofed(f.Map));

    public static float Glow(DarknessFixture f, IntVec3 cell) => f.Map.glowGrid.GroundGlowAt(cell);

    // ---- A stand-in for the vanilla score ---------------------------------------------------------------------------------
    // InfestationCellFinder.GetScoreAt is 0 almost everywhere: it wants thick rock roof, mountain, depth and a colony
    // building within 30 cells. A postfix at Priority.First stands in for those rules and gives the fixture's cells a
    // positive score, so the mod's postfix at Priority.Last is the only thing that decides which of them count. The real
    // callers, InfestationCellFinder.TryFindCell and its location scan, run unchanged on top.
    public static void ScoreDouble(IntVec3 cell, ref float __result) =>
        __result = doubleEverywhere || doubleCells.Contains(cell) ? 10f : 0f;

    public static void InstallScoreDouble(IEnumerable<IntVec3> cells, bool everywhere = false)
    {
        doubleCells = cells.ToHashSet();
        doubleEverywhere = everywhere;
        var original = AccessTools.Method(typeof(InfestationCellFinder), "GetScoreAt");
        ModHarness.NewDouble("score").Patch(original, postfix: new HarmonyMethod(typeof(DarknessKit), nameof(ScoreDouble)) { priority = Priority.First });
    }

    public static float ScoreAt(IntVec3 cell, Map map) =>
        (float)AccessTools.Method(typeof(InfestationCellFinder), "GetScoreAt").Invoke(null, new object[] { cell, map });

    // ---- The two properties, checked through the game's public callers ----------------------------------------------------

    /// <summary>
    /// With the rule ticked, infestation cells found by TryFindCell are never lit; with it unticked, lit cells are found
    /// too. Returns the number of lit cells found unticked, which the caller's step needs to be above 0.
    /// </summary>
    public static void CheckInfestationCells(CaseScope c, DarknessFixture f, int draws)
    {
        var map = f.Map;
        ModHarness.Switches();
        var unticked = FindCells(map, draws);
        int litUnticked = unticked.Count(cell => Glow(f, cell) > LitLine);
        ModHarness.Switches(s => s.darknessRule = true);
        var ticked = FindCells(map, draws);
        int litTicked = ticked.Count(cell => Glow(f, cell) > LitLine);
        c.Observe("untickedFound", unticked.Count).Observe("untickedLit", litUnticked).Observe("tickedFound", ticked.Count).Observe("tickedLit", litTicked);
        c.Step(unticked.Count > 0 && litUnticked > 0, $"unticked, infestation cells include lit ones ({litUnticked} of {unticked.Count} found)");
        c.Step(ticked.Count > 0, $"ticked, infestation cells are still found ({ticked.Count} of {draws} tries)");
        c.Step(litTicked == 0, $"ticked, none of them is lit ({litTicked} of {ticked.Count})");
        // The same rule at the single-cell level, per cell, so a cell the random picks never reached is covered too.
        int wrong = 0;
        foreach (var cell in f.Lit) if (ScoreAt(cell, map) != 0f) wrong++;
        foreach (var cell in f.Dark) if (ScoreAt(cell, map) <= 0f) wrong++;
        c.Step(wrong == 0, $"ticked, every one of the {f.Lit.Count} lit cells scores 0 and every one of the {f.Dark.Count} dark cells keeps a positive score (wrong: {wrong})");
        ModHarness.Switches();
    }

    private static List<IntVec3> FindCells(Map map, int draws)
    {
        var found = new List<IntVec3>();
        for (int i = 0; i < draws; i++)
        {
            Rand.PushState(1000 + i);
            try
            {
                if (InfestationCellFinder.TryFindCell(out var cell, map) && cell.IsValid) found.Add(cell);
            }
            finally { Rand.PopState(); }
        }
        return found;
    }

    /// <summary>
    /// A hive spawns next to its parent through CompSpawnerHives.FindChildHiveLocation. Ticked, the cells it picks are
    /// never lit though lit cells are within reach; unticked, it picks lit cells too.
    /// </summary>
    public static void CheckHiveSpread(CaseScope c, DarknessFixture f, int draws)
    {
        var map = f.Map;
        var props = ThingDefOf.Hive.GetCompProperties<CompProperties_SpawnerHives>();
        var parent = f.HiveParent;
        int lit = f.Lit.Count(cell => cell.DistanceTo(parent) <= props.HiveSpawnRadius);
        c.Observe("hiveSpawnRadius", props.HiveSpawnRadius).Observe("litCellsInRadius", lit);
        c.Step(lit > 0, $"{lit} lit cells lie within the hive's spawn radius of the dark parent cell {parent}");
        ModHarness.Switches();
        var unticked = Spread(f, props, draws);
        int litUnticked = unticked.Count(cell => Glow(f, cell) > LitLine);
        ModHarness.Switches(s => s.darknessRule = true);
        var ticked = Spread(f, props, draws);
        int litTicked = ticked.Count(cell => Glow(f, cell) > LitLine);
        c.Observe("spreadUnticked", $"{unticked.Count} found, {litUnticked} lit").Observe("spreadTicked", $"{ticked.Count} found, {litTicked} lit");
        c.Step(litUnticked > 0, $"unticked, a hive spreads into lit cells ({litUnticked} of {unticked.Count})");
        c.Step(ticked.Count > 0, $"ticked, a hive still finds somewhere to spread ({ticked.Count} of {draws} tries)");
        c.Step(litTicked == 0, $"ticked, a hive in the dark never spreads into the lit cells next to it ({litTicked} of {ticked.Count})");
        ModHarness.Switches();
    }

    private static List<IntVec3> Spread(DarknessFixture f, CompProperties_SpawnerHives props, int draws)
    {
        var found = new List<IntVec3>();
        for (int i = 0; i < draws; i++)
        {
            Rand.PushState(2000 + i);
            try
            {
                var cell = CompSpawnerHives.FindChildHiveLocation(f.HiveParent, f.Map, ThingDefOf.Hive, props, ignoreRoofedRequirement: true, allowUnreachable: false);
                if (cell.IsValid) found.Add(cell);
            }
            finally { Rand.PopState(); }
        }
        return found;
    }
}
