using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace LessAnnoyingRaids.DevTests;

// Raid setup shared by the cases. Raids are resolved through the game's public selection steps, ResolveRaidStrategy and
// TryResolveRaidArriveMode, which is where the mod's patches act; no raiders are spawned.
public static class RaidKit
{
    public static readonly string[] DropModes = { "EdgeDrop", "EdgeDropGroups", "CenterDrop", "RandomDrop" };
    public static readonly string[] InBaseModes = { "CenterDrop", "RandomDrop" };
    public static readonly string[] SiegeStrategies = { "Siege" };
    public static readonly string[] SapperStrategies = { "ImmediateAttackSappers" };
    public static readonly string[] BreachStrategies = { "ImmediateAttackBreaching", "ImmediateAttackBreachingSmart" };

    // High enough that siege, sappers and breaching have a positive selection weight (they are 0 below 500 to 700 points).
    public const float Points = 3000f;

    // The raiding faction. The 1.7 test world has no faction of def Pirate; it has PirateYttakin, PirateWaster and
    // OutlanderRoughPig, and not every one has the pawn kinds sappers and breaching need. Pick with every switch off.
    private static Faction chosen;

    public static Faction Pirates => chosen ?? Choose(Find.CurrentMap);

    // Each batch has its own colony and world, so the pick must not outlive it.
    public static void Forget() => chosen = null;

    public static Faction Choose(Map map)
    {
        var parms = new IncidentParms { target = map, points = Points };
        var all = new[] { SiegeStrategies, SapperStrategies, BreachStrategies }.SelectMany(x => x).ToList();
        var candidates = Find.FactionManager.AllFactionsListForReading
            .Where(f => !f.IsPlayer && !f.Hidden && f.def.humanlikeFaction && f.HostileTo(Faction.OfPlayer) && f.def.canSiege && f.def.techLevel >= TechLevel.Industrial)
            .ToList();
        chosen = candidates.FirstOrDefault(f =>
        {
            parms.faction = f;
            return all.All(n => DefDatabase<RaidStrategyDef>.GetNamedSilentFail(n)?.Worker.CanUseWith(parms, PawnGroupKindDefOf.Combat) == true);
        }) ?? candidates.FirstOrDefault();
        return chosen;
    }

    public static string FactionList() => string.Join(", ", Find.FactionManager.AllFactionsListForReading
        .Select(f => $"{f.def.defName}(hostile={f.HostileTo(Faction.OfPlayer)},hidden={f.Hidden},tech={f.def.techLevel})"));

    public static IncidentWorker_RaidEnemy Worker => (IncidentWorker_RaidEnemy)IncidentDefOf.RaidEnemy.Worker;

    public static PawnsArrivalModeDef Mode(string defName) => DefDatabase<PawnsArrivalModeDef>.GetNamed(defName);

    public static RaidStrategyDef Strategy(string defName) => DefDatabase<RaidStrategyDef>.GetNamed(defName);

    public static IncidentParms Parms(Map map, Faction faction = null, bool quest = false)
    {
        var parms = new IncidentParms { target = map, faction = faction ?? Pirates, points = Points };
        if (quest) parms.quest = Quest.MakeRaw();
        return parms;
    }

    // One raid's strategy and arrival mode. The seed makes a ticked run and an unticked run draw from the same random
    // numbers, so they differ only by the switches.
    public static (PawnsArrivalModeDef mode, RaidStrategyDef strategy) Draw(Map map, int seed, Faction faction = null, bool quest = false,
        RaidStrategyDef presetStrategy = null)
    {
        var parms = Parms(map, faction, quest);
        parms.raidStrategy = presetStrategy;
        Rand.PushState(seed);
        try
        {
            if (presetStrategy == null) Worker.ResolveRaidStrategy(parms, PawnGroupKindDefOf.Combat);
            Worker.TryResolveRaidArriveMode(parms);
        }
        finally
        {
            Rand.PopState();
        }
        return (parms.raidArrivalMode, parms.raidStrategy);
    }

    public static List<(PawnsArrivalModeDef mode, RaidStrategyDef strategy)> Draws(Map map, int count, bool quest = false,
        RaidStrategyDef presetStrategy = null, int firstSeed = 1) =>
        Enumerable.Range(firstSeed, count).Select(i => Draw(map, i, null, quest, presetStrategy)).ToList();

    public static int Count(IEnumerable<(PawnsArrivalModeDef mode, RaidStrategyDef strategy)> draws, params string[] modeNames) =>
        draws.Count(d => d.mode != null && modeNames.Contains(d.mode.defName));

    public static int CountStrategies(IEnumerable<(PawnsArrivalModeDef mode, RaidStrategyDef strategy)> draws, params string[] names) =>
        draws.Count(d => d.strategy != null && names.Contains(d.strategy.defName));

    public static string Names(IEnumerable<(PawnsArrivalModeDef mode, RaidStrategyDef strategy)> draws) =>
        string.Join(", ", draws.GroupBy(d => (d.mode?.defName ?? "none") + "/" + (d.strategy?.defName ?? "none"))
            .OrderByDescending(g => g.Count()).Select(g => g.Count() + "x " + g.Key));

    public static bool ModeUsable(string defName, IncidentParms parms) => Mode(defName).Worker.CanUseWith(parms);

    public static float StrategyWeight(string defName, Map map, Faction faction) =>
        Strategy(defName).Worker.SelectionWeightForFaction(map, faction, Points);
}
