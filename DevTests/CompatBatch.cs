using System.Collections.Generic;
using System.Linq;
using RimWorld;
using RimWorld.Planet;
using RimWorldDevTests;
using Verse;
using static LessAnnoyingRaids.DevTests.RaidKit;

namespace LessAnnoyingRaids.DevTests;

// The settings page, and raid generation with a switch ticked. Runs in the default set and in the unmapped `vee` set
// (`run lessannoyingraids-compat --mods vee`) for the Vanilla Events Expanded check.
public sealed class CompatBatch : Batch
{
    private const string P = "lessannoyingraids.compat.";
    private const string PageOpens = P + "settings-page-opens", RaidsGenerate = P + "raids-generate", NoErrors = P + "no-mod-errors";

    public override string Id => "lessannoyingraids-compat";
    public override int SegmentCount => 1;

    public override IReadOnlyList<PlannedCase> Plan => new[]
    {
        new PlannedCase(PageOpens, Levels.PlayerWorkflow, "the settings page opens and draws with every switch ticked and with none, with no error"),
        new PlannedCase(RaidsGenerate, Levels.Mechanical, "raids still generate in full with a switch ticked, and the drop pod switch still blocks"),
        new PlannedCase(NoErrors, Levels.Mechanical, "no error naming the mod logged during the batch"),
    };

    public override IEnumerable<Wait> Segment(int index, BatchContext ctx)
    {
        long modErrorsAtStart = CaseErrors.ModMark;
        ModHarness.SaveSettings();
        ModHarness.Switches();
        var map = ctx.Map;
        yield return Wait.Ticks(1);

        // ---- Settings page --------------------------------------------------------------------------------------------------
        {
            var c = ctx.Begin(PageOpens);
            var mod = LoadedModManager.GetMod<LessAnnoyingRaidsMod>();
            long errorsBefore = CaseErrors.Mark;
            foreach (bool all in new[] { true, false })
            {
                ModHarness.WriteSwitches(ModHarness.Settings, Enumerable.Repeat(all, 7).ToArray());
                var dialog = new Dialog_ModSettings(mod);
                Find.WindowStack.Add(dialog);
                var drawn = Wait.Frames(6);
                yield return drawn;
                c.Step(Find.WindowStack.IsOpen(dialog), "the settings page is open with " + (all ? "every switch ticked" : "no switch ticked"));
                dialog.Close();
                ModHarness.SettingsFileTouched = true;
                yield return Wait.Frames(2);
                c.Step(!Find.WindowStack.IsOpen(dialog), "and closes again");
            }
            c.Step(CaseErrors.Mark == errorsBefore, "no error was logged while it drew");
            ModHarness.Switches();
            c.Conclude();
        }

        // ---- Raids ----------------------------------------------------------------------------------------------------------
        {
            var c = ctx.Begin(RaidsGenerate);
            long errorsBefore = CaseErrors.Mark;
            ModHarness.Switches(s => s.blockDropPods = true);
            var worker = Worker;
            int made = 0, dropped = 0;
            for (int i = 0; i < 6; i++)
            {
                var parms = Parms(map);
                Verse.Rand.PushState(3000 + i);
                List<Pawn> pawns = null;
                bool ok;
                try { ok = worker.TryGenerateRaidInfo(parms, out pawns, debugTest: true); }
                finally { Verse.Rand.PopState(); }
                if (ok && pawns != null && pawns.Count > 0) made++;
                if (parms.raidArrivalMode != null && DropModes.Contains(parms.raidArrivalMode.defName)) dropped++;
                if (pawns != null) foreach (var pawn in pawns) Find.WorldPawns.PassToWorld(pawn, PawnDiscardDecideMode.Discard);
            }
            c.Observe("raidsGenerated", made).Observe("dropPodRaids", dropped);
            c.Step(made == 6, $"{made} of 6 raids generated with raiders");
            c.Step(dropped == 0, $"none of them arrives by drop pod ({dropped})");
            c.Step(CaseErrors.Mark == errorsBefore, "no error was logged");
            ModHarness.Switches();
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
