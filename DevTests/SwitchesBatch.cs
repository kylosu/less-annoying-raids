using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RimWorld;
using RimWorld.Planet;
using RimWorldDevTests;
using Verse;
using static LessAnnoyingRaids.DevTests.RaidKit;

namespace LessAnnoyingRaids.DevTests;

// Expected values: the Testing table in .scratch/less-annoying-raids/spec.md. Raids are resolved through the game's own selection
// steps (RaidKit), so the mod's patches act exactly where they do in play; nothing is spawned, except that the fallback case
// generates (and discards) one raid's pawns on an orbit map.
public sealed class SwitchesBatch : Batch
{
    private const string P = "lessannoyingraids.switches.";
    private const string Patches = P + "patches-attached", Fixture = P + "raid-fixture", DropPods = P + "drop-pods",
        InBase = P + "drop-pods-in-base", Strategies = P + "strategies", Quests = P + "quest-raids", Fallback = P + "fallback-orbit",
        Mech = P + "mech-clusters", Persist = P + "settings-persist", NoErrors = P + "no-mod-errors";

    public override string Id => "lessannoyingraids-switches";
    public override int SegmentCount => 1;

    public override IReadOnlyList<PlannedCase> Plan => new[]
    {
        new PlannedCase(Patches, Levels.Mechanical, "every patch method in the production assembly is attached to a game method"),
        new PlannedCase(Fixture, Levels.Mechanical, "canary: hostile pirates, every drop mode usable and every blocked strategy selectable with all switches off"),
        new PlannedCase(DropPods, Levels.Mechanical, "ticked: no drop mode in 20 raids and none usable; unticked: drop modes appear"),
        new PlannedCase(InBase, Levels.Mechanical, "ticked alone: edge drops still happen, CenterDrop and RandomDrop never"),
        new PlannedCase(Strategies, Levels.Mechanical, "each of sieges, sappers and breach raids, ticked alone, never appears in 20 raids and has weight 0"),
        new PlannedCase(Quests, Levels.Mechanical, "ticked blocks do not touch a quest raid: drop modes and blocked strategies still come up"),
        new PlannedCase(Fallback, Levels.Mechanical, "orbit map, every drop mode blocked: the raid still generates, no error, the dev log line names the ignored switch"),
        new PlannedCase(Mech, Levels.Mechanical, "ticked: CanFireNow false for a storyteller mech cluster and true when parms.quest is set"),
        new PlannedCase(Persist, Levels.Mechanical, "two complementary patterns of the seven checkboxes come back from the saved settings file"),
        new PlannedCase(NoErrors, Levels.Mechanical, "no error naming the mod logged during the batch"),
    };

