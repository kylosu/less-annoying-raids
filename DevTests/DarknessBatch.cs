using System.Collections.Generic;
using RimWorldDevTests;
using Verse;

namespace LessAnnoyingRaids.DevTests;

// Hives only in the dark (spec: Darkness rule, and the Testing table row). Both private methods are checked through the game's
// public callers, so a call the JIT inlined past Harmony would show as a lit cell getting through.
public sealed class DarknessBatch : Batch
{
    private const string P = "lessannoyingraids.darkness.";
    private const string Fixture = P + "lamp-fixture", Cells = P + "infestation-cells", Spread = P + "hive-spread", NoErrors = P + "no-mod-errors";

    public override string Id => "lessannoyingraids-darkness";
    public override int SegmentCount => 1;

    public override IReadOnlyList<PlannedCase> Plan => new[]
    {
        new PlannedCase(Fixture, Levels.Mechanical, "canary: a roofed room whose lamp leaves some cells above 0.3 glow and some at or below it"),
        new PlannedCase(Cells, Levels.Mechanical, "ticked: infestation cells are found only in the dark part of the room; unticked, lit cells are found too"),
        new PlannedCase(Spread, Levels.Mechanical, "ticked: a hive in the dark never spreads into the lit cells next to it; unticked, it does"),
        new PlannedCase(NoErrors, Levels.Mechanical, "no error naming the mod logged during the batch"),
    };

    public override IEnumerable<Wait> Segment(int index, BatchContext ctx)
    {
        long modErrorsAtStart = CaseErrors.ModMark;
        ModHarness.SaveSettings();
        ModHarness.Switches();
        yield return Wait.Ticks(1);
        var fixture = DarknessKit.Build(ctx);
        yield return Wait.Ticks(10);
        yield return Wait.Frames(5);
        DarknessKit.Measure(fixture);

        {
            var c = ctx.Begin(Fixture);
            c.Observe("litCells", fixture.Lit.Count).Observe("darkCells", fixture.Dark.Count);
            c.Step(DarknessKit.Roofed(fixture), "the whole interior is roofed, so the sky adds no light");
            c.Step(fixture.Lit.Count >= 5, fixture.Lit.Count + " interior cells measure above 0.3 glow");
            c.Step(fixture.Dark.Count >= 5, fixture.Dark.Count + " interior cells measure at or below 0.3 glow");
            c.Conclude();
        }
        if (ctx.ResultOf(Fixture) != Results.Pass)
        {
            Kit.SkipRemaining(ctx, this, "the lamp fixture did not light the room as expected", CoverageReasons.SetupFailed);
            yield break;
        }

        {
            var c = ctx.Begin(Cells);
            DarknessKit.InstallScoreDouble(fixture.Interior.Cells);
            DarknessKit.CheckInfestationCells(c, fixture, draws: 30);
            c.Conclude();
        }

        {
            var c = ctx.Begin(Spread);
            DarknessKit.CheckHiveSpread(c, fixture, draws: 60);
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
