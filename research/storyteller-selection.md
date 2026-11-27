# How the RimWorld storyteller picks incidents

Research for Incident Control (per-incident multiplier, per-category frequency, applied by Harmony patches, no def edits).

Verified: 2026-11-27 against RimWorld `1.7.5021 rev1365` (`E:\Steam\steamapps\common\RimWorld\Assembly-CSharp.dll`, decompiled with `ilspycmd -p`). 1.6 comparison against `Krafs.Rimworld.Ref` 1.6.4871; see "1.6 differences" for what that can and cannot prove.

## Sources and citation format

- Citations are `File.cs:line` in the decompiled 1.7 tree (namespace `RimWorld` unless noted, `Verse/` for Verse). Line numbers come from ilspycmd output and will shift with another decompiler version, so the method name is the durable anchor.
- XML citations are from `E:\Steam\steamapps\common\RimWorld\Data\Core\Defs\Storyteller\Storytellers.xml` (called `Storytellers.xml`) and the `*\Defs\...\Incidents_*.xml` files in each data folder.
- Nothing here comes from Incident Tweaker or any other mod.

## Question

In 1.7 (and where 1.6 differs), how does a storyteller go from a tick to a fired incident? How do the comps decide when to fire and which category; how is an incident chosen within a category; where should Harmony patch to apply a per-incident multiplier and a per-category frequency; why does an incident alone in its category, or fired by its own comp, ignore a weight multiplier; and what can "frequency" mean for a category.

## Answer in brief

1. Once per 1000 ticks, `Storyteller` asks every comp for `FiringIncident`s for every incident target, then calls `TryFire` on each. A comp, not a category, decides "when". The category only decides which pool of `IncidentDef`s a comp may draw from.
2. Most comps that draw from a category end in one weighting function, `StorytellerComp.IncidentChanceFinal`. It is `IncidentWorker.BaseChanceThisGame` times several situational factors. That is the natural per-incident multiplier hook.
3. Several comps never call it: threat-cycle raid generator (`ThreatsGenerator`), disease, biome-MTB incidents, deep-drill infestation, and every comp configured with a single fixed `incident`. A multiplier placed on `IncidentChanceFinal` does not reach those.
4. Weights are relative. A pool of one incident is returned whenever its weight is above zero, whatever the weight. Zero makes it unavailable.
5. "Frequency" has no single meaning. It is a cycle schedule for `OnOffCycle`/`RandomQuest`/`FactionInteraction`, a Poisson-style timer for the MTB comps, a share of one global timer for `RandomMain` (Randy), and a per-incident timer for the biome comp. Each needs a different knob.

## 1. Tick to fired incident

`Storyteller.StorytellerTick` (Storyteller.cs:213-224): ticks the queued-incident list every tick, then on `TicksGame % 1000 == 0` (and `DebugSettings.enableStoryteller`) loops `MakeIncidentsForInterval()` and calls `TryFire` on each result. `CheckInterval = 1000`, `IntervalsPerDay = 60` (Storyteller.cs:49-51).

`MakeIncidentsForInterval()` (Storyteller.cs:237-269):
- For each comp in `storytellerComps` calls the overload `MakeIncidentsForInterval(StorytellerComp, List<IIncidentTarget>)`.
- Then also drains `IIncidentMakerQuestPart`s of ongoing quests (Storyteller.cs:247-268), which is a second source of `FiringIncident`s not tied to any comp.

Comp overload (Storyteller.cs:271-306):
- Skips the comp if `GenDate.DaysPassedSinceSettleFloat <= comp.props.minDaysPassed` (273).
- Loops every target from `AllIncidentTargets` (maps, player caravans, the world; 70-91) and applies the comp's `allowedTargetTags` / `disallowedTargetTags` (277-297).
- Calls `comp.MakeIntervalIncidents(target)` per target. So each comp runs once per qualifying map/caravan/world every interval, and per-target state (`StoryState`) matters.
- Drops `ThreatBig` results when `difficulty.allowBigThreats` is false, and for 300000 ticks after an Anomaly "metal hell" closes (300).

Comps are instantiated from `StorytellerDef.comps` in `InitializeStorytellerComps` (137-150); `storytellerComp.props = def.comps[i]` shares the def's props object (relevant to the "mutate props" option below).