    public override IEnumerable<Wait> Segment(int index, BatchContext ctx)
    {
        long modErrorsAtStart = CaseErrors.ModMark;
        ModHarness.SaveSettings();
        ModHarness.Switches();
        var map = ctx.Map;
        yield return Wait.Ticks(1);

        // ---- Patches --------------------------------------------------------------------------------------------------------
        {
            var c = ctx.Begin(Patches);
            var counts = Kit.PatchCounts(LessAnnoyingRaidsMod.HarmonyId);
            var expected = typeof(LessAnnoyingRaidsMod).Assembly.GetTypes()
                .Where(t => t.GetCustomAttributes(typeof(HarmonyPatch), false).Any())
                .SelectMany(t => new[] { "Prefix", "Postfix", "Finalizer", "Transpiler" }
                    .Where(n => t.GetMethod(n, System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static) != null)
                    .Select(n => t.FullName + "." + n))
                .ToList();
            c.Observe("patchMethodsDeclared", expected.Count).Observe("patchMethodsAttached", counts.Count);
            c.Step(expected.Count == 13, "the assembly declares the 13 patch methods of the spec (found " + expected.Count + ")");
            foreach (var name in expected)
                c.Step(counts.TryGetValue(name, out int n) && n >= 1, name.Replace("LessAnnoyingRaids.", "") + " is attached");
            c.Conclude();
        }

        // ---- Fixture --------------------------------------------------------------------------------------------------------
        var pirates = Choose(map);
        {
            var c = ctx.Begin(Fixture);
            var parms = Parms(map);
            c.Observe("pirates", pirates?.Name).Observe("points", Points).Observe("factions", FactionList());
            c.Step(pirates != null && pirates.HostileTo(Faction.OfPlayer), "the pirates are hostile to the colony");
            c.Step(pirates != null && pirates.def.canSiege, "the pirates can besiege");
            foreach (var mode in DropModes)
                c.Step(pirates != null && ModeUsable(mode, parms) && Mode(mode).Worker.GetSelectionWeight(parms) > 0f,
                    mode + " is usable with a positive weight when every switch is off");
            foreach (var name in SiegeStrategies.Concat(SapperStrategies).Concat(BreachStrategies))
            {
                var def = DefDatabase<RaidStrategyDef>.GetNamedSilentFail(name);
                c.Step(def != null && pirates != null && def.Worker.CanUseWith(parms, PawnGroupKindDefOf.Combat) && StrategyWeight(name, map, pirates) > 0f,
                    name + " is usable with a positive weight when every switch is off");
            }
            c.Conclude();
        }

        // ---- Block drop pod raids -------------------------------------------------------------------------------------------
        if (!ctx.SkipUnlessPassed(DropPods, Fixture))
        {
            var c = ctx.Begin(DropPods);
            ModHarness.Switches(s => s.blockDropPods = true);
            var parms = Parms(map);
            var ticked = Draws(map, 20);
            c.Note("Block drop pod raids is ticked");
            foreach (var mode in DropModes)
                c.Step(!ModeUsable(mode, parms) && Mode(mode).Worker.GetSelectionWeight(parms) == 0f, mode + " is not usable and has weight 0");
            c.Observe("tickedDraws", Names(ticked));
            c.Step(Count(ticked, DropModes) == 0, "none of 20 raids arrives by drop pod");
            c.Step(ticked.All(d => d.mode != null && d.strategy != null), "every one of the 20 raids still got an arrival mode and a strategy");
            ModHarness.Switches();
            var unticked = Draws(map, 60);
            c.Note("Block drop pod raids is unticked again");
            c.Observe("untickedDraws", Names(unticked));
            c.Step(Count(unticked, DropModes) > 0, "drop pod raids appear again (" + Count(unticked, DropModes) + " of 60)");
            c.Conclude();
        }

        // ---- Block drop pods inside the base --------------------------------------------------------------------------------
        if (!ctx.SkipUnlessPassed(InBase, Fixture))
        {
            var c = ctx.Begin(InBase);
            ModHarness.Switches(s => s.blockDropPodsInBase = true);
            var parms = Parms(map);
            c.Note("only Block drop pods inside the base is ticked");
            foreach (var mode in InBaseModes)
                c.Step(!ModeUsable(mode, parms), mode + " is not usable");
            c.Step(ModeUsable("EdgeDrop", parms) && ModeUsable("EdgeDropGroups", parms), "EdgeDrop and EdgeDropGroups are still usable");
            var draws = Draws(map, 60);
            c.Observe("draws", Names(draws));
            c.Step(Count(draws, InBaseModes) == 0, "none of 60 raids drops into the base");
            c.Step(Count(draws, "EdgeDrop", "EdgeDropGroups") > 0, "raids still drop at the edge (" + Count(draws, "EdgeDrop", "EdgeDropGroups") + " of 60)");
            c.Conclude();
        }

        // ---- Block sieges, sappers, breach raids ----------------------------------------------------------------------------
        if (!ctx.SkipUnlessPassed(Strategies, Fixture))
        {
            var c = ctx.Begin(Strategies);
            var rows = new (string label, Action<LessAnnoyingRaidsSettings> tick, string[] names)[]
            {
                ("Block sieges", s => s.blockSieges = true, SiegeStrategies),
                ("Block sappers", s => s.blockSappers = true, SapperStrategies),
                ("Block breach raids", s => s.blockBreachRaids = true, BreachStrategies),
            };
            foreach (var (label, tick, names) in rows)
            {
                ModHarness.Switches(tick);
                var parms = Parms(map);
                c.Note(label + " is ticked");
                foreach (var name in names)
                    c.Step(StrategyWeight(name, map, pirates) == 0f && !Strategy(name).Worker.CanUseWith(parms, PawnGroupKindDefOf.Combat), name + " has weight 0 and is not usable");
                var draws = Draws(map, 20);
                c.Observe(label, Names(draws));
                c.Step(CountStrategies(draws, names) == 0, "none of 20 raids uses " + string.Join(" or ", names));
                c.Step(draws.All(d => d.strategy != null && d.mode != null), "all 20 raids still got a strategy and an arrival mode");
            }
            ModHarness.Switches();
            var all = Draws(map, 120);
            c.Observe("untickedDraws", Names(all));
            foreach (var (label, _, names) in rows)
                c.Note(label + " unticked: " + CountStrategies(all, names) + " of 120 raids use " + string.Join(" or ", names) + " (weights above 0 are a step of the canary)");
            c.Conclude();
        }

        // ---- Quest raids ----------------------------------------------------------------------------------------------------
        if (!ctx.SkipUnlessPassed(Quests, Fixture))
        {
            var c = ctx.Begin(Quests);
            ModHarness.Switches(s => { s.blockDropPods = true; s.blockSieges = true; s.blockSappers = true; s.blockBreachRaids = true; });
            c.Note("Block drop pod raids, sieges, sappers and breach raids are ticked");
            var storyteller = Parms(map);
            var quest = Parms(map, quest: true);
            c.Step(!ModeUsable("CenterDrop", storyteller), "a storyteller raid cannot use CenterDrop");
            c.Step(ModeUsable("CenterDrop", quest), "a quest raid (parms.quest set) can use CenterDrop");
            var immediate = Strategy("ImmediateAttack");
            var questModes = Draws(map, 60, quest: true, presetStrategy: immediate);
            c.Observe("questModes", Names(questModes));
            c.Step(Count(questModes, DropModes) > 0, "a quest raid arrives by drop pod (" + Count(questModes, DropModes) + " of 60)");
            var normalModes = Draws(map, 60, presetStrategy: immediate);
            c.Step(Count(normalModes, DropModes) == 0, "the same draws for a storyteller raid never do");
            var blocked = SiegeStrategies.Concat(SapperStrategies).Concat(BreachStrategies).ToArray();
            var questStrategies = Draws(map, 300, quest: true);
            var normalStrategies = Draws(map, 300);
            c.Observe("questStrategies", Names(questStrategies));
            c.Step(CountStrategies(questStrategies, blocked) > 0, "a quest raid picks a siege, sapper or breach strategy (" + CountStrategies(questStrategies, blocked) + " of 300)");
            c.Step(CountStrategies(normalStrategies, blocked) == 0, "storyteller raids never do");
            c.Step(!RaidFallback.IgnoreArrivalSwitches && !RaidFallback.IgnoreStrategySwitches, "no relaxation flag is left set afterwards");
            c.Conclude();
        }

        // ---- Fallback -------------------------------------------------------------------------------------------------------
        if (!ctx.SkipUnlessPassed(Fallback, Fixture))
            foreach (var wait in FallbackCase(ctx, map)) yield return wait;

        // ---- Mech clusters --------------------------------------------------------------------------------------------------
        MechCase(ctx, map);

        // ---- Settings -------------------------------------------------------------------------------------------------------
        PersistCase(ctx);

        {
            var c = ctx.Begin(NoErrors);
            long errors = CaseErrors.ModMark - modErrorsAtStart;
            c.Observe("modErrors", errors);
            c.Check(errors == 0, errors + " error(s) naming the mod were logged during the batch");
        }
    }

