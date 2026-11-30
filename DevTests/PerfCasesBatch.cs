using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RimWorld;
using RimWorldDevTests;
using Verse;
using static LessAnnoyingRaids.DevTests.RaidKit;

namespace LessAnnoyingRaids.DevTests;

// Targeted timing of the three patched paths (guide perf), run in the normal mod set with a Stopwatch. The shared `perf` batch
// gives the tick baseline separately. The spec sets no budget; the budgets below are this batch's own, stated per case: each
// is a small fraction of what a player would notice, since many mods load together.
public sealed class PerfCasesBatch : Batch
{
    private const string P = "lessannoyingraids.perf.";
    private const string CanUseWith = "perf.arrival-can-use-with", ScoreAt = "perf.get-score-at", CanFireNow = "perf.can-fire-now",
        AfterTiming = P + "darkness-after-timing", NoErrors = P + "no-mod-errors";

    public override string Id => "lessannoyingraids-perf";
    public override int SegmentCount => 1;

    public override IReadOnlyList<PlannedCase> Plan => new[]
    {
        new PlannedCase(CanUseWith, Levels.Mechanical, "PawnsArrivalModeWorker.CanUseWith with every raid switch ticked adds under 1 ms to one raid with a fallback"),
        new PlannedCase(ScoreAt, Levels.Mechanical, "InfestationCellFinder.GetScoreAt with the darkness rule ticked adds under 20 ms to a scan of a 250x250 map"),
        new PlannedCase(CanFireNow, Levels.Mechanical, "IncidentWorker.CanFireNow with the mech switch ticked adds under 1 ms to three storyteller passes over every incident"),
        new PlannedCase(AfterTiming, Levels.Mechanical, "after the loops above, the darkness rule still holds through the game's public callers (late inlining)"),
        new PlannedCase(NoErrors, Levels.Mechanical, "no error naming the mod logged during the batch"),
    };

    public override IEnumerable<Wait> Segment(int index, BatchContext ctx)
    {
        long modErrorsAtStart = CaseErrors.ModMark;
        ModHarness.SaveSettings();
        ModHarness.Switches();
        var map = ctx.Map;
        yield return Wait.Ticks(1);
        var fixture = DarknessKit.Build(ctx);
        yield return Wait.Ticks(10);
        yield return Wait.Frames(5);
        DarknessKit.Measure(fixture);

        // ---- CanUseWith: one raid's arrival-mode checks ---------------------------------------------------------------------
        {
            var c = ctx.Begin(CanUseWith);
            ModHarness.Switches(s => { s.blockDropPods = true; s.blockDropPodsInBase = true; s.blockSieges = true; s.blockSappers = true; s.blockBreachRaids = true; });
            var parms = Parms(map);
            var workers = DefDatabase<PawnsArrivalModeDef>.AllDefsListForReading.Select(d => d.Worker).ToList();
            var original = AccessTools.Method(typeof(PawnsArrivalModeWorker), nameof(PawnsArrivalModeWorker.CanUseWith));
            var cost = PerfTiming.PatchCost(original, () => { foreach (var w in workers) w.CanUseWith(parms); }, calls: 3000);
            // One call here is one pass over all arrival modes. A raid asks each strategy (about 8) for its modes (up to 7),
            // and a fallback repeats that up to 4 times: about 220 CanUseWith calls, or 20 passes of 11 modes.
            cost.Report(c, scale: 20, situation: $"one raid that needs the fallback, {workers.Count} modes per pass");
            double added = cost.AddedMsPerCall * 20;
            c.Expect("addedMsAtScale", "< 1 (this batch's own budget, not the spec's)").Check(added < 1.0, $"the patch adds {added:F3} ms to one raid");
        }

        // ---- GetScoreAt: one infestation scan of a 250x250 map --------------------------------------------------------------
        {
            var c = ctx.Begin(ScoreAt);
            // The game's score grids stay null until a scan has run once.
            try { InfestationCellFinder.TryFindCell(out _, map); } catch (Exception e) { c.Note("warm-up scan threw " + e.GetType().Name); }
            // A positive score for every cell, so the mod's glow lookup runs for every cell: the worst case.
            DarknessKit.InstallScoreDouble(Enumerable.Empty<IntVec3>(), everywhere: true);
            ModHarness.Switches(s => s.darknessRule = true);
            var original = AccessTools.Method(typeof(InfestationCellFinder), "GetScoreAt");
            var score = AccessTools.MethodDelegate<Func<IntVec3, Map, float>>(original);
            var cells = new CellRect(20, 20, 50, 50).Cells.Where(cell => cell.InBounds(map)).ToList();
            var cost = PerfTiming.PatchCost(original, () => { foreach (var cell in cells) score(cell, map); }, calls: 40);
            int scale = 62500 / Math.Max(1, cells.Count);
            // The game scores every cell once per infestation attempt: 250x250 = 62,500 cells, which is `scale` passes of this call.
            cost.Report(c, scale: scale, situation: $"one infestation scan of a 250x250 map ({cells.Count} cells per call)");
            double added = cost.AddedMsPerCall * scale;
            c.Expect("addedMsAtScale", "< 20 (this batch's own budget, not the spec's)").Check(added < 20.0, $"the patch adds {added:F3} ms to one map scan");
            ModHarness.RemoveDoubles();
        }

        // ---- CanFireNow: the storyteller's passes over every incident -------------------------------------------------------
        {
            var c = ctx.Begin(CanFireNow);
            ModHarness.Switches(s => s.blockMechClusters = true);
            var parms = StorytellerUtility.DefaultParmsNow(IncidentCategoryDefOf.ThreatBig, map);
            var workers = new List<IncidentWorker>();
            foreach (var def in DefDatabase<IncidentDef>.AllDefsListForReading)
            {
                if (def.Worker == null || !def.TargetAllowed(map)) continue;
                try { def.Worker.CanFireNow(parms); workers.Add(def.Worker); }
                catch (Exception) { c.Note("left out " + def.defName + ": CanFireNow threw with these parms before the mod's patch matters"); }
            }
            var original = AccessTools.Method(typeof(IncidentWorker), nameof(IncidentWorker.CanFireNow));
            // The base method caches its answer per tick, so the unpatched cost is small; the added cost is the postfix's own.
            var cost = PerfTiming.PatchCost(original, () => { foreach (var w in workers) w.CanFireNow(parms); }, calls: 400);
            cost.Report(c, scale: 3, situation: $"three storyteller passes over {workers.Count} incidents");
            double added = cost.AddedMsPerCall * 3;
            c.Expect("addedMsAtScale", "< 1 (this batch's own budget, not the spec's)").Check(added < 1.0, $"the patch adds {added:F3} ms to three storyteller passes");
        }

        // ---- The darkness rule once more, after thousands of calls ----------------------------------------------------------
        {
            var c = ctx.Begin(AfterTiming);
            DarknessKit.InstallScoreDouble(fixture.Interior.Cells);
            DarknessKit.CheckInfestationCells(c, fixture, draws: 20);
            DarknessKit.CheckHiveSpread(c, fixture, draws: 40);
            c.Conclude();
        }

        {
            var c = ctx.Begin(NoErrors);
            long errors = CaseErrors.ModMark - modErrorsAtStart;
            c.Observe("modErrors", errors);
            c.Check(errors == 0, errors + " error(s) naming the mod were logged during the batch");
        }
    }
}