`TryFire` (Storyteller.cs:226-235): `fi.def.Worker.CanFireNow(fi.parms) && fi.def.Worker.TryExecute(fi.parms)`, then `StoryState.Notify_IncidentFired` and `lastIncidentTick`. Queued incidents (`IncidentQueue.IncidentQueueTick`, IncidentQueue.cs:59-82) also go through `TryFire`.

`FiringIncident` (FiringIncident.cs) is just `def`, `parms`, `source` comp.

Incidents that bypass the storyteller entirely call `Worker.TryExecute` directly and never reach `CanFireNow`/`TryFire`: abilities (`CompAbilityEffect_RaidEnemy`, `CompAbilityEffect_Infestation`), quest parts (`QuestPart_Incident.cs:68,75`, `QuestPart_RandomRaid.cs:107`), rituals, `ScenPart_CreateIncident.cs:112`, `FactionDialogMaker.cs:509`, royal aid permits.

## 2. Comps: when to fire, which category

`StorytellerComp.UsableIncidentsInCategory` (StorytellerComp.cs:39-68) builds the candidate pool: all `IncidentDef`s whose `category == cat` and whose `Worker.CanFireNow(parms)` is true (56-67). For categories with `IncidentCategoryDef.canUseAnomalyChance` (`ThreatSmall`, `ThreatBig` only, IncidentCategoryDefs.xml) and Anomaly active, a coin flip with `Find.Storyteller.AnomalyIncidentChanceNow` picks either the anomaly pool or the non-anomaly pool for the whole selection (47-55). `IncidentCategoryDef` itself has only `needsParmsPoints`, `tale`, `canUseAnomalyChance` (IncidentCategoryDef.cs): it has no frequency or weight. All timing lives in the comps.

How each comp decides to fire (1.7, Core `Storytellers.xml` for the numbers):

| Comp | Timing rule | Choice rule |
|---|---|---|
| `StorytellerComp_OnOffCycle` (OnOffCycle.cs:10-90) | `IncidentCycleUtility.IncidentCountThisInterval(target, compIndex, minDaysPassed, onDays, offDays, minSpacingDays, min, max, acceptFraction)`; deterministic seeded schedule (see below) | If `incident` set: that incident (77-83). Else `UsableIncidentsInCategory(...).TryRandomElementByWeight(IncidentChanceFinal)` (85). Special case `forceRaidEnemyBeforeDaysPassed` forces `RaidEnemy` (69-76) |
| `StorytellerComp_RandomQuest`, `_RandomEpicQuest` | Inherit OnOffCycle (RandomQuest.cs, RandomEpicQuest.cs); category `GiveQuest` | Single incident `GiveQuest_Random`; the real quest is picked later by `NaturalRandomQuestChooser` (RandomQuest.cs:7), not by incident weights |
| `StorytellerComp_RandomMain` (Randy) (RandomMain.cs:11-39) | One global timer: `Rand.MTBEventOccurs(mtbDays, 60000, 1000)` (18), Randy `mtbDays` 1.35 (Storytellers.xml:681) | `ChooseRandomCategory` (41-48): forced `ThreatBig` if `TicksGame - StoryState.LastThreatBigTick > maxThreatBigIntervalDays*60000` (43; Randy 13), else weighted `categoryWeights` (Storytellers.xml:686-693: Misc 3.5, ThreatBig 1.4, OrbitalVisitor 1.1, FactionArrival 2.4, ThreatSmall 0.6, ShipChunkDrop 0.22). Then `TrySelectRandomIncident`. If that finds nothing, the category is added to a skip list and another category is tried (24-38) |
| `StorytellerComp_CategoryMTB` (CategoryMTB.cs:10-25) | `Rand.MTBEventOccurs(mtbDays * mtbDaysFactorByDaysPassedCurve, ...)` (17); Cassandra/Phoebe `Misc` `mtbDays` 4.8 on home maps, 15 on world | `TrySelectRandomIncident(UsableIncidentsInCategory(...))` (20) |
| `StorytellerComp_CategoryIndividualMTBByBiome` (…ByBiome.cs:12-58) | Per incident: its own `IncidentDef.mtbDaysByBiome` entry for the target's biome, `/ caravan.Visibility` if `applyCaravanVisibility` (27-49); used for caravan/temp-map `Misc`, `ThreatSmall`, `ThreatBig` | No weighting at all: every incident in the category rolls independently (19-57). Home maps are not touched (allowedTargetTags) |
| `StorytellerComp_Disease` (Disease.cs:13-46) | `biome.diseaseMtbDays * difficulty.diseaseIntervalFactor` (32-33), x4 on caravans | `UsableIncidentsInCategory(...).TryRandomElementByWeight(biome.CommonalityOfDisease)` (41): `IncidentChanceFinal` is not used |
| `StorytellerComp_ThreatsGenerator` (ThreatsGenerator.cs comp 10-17 and static class 21-49) | `IncidentCycleUtility` with `parms.randSeed`, counts scaled by `difficulty.threatScale` (23-24). In Core only used for `Map_RaidBeacon` targets | `TryRandomElementByWeight(x.Worker.BaseChanceThisGame)` over `{RaidEnemy, MechCluster}` (38-40); `forced = true` on the parms (69). `IncidentChanceFinal` is not used |
| `StorytellerComp_FactionInteraction` (FactionInteraction.cs:10-31) | `IncidentCountThisInterval` with `onDays 60, offDays 0` and `min=max=baseIncidentsPerYear`, `acceptFraction = StorytellerUtility.AllyIncidentFraction` (22) | Fixed `Props.incident` (traders, visitors, travelers, raid-friendly, tribute collector) |
| `StorytellerComp_SingleMTB` (SingleMTB.cs:10-20), `_ShipChunkDrop` (25-36), `_MonolithMigration` etc. | MTB or fixed curve | Fixed incident, no weighting (ShipChunkDrop: its own MTB curve by game time) |
| `StorytellerComp_DeepDrillInfestation` (25-50) | MTB per usable drill, `deepDrillInfestationChanceFactor` | `TryRandomElement` (unweighted) over category `DeepDrillInfestation` (44) |
| `StorytellerComp_DissolutionTriggered` (9-24) | Event-driven (`Notify_DissolutionEvent`) | `Rand.Chance(IncidentChanceFinal(Props.incident, target))` (19): here `IncidentChanceFinal` is a probability, not a weight |
| `StorytellerComp_ClassicIntro` (11-62) | Fixed intervals 150, 204, 264, 324 | Weighted through `IncidentChanceFinal` for the 204/264/324 picks (31, 38, 51) |
| `StorytellerComp_Triggered`, `_SingleOnceFixed`, `_RefiringUniqueQuest`, `_ImportantQuest` etc. | Event or fixed day | Fixed incident |