    private IEnumerable<Wait> FallbackCase(BatchContext ctx, Map colonyMap)
    {
        if (!ModsConfig.OdysseyActive)
        {
            ctx.Begin(Fallback).EnvironmentUnavailable("the orbit map needs Odyssey");
            yield break;
        }
        var c = ctx.Begin(Fallback);
        Map orbit = null;
        string problem = null;
        try
        {
            if (!Find.WorldGrid.TryGetFirstLayerOfDef(PlanetLayerDefOf.Orbit, out var layer)) problem = "the world has no orbit layer";
            else
            {
                var tile = new PlanetTile(0, layer);
                var parentDef = DefDatabase<WorldObjectDef>.GetNamed("Space");
                orbit = GetOrGenerateMapUtility.GetOrGenerateMap(tile, new IntVec3(60, 1, 60), parentDef);
                ModHarness.TrackOrbit(Find.WorldObjects.MapParentAt(tile));
                if (orbit == null) problem = "the orbit map was not generated";
            }
        }
        catch (Exception e)
        {
            problem = "orbit map generation threw " + e.GetType().Name + ": " + e.Message;
        }
        if (problem != null)
        {
            c.SetupFailed(problem);
            yield break;
        }
        ctx.Setup($"Developer generated an orbit map {orbit.Size} at {orbit.Tile} through GetOrGenerateMap with the Space world object");
        yield return Wait.Ticks(1);

        var pirates = Pirates;
        var worker = Worker;
        c.Note("on an orbit map walking in is impossible, so only drop modes can fit");
        ModHarness.Switches();
        var baseline = Draws(orbit, 20);
        c.Observe("baseline", Names(baseline));
        if (!c.Step(baseline.All(d => d.mode != null && DropModes.Contains(d.mode.defName)), "with every switch off, 20 orbit raids all arrive by drop pod"))
        {
            c.SetupFailed("the orbit map does not restrict raids to drop modes: " + Names(baseline));
            ModHarness.RemoveOrbit();
            yield break;
        }

        ModHarness.Switches(s => { s.blockDropPods = true; s.blockSieges = true; s.blockSappers = true; s.blockBreachRaids = true; });
        ModHarness.SetDevMode(true);
        c.Note("Block drop pod raids, sieges, sappers and breach raids are ticked, dev mode on");
        var seen = new HashSet<LogMessage>(Log.Messages);
        long errorsBefore = CaseErrors.Mark;
        var parms = Parms(orbit);
        List<Pawn> pawns = null;
        bool generated = false;
        string thrown = null;
        try { generated = worker.TryGenerateRaidInfo(parms, out pawns, debugTest: true); }
        catch (Exception e) { thrown = e.GetType().Name + ": " + e.Message; }
        var lines = Log.Messages.Where(m => !seen.Contains(m) && (m.text ?? "").Contains("[Less Annoying Raids]")).Select(m => m.text).ToList();
        c.Observe("raid", $"{parms.raidArrivalMode?.defName}/{parms.raidStrategy?.defName}").Observe("logLines", lines.Count);
        foreach (var line in lines) c.Evidence(line);
        c.Step(thrown == null, "generating the raid threw nothing" + (thrown != null ? " (" + thrown + ")" : ""));
        c.Step(generated && pawns != null && pawns.Count > 0, "the raid still generates, with " + (pawns?.Count ?? 0) + " raiders");
        c.Step(CaseErrors.Mark == errorsBefore, "no error was logged, so vanilla's defaulting error never fired");
        c.Step(parms.raidArrivalMode != null && DropModes.Contains(parms.raidArrivalMode.defName), "it arrives by drop pod: " + parms.raidArrivalMode?.defName);
        var blockedStrategies = SiegeStrategies.Concat(SapperStrategies).Concat(BreachStrategies);
        c.Step(parms.raidStrategy != null && !blockedStrategies.Contains(parms.raidStrategy.defName), "the strategy is still an allowed one: " + parms.raidStrategy?.defName);
        string dropLabel = "LessAnnoyingRaids_BlockDropPods".Translate().ToString();
        c.Step(lines.Count >= 1 && lines.Any(l => l.Contains(dropLabel)), "the dev log line names the ignored switch \"" + dropLabel + "\"");
        foreach (var key in new[] { "LessAnnoyingRaids_BlockSieges", "LessAnnoyingRaids_BlockSappers", "LessAnnoyingRaids_BlockBreachRaids" })
            c.Step(!lines.Any(l => l.Contains(key.Translate().ToString())), "the line does not name the strategy switch " + key.Replace("LessAnnoyingRaids_", ""));
        c.Step(!RaidFallback.IgnoreArrivalSwitches && !RaidFallback.IgnoreStrategySwitches, "no relaxation flag is left set afterwards");
        if (pawns != null)
            foreach (var pawn in pawns) Find.WorldPawns.PassToWorld(pawn, PawnDiscardDecideMode.Discard);

        ModHarness.SetDevMode(false);
        var after = Draws(colonyMap, 20);
        c.Step(Count(after, DropModes) == 0, "the next raid on the colony map still blocks drop pods, so the relaxation did not leak");
        ModHarness.RemoveOrbit();
        ModHarness.Switches();
        c.Conclude();
    }