OnOffCycle schedule (`IncidentCycleUtility.cs:14-85`): the on/off cycle length is `onDays + offDays` in 1000-tick intervals; for every cycle up to the current one, `GenerateHitList` seeds `Rand.Seed` from `Find.World.info.persistentRandomValue`, `target.ConstantRandSeed`, the comp's index in `storytellerComps` and the cycle number (30, 59), draws `RoundRandom(Rand.Range(min, max))` hit intervals inside the on-window, relaxes them to `minSpacingDays` (87-110), and thins them by `acceptFraction` only when it is below 1 (78-83). The current interval fires `count(hits == currentInterval)` incidents (40-49). This list is recomputed from scratch each interval, so the schedule is a pure function of seed and parameters: any change to those parameters must be deterministic in time or hits will be dropped or duplicated.

Which comps/categories each vanilla storyteller uses (Storytellers.xml): Cassandra (290-476) and Phoebe (478-663) have a `ThreatBig` and a `ThreatSmall` OnOffCycle (Cassandra 4.6 on/6.0 off, `ThreatBig` 1~2, `ThreatSmall` 0.2~1; Phoebe 8/8, 1~1), a home `Misc` CategoryMTB, `Disease` x2, `FactionInteraction` x4, biome comps for caravans, `RandomQuest`, an `OnOffCycle` with `incident = OrbitalTraderArrival` (Cassandra 464-470, Phoebe 651-655). Randy (665-802) replaces the threat/misc/orbital/faction/ship-chunk comps with one `RandomMain` and keeps `Disease`, `ThreatsGenerator` (raid beacon), `RaidFriendly` FactionInteraction, biome comps, quests. The abstract `BaseStoryteller` (4-288) adds DLC and endgame comps shared by all three.

## 3. Choosing within a category

All through `StorytellerComp` (StorytellerComp.cs):