    private void MechCase(BatchContext ctx, Map map)
    {
        var def = DefDatabase<IncidentDef>.GetNamedSilentFail("MechCluster");
        if (def == null || !ModsConfig.RoyaltyActive)
        {
            ctx.Begin(Mech).EnvironmentUnavailable("MechCluster comes from Royalty");
            return;
        }
        var c = ctx.Begin(Mech);
        ModHarness.Switches();
        var worker = def.Worker;
        bool forced = false;
        IncidentParms Make() { var p = StorytellerUtility.DefaultParmsNow(def.category, map); p.points = Math.Max(p.points, 1500f); p.forced = forced; return p; }
        var plain = Make();
        if (!worker.CanFireNow(plain))
        {
            // A day-0 colony fails some storyteller gate (the point is that the mod's answer changes, not why vanilla's is false).
            forced = true;
            c.Note("a day-0 colony fails a storyteller gate for this incident unticked, so the parms are forced; the mod's patch ignores that flag");
            plain = Make();
        }
        c.Observe("points", plain.points).Observe("mechanoidFaction", Faction.OfMechanoids?.Name ?? "none")
            .Observe("allowBigThreats", Find.Storyteller.difficulty.allowBigThreats).Observe("daysSinceSettle", GenDate.DaysPassedSinceSettle)
            .Observe("firedTooRecently", worker.FiredTooRecently(map));
        if (!c.Step(worker.CanFireNow(plain), "unticked, the storyteller's mech cluster can fire"))
        {
            c.SetupFailed("the mech cluster cannot fire on this colony even with the switch off");
            return;
        }
        ModHarness.Switches(s => s.blockMechClusters = true);
        c.Note("Block mech clusters is ticked");
        c.Step(!worker.CanFireNow(Make()), "a storyteller mech cluster cannot fire");
        var quest = Make();
        quest.quest = Quest.MakeRaw();
        c.Step(worker.CanFireNow(quest), "a quest's mech cluster (parms.quest set) can fire");
        var other = DefDatabase<IncidentDef>.AllDefs.FirstOrDefault(d => d != def && d.category == def.category && d.Worker != null && d.Worker.GetType() != typeof(IncidentWorker_MechCluster)
            && d.TargetAllowed(map));
        if (other != null)
        {
            ModHarness.Switches();
            bool baseline = other.Worker.CanFireNow(Make());
            ModHarness.Switches(s => s.blockMechClusters = true);
            c.Step(other.Worker.CanFireNow(Make()) == baseline, other.defName + " is unaffected (" + baseline + " either way)");
        }
        ModHarness.Switches();
        c.Conclude();
    }

    private void PersistCase(BatchContext ctx)
    {
        var c = ctx.Begin(Persist);
        var mod = LoadedModManager.GetMod<LessAnnoyingRaidsMod>();
        var patterns = new[] { new[] { true, false, true, false, true, false, true }, new[] { false, true, false, true, false, true, false } };
        foreach (var pattern in patterns)
        {
            ModHarness.WriteSwitches(ModHarness.Settings, pattern);
            mod.WriteSettings();
            ModHarness.SettingsFileTouched = true;
            // Change the live values, so only the file can supply the pattern.
            ModHarness.WriteSwitches(ModHarness.Settings, pattern.Select(v => !v).ToArray());
            var read = LoadedModManager.ReadModSettings<LessAnnoyingRaidsSettings>(mod.Content.FolderName, mod.GetType().Name);
            var back = ModHarness.ReadSwitches(read);
            string text = string.Join("", pattern.Select(v => v ? "1" : "0"));
            c.Step(back.SequenceEqual(pattern), "pattern " + text + " comes back from the settings file as " + string.Join("", back.Select(v => v ? "1" : "0")));
        }
        ModHarness.Switches();
        c.Conclude();
    }
}