- `IncidentChanceFinal(def, target)` (115-132) =
  `def.Worker.BaseChanceThisGame` (117)
  x `IncidentChanceFactor_CurrentPopulation` (118; `IncidentDef.chanceFactorByPopulationCurve`, 70-78)
  x `IncidentChanceFactor_PopulationIntent` (119; `populationEffect`, floored by `props.minIncChancePopulationIntentFactor`, 80-94)
  x `def.Worker.ChanceFactorNow(target)` (120; default 1, overridden by `IncidentWorker_FarmAnimalsWanderIn` and `IncidentWorker_Obelisk`)
  x a recency factor from `target.StoryState.RecentRandomIncidents` using `QuestTuning.RecentStoryWeightFactors = {0.01, 0.3, 0.5, 0.7, 0.9}` unless `def.ShouldIgnoreRecentWeighting` (121-130; that property is true for `Special` and `GiveQuest` categories or the private `ignoreRecentSelectionWeighting`, IncidentDef.cs:130-140),
  floored at 0 (131).
- `IncidentWorker.BaseChanceThisGame` (IncidentWorker.cs:18-28): `def.baseChanceWithRoyalty` if Royalty is active and it is >= 0, else `def.baseChance`. Virtual; `IncidentWorker_WastepackInfestation` overrides it as `base * difficulty.wastepackInfestationChanceFactor`.
- `TrySelectRandomIncident` (96-113): rolls `IncreasesPopChanceByPopIntentCurve.Evaluate(PopulationIntent)`; if hit, first tries only incidents with `populationEffect != None`, else only those with `None`; if that yields nothing it retries over all incidents. Each pass uses `RandomElementByWeightWithFallback(IncidentChanceFinal)`.
- The weighted pick (`Verse/GenCollection.cs`, `TryRandomElementByWeight` 488-566): sums weights, negative weights are logged and treated as 0, returns false when the total is 0. `RandomElementByWeightWithFallback` returns the supplied fallback (default null) in that case. There is no uniform fallback. The enumerator branch used for the lazy `Where` pool (528-566) is a one-pass reservoir pick that skips leading zero-weight items and returns the single remaining item for a pool of one.

`IncidentDef` fields that enter selection or availability: `baseChance` (16), `baseChanceWithRoyalty` (18, default -1), `populationEffect` (20), `chanceFactorByPopulationCurve` (51), `earliestDay`, `minPopulation`, `minRefireDays`, `minThreatPoints`/`maxThreatPoints`, biome/layer lists, `mtbDaysByBiome` (112, biome comp only). Availability is `IncidentWorker.CanFireNow` (IncidentWorker.cs:35-154, includes `ScenPart_DisableIncident`, difficulty `disabledWhen`, `FiredTooRecently`, game conditions that `preventIncidents`), then the per-subclass `CanFireNowSub`. The worker caches `CanFireNow` per tick (140-153), so its result can be stale across different parms within one tick; a Harmony postfix after the cache is unaffected.

Core `baseChance` examples (from the Data XML, parent defs not resolved): `ThreatBig`: RaidEnemy 7.4, Infestation 2.7, ManhunterPack 2.0, two crashed ship parts 2.0 each, AnimalInsanityMass 1.3, MechCluster 0.0 (used only by the generator, 0 in the weighted pool). `ThreatSmall` Core: only AnimalInsanitySingle 5 (plus Anomaly ones). `OrbitalVisitor`: OrbitalTraderArrival 3 only. `ShipChunkDrop`: one incident. `DeepDrillInfestation`: one. `GiveQuest`: `GiveQuest_Random` plus several zero-chance fixed quest incidents. Disease incidents carry no `baseChance`; their weight is `BiomeDef.CommonalityOfDisease`.

## 4. Why a lone or own-comp incident ignores a multiplier

Two separate mechanisms:

1. Lone in category. The pick is relative. With one candidate whose weight is above zero, both the list branch and the enumerator branch return it directly (GenCollection.cs:503-506 list branch, 528-566 enumerator branch), so a 0.2x or 5x weight is indistinguishable from 1x. A weight of 0 does remove it, because the total is 0 and the pick returns false (GenCollection.cs:508-511 list branch, 543-546 enumerator branch). Example: `OrbitalVisitor` and `ShipChunkDrop` in Randy's `RandomMain` category list, and `AnimalInsanitySingle` alone in Core `ThreatSmall`. Their rate is the category's rate, not their weight.
2. Fired by its own comp. Comps with a configured `incident` (OnOffCycle with `incident` at OnOffCycle.cs:77-83, FactionInteraction 25-27, SingleMTB 14-17, Triggered, SingleOnceFixed, ShipChunkDrop 29-31) never call a weighting function; they just call `Worker.CanFireNow`. Cassandra/Phoebe's `OrbitalTraderArrival` comp (Storytellers.xml:464-470) is this case. Its frequency is the comp's on/off cycle. Likewise the raid-beacon `ThreatsGenerator` bypasses `IncidentChanceFinal` and reads `BaseChanceThisGame` directly (ThreatsGenerator.cs:38-40), `Disease` uses biome commonality, `CategoryIndividualMTBByBiome` uses a per-incident timer, `DeepDrillInfestation` is unweighted.

A zero multiplier is the one value that always works through `IncidentChanceFinal`. A real "frequency" for such incidents has to scale their timer.

## 5. What "frequency" can mean per category

There is no category-level rate in the engine. For a category `C`:

- Cycle comps (`OnOffCycle`, `RandomQuest`, `FactionInteraction`, threat generator): the rate is incidents per cycle = `numIncidentsRange` x `acceptFraction`, per `onDays + offDays`. Scaling means changing those inputs in `IncidentCycleUtility.IncidentCountThisInterval`, thinning output, or changing props. The schedule is deterministic (section 2), and a hit whose pool is empty or whose incident cannot fire is lost for that cycle (OnOffCycle.cs:63-90 returns null; there is no retry).
- Raising a cycle count has a hard ceiling. In `GenerateHitList` (IncidentCycleUtility.cs:62-77) each retry clears `hits`; after 100 failed attempts to fit the hits with `minSpacingIntervals` it logs `ErrorOnce` and breaks with an empty list, so that whole cycle fires nothing. This is the same rule as `StorytellerCompProperties_OnOffCycle.ConfigErrors` (`minSpacingDays * numIncidentsRange.TrueMax > onDays * 0.9`, line 63). Cassandra's `ThreatBig` (1~2 hits, `minSpacingDays` 1.9, `onDays` 4.6) tops out at about 2.18 hits, so almost any increase rounds to 3 or more and can wipe the cycle. Any increase must clamp the scaled max to `onDays * 0.9 / minSpacingDays` or scale `minSpacingDays` down by the same factor.
- Cycle comps count is also shared between categories: Cassandra's threat cycle fires either `ThreatBig` or `ThreatSmall` from two independent comps; they are not one threat budget.
- MTB comps (`CategoryMTB`, `SingleMTB`, `Disease`, biome comps, deep drill): rate = 1 / mtb. `Rand.MTBEventOccurs` (Verse/Rand.cs:523-...) is a per-check probability of about `1000 / (mtb * 60000)`. Scaling means dividing `mtb`.
- `RandomMain`: one global timer, so categories compete. `categoryWeights` change the share, not the total. Increasing one category's weight lowers all others. Zeroing every incident in `ThreatBig` does not silence it: `ChooseRandomCategory` can force `ThreatBig` after `maxThreatBigIntervalDays` (43), but the empty pick moves on to another category (36-38), so the timer's event just becomes a different category.
- Whether to apply the per-category factor to absolute rate or to share is a product decision. For Randy only the share is natively adjustable.

A tempting uniform approach is to drop `FiringIncident`s of a category after the comp produces them (see recommendations). Its side effects: it only lowers the rate; it consumes the cycle slot or MTB roll; it never updates `StoryState.LastThreatBigTick` or `lastFireTicks` (Notify_IncidentFired is only called from `TryFire`, StoryState.cs:88-116), so Randy's forced-`ThreatBig` rule would keep forcing `ThreatBig` on every timer event after day 13 and each would be dropped at factor 0. That silences Randy's `RandomMain` comp entirely (misc events, traders, visitors, orbital traders, ship chunks); disease, quests, `RaidFriendly` and the raid-beacon generator are separate comps and keep firing. Vanilla avoids this trap for the difficulty setting because `allowBigThreats` is checked inside `CanFireNow` (IncidentWorker.cs:49): the pool is empty, so `RandomMain` skips the category (RandomMain.cs:36-38). That is a further reason to zero a category through availability or weight rather than by filtering output.

## 6. Recommended patch points

Per-incident multiplier (weighted pools):

1. Postfix `StorytellerComp.IncidentChanceFinal(IncidentDef def, IIncidentTarget target)` (protected, instance, non-virtual; `AccessTools.Method(typeof(StorytellerComp), "IncidentChanceFinal")`): `__result *= multiplier(def)`. It covers OnOffCycle (category branch), RandomMain, CategoryMTB, ClassicIntro and DissolutionTriggered (where the result is a probability and is capped by `Rand.Chance` at 1, so a multiplier above 1 only helps up to 100%). Keeps the recency, population, and intent factors intact. This is the main hook.
2. Alternative single hook: postfix the getter `IncidentWorker.BaseChanceThisGame`. It also covers `ThreatsGenerator` (raids on raid-beacon targets, ThreatsGenerator.cs:40, 54) and the debug table, but not `Disease`. Do not use both 1 and 2 on the same incident or the multiplier applies twice (IncidentChanceFinal reads `BaseChanceThisGame` at StorytellerComp.cs:117). Overrides that do not call base would escape it; the only 1.7 override found (`IncidentWorker_WastepackInfestation`) does call base.
3. `Disease`: multiplier would need `BiomeDef.CommonalityOfDisease` or a post-hoc filter; treat as out of scope or handle through category frequency.

Hard disable of an incident:
- Postfix `IncidentWorker.CanFireNow(IncidentParms)` returning false for disabled defs (public, non-virtual, IncidentWorker.cs:35). Covers every storyteller path including comps with a fixed `incident`, queued incidents, and `TryFire`. It does not stop direct `TryExecute` callers (abilities, quests, rituals, scenario), which is probably what players expect. Note `CanFireNow` is also used for `UsableIncidentsInCategory`, so a disabled incident drops out of the pool and others absorb its probability; in a cycle comp with a fixed disabled `incident` the slot is simply lost.
- Multiplier 0 in `IncidentChanceFinal` gives the same pool effect for weighted comps only.

Per-category frequency (pick one family; none is a single hook):
- Iterator caveat for all comp-level patches: `MakeIntervalIncidents` on OnOffCycle, FactionInteraction, CategoryMTB, RandomMain and Disease, and `Storyteller.MakeIncidentsForInterval(comp, targets)`, all use `yield`. A Harmony prefix, postfix or finalizer on the method only brackets building the enumerator; the body (including the `IncidentCountThisInterval` call at OnOffCycle.cs:50 and `Rand.MTBEventOccurs` at CategoryMTB.cs:17) runs later inside the caller's `foreach`. So a thread-static set in a prefix and cleared in a finalizer is already cleared when the body runs. To know which comp is running, patch the generated `MoveNext` (`AccessTools.EnumeratorMoveNext(...)`) with a transpiler, or use the options below that do not need to know.
- Cycle comps, decrease or increase: prefix `IncidentCycleUtility.IncidentCountThisInterval` to scale `minIncidents`/`maxIncidents` and (for decreases) `acceptFraction`, respecting the clamp above. The signature has no category and `ThreatsGenerator` shares it. `randSeedSalt` is `Find.Storyteller.storytellerComps.IndexOf(this)` for OnOffCycle and FactionInteraction (OnOffCycle.cs:50, FactionInteraction.cs:22), so it can map to the comp's `props` (and from there the category or incident). It is a weak key: `ThreatsGeneratorParams.randSeed` is a plain int that defaults to 0 and no vanilla XML sets it (`ThreatsGenerator.cs:24`), so it can equal a small comp index (0 is a non-cycle comp in Core, but modded or reordered lists could collide). A `MoveNext` transpiler on the specific comp is the robust way. The hit list is recomputed every interval from the same seed, so the multiplier must be a pure function of settings and target, never random per call.
- MTB comps, ranked: (1) transpile or patch the comp's `MoveNext` so its `Rand.MTBEventOccurs(mtb, ...)` call receives `mtb / factor` (never patch `Rand.MTBEventOccurs` itself unconditionally: it is global); (2) fallback only: edit the comp's `props.mtbDays` in memory. The comp's `props` is the def's own object (Storyteller.cs:144-145), so this edits defs in memory and breaks the project rule "patch behaviour, not defs". It would also need restoring and must never be saved.
- Output thinning (decrease only) as a uniform fallback: postfix `Storyteller.MakeIncidentsForInterval(StorytellerComp, List<IIncidentTarget>)` (public, iterator, resolve by parameter types) with `ref IEnumerable<FiringIncident> __result`; this is fine because it wraps the returned enumerable rather than bracketing the body. Drop items by `item.def.category` or `item.def` with probability `1 - factor`. Simple and vanilla when the mod is off, but has the Randy `ThreatBig` forcing flaw above and never boosts. For `RandomMain`, prefer scaling `categoryWeights` instead: a transpiler on `ChooseRandomCategory` (private, not an iterator) reading a factor in place of `cw.weight`, or a prefix/postfix that swaps `Props.categoryWeights[i].weight` for the duration of that one non-iterator call. The swap is restored inside the call but still touches the def's list in memory.
- Do not patch `TryFire` for frequency: it sits after `StoryState` and quest bookkeeping and catches unrelated forced incidents (e.g. `Dialog_ChooseNewWanderers` calls it directly).

## 1.6 differences

- `Krafs.Rimworld.Ref` 1.6.4871 is a reference assembly: its methods are `extern` with no bodies, so only signatures can be compared. Behaviour below is not verified for 1.6.
- Signatures match 1.7 for every method above: `StorytellerComp` has the same set of protected helpers (`UsableIncidentsInCategory` x2, `IncidentChanceFactor_CurrentPopulation`, `IncidentChanceFactor_PopulationIntent`, `TrySelectRandomIncident`, `IncidentChanceFinal`, virtual `GenerateParms`/`MakeIntervalIncidents`); `IncidentWorker.BaseChanceThisGame` (virtual getter), `ChanceFactorNow`, `CanFireNow`, `TryExecute`; `IncidentDef` has the same `baseChance`, `baseChanceWithRoyalty`, `ShouldIgnoreRecentWeighting`, `Worker`, `IsAnomalyIncident`; `IncidentCategoryDef` has `canUseAnomalyChance`; `IncidentCycleUtility.IncidentCountThisInterval` has the same nine parameters; both `Storyteller.MakeIncidentsForInterval` overloads exist (as iterator classes `...d__48`/`d__49`); the 1.6 and 1.7 sets of `StorytellerComp_*`/`StorytellerCompProperties_*` files are identical.
- No signature differences found in the types and members cited here. A property-aware check confirmed 1.6 already has `Storyteller.LastIncidentTick`, `AllIncidentTargets`, `QuestGiverTraderChanceNow`, `IncidentParms.PawnGroupCount`, the `RandomMain` space fields and the `IncidentDef` layer fields, so none of those is new in 1.7. A quick automated signature diff that skipped property accessors falsely reported some as 1.7-only; ignore that if you re-run one.

## Open uncertainties

- 1.6 bodies are inferred, not read. Confirm `IncidentChanceFinal` and `OnOffCycle.GenerateIncident` bodies in a 1.6 runtime check (log the debug table `DebugTablesIncidentChances`) before relying on identical weighting.
- Whether the in-memory `props` mutation survives `Storyteller.Notify_DefChanged` and storyteller switching (`InitializeStorytellerComps` rebuilds comps from the same def objects, Storyteller.cs:137-150, 330-333); mutation needs an explicit restore path.
- `OnOffCycle` determinism under changed counts: scaling `numIncidentsRange` changes `RoundRandom(Rand.Range(min, max))` and so the whole schedule of a running save. Mid-game setting changes can reshuffle or duplicate hits within the current cycle. Not tested.
- Whether mods add comps with their own selection logic is outside this research; patching `IncidentChanceFinal` still works for any comp that calls it.
- `Disease` category handling and `CaravanMeeting`/biome-MTB incidents were identified, but how Incident Control should expose them (weight versus mtb scaling) is a product choice.
- The anomaly-pool coin flip (StorytellerComp.cs:47-55) happens before weighting, so a multiplier on anomaly `ThreatSmall`/`ThreatBig` incidents only shifts weights inside the pool that was chosen, not the anomaly share.
- DLC-specific `Patches` folders were not inspected for additional storyteller comps; only Core `Storytellers.xml` defines comps in `Defs`.
