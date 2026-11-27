# Research: how raids pick faction, arrival mode and strategy

Verified 2026-11-27 against RimWorld 1.7.5021 rev1365 (`E:/Steam/steamapps/common/RimWorld/Assembly-CSharp.dll`, decompiled with `ilspycmd`; shipped XML under `Data/<Core|Royalty|Biotech|Ideology|Anomaly|Odyssey>`). 1.6 comparison is against `Krafs.Rimworld.Ref` 1.6.4871, which has no method bodies, so 1.6 *signatures* were compared and 1.6 *behaviour* was not. Incident Tweaker was not consulted.

## Question

How do raids pick their faction, `PawnsArrivalModeDef` and `RaidStrategyDef` in 1.7 (and where does 1.6 differ)? Which methods should Incident Control patch to filter options and weight factions? Does edge walk-in + immediate attack fit every faction and map? How are siege, sappers and drop pods represented? Which raids bypass this path, and how do we tell a quest raid?

## Short answer

- All "normal" raids are `RimWorld.IncidentDef`s `RaidEnemy` (`IncidentWorker_RaidEnemy`) and `RaidFriendly` (`IncidentWorker_RaidFriendly`), both subclasses of `IncidentWorker_Raid`. Faction, strategy and arrival mode are three separate steps in `IncidentWorker_Raid.TryGenerateRaidInfo`, in that order: faction, then strategy, then arrival mode. Each step is skipped when the incoming `IncidentParms` already carries a value, which is how quests and scripted raids bypass selection.
- The three chokepoints are `IncidentWorker_RaidEnemy.TryResolveRaidFaction`, `IncidentWorker_RaidEnemy.ResolveRaidStrategy` and `IncidentWorker_Raid.TryResolveRaidArriveMode`. The 1.6 reference assembly has the same signatures for all of them.
- Edge walk-in + immediate attack (`EdgeWalkIn` + `ImmediateAttack`) is **not** valid everywhere: it fails for Mechanoids (ImmediateAttack weight 0), for drop-only factions (Odyssey Salvagers, Traders Guild), and on orbital maps and any map where `Map.CanEverExit` is false.
- `parms.forced` is **not** a quest marker. The vanilla storyteller's threat generator also sets it. Use `parms.quest != null` at fire time, and `QuestGen.Working` at quest-generation time.

## 1. Where each choice is made

`IncidentWorker_Raid.TryGenerateRaidInfo(IncidentParms parms, out List<Pawn> pawns, bool debugTest = false)` is the whole pipeline (called from `IncidentWorker_Raid.TryExecuteWorker`):

1. `ResolveRaidPoints(parms)`.
2. `TryResolveRaidFaction(parms)` (protected abstract; returns false and aborts the raid on failure).
3. `ResolveRaidStrategy(parms, groupKind)` (public abstract).
4. `if (parms.raidArrivalMode == null && !TryResolveRaidArriveMode(parms)) return false;`
5. `ResolveRaidAgeRestriction`, then `raidStrategy.Worker.TryGenerateThreats`, `raidArrivalMode.Worker.TryResolveRaidSpawnCenter`, `AdjustedRaidPoints`, `SpawnThreats` or `PawnGroupMakerUtility.GeneratePawns` + `raidArrivalMode.Worker.Arrive`.

`TryExecuteWorker` then calls `parms.raidStrategy.Worker.MakeLords(parms, pawns)` (skipped when `parms.controllerPawn` is a player-faction pawn).

### 1.1 Faction

`IncidentWorker_RaidEnemy.TryResolveRaidFaction(IncidentParms)`:

- Returns true immediately when `parms.faction` is already set, hostile to the player, and (not `deactivated` or `parms.forced`). Preset factions are never filtered.
- Otherwise calls `PawnGroupMakerUtility.TryGetRandomFactionForCombatPawnGroupWeighted(parms, out parms.faction, validator: f => FactionCanBeGroupSource(f, parms), allowNonHostileToPlayer: true, allowHidden: true, allowDefeated: true)`. If that fails, it retries with `FactionCanBeGroupSource(f, parms, desperate: true)`.
- The weighted picker builds `UsableFactions(points, ...)` (not hidden/temporary/defeated unless allowed, has a Combat `PawnGroupMaker`, `!def.raidsForbidden`, points >= `MinPointsToGeneratePawnGroup(Combat)`, passes the validator), then `TryRandomElementByWeight(f => f.def.RaidCommonalityFromPoints(points) * (f == target.StoryState.lastRaidFaction ? 0.4f : 1f))`.
- `FactionDef.RaidCommonalityFromPoints(float)` returns 1 when the curve is null or points < 0, else evaluates `raidCommonalityFromPointsCurve`.

`FactionCanBeGroupSource(Faction f, IncidentParms parms, bool desperate = false)` is `public virtual` on `IncidentWorker_PawnsArrive` and overridden by `IncidentWorker_RaidEnemy` (hostile, not deactivated, `earliestRaidDays`, `raidArrivalLayerWhitelist/Blacklist`, and at least one `RaidStrategyDef` usable with that faction) and `IncidentWorker_RaidFriendly` (ally, not hidden, `ImmediateAttackFriendly` usable). The base checks player/defeated/temporary, temperature, a settlement on the layer, and `arrivalLayerWhitelist/Blacklist`.

It is also used by `IncidentWorker_PawnsArrive.CanFireNowSub`: when `parms.faction == null`, `CandidateFactions(parms).Any()` decides whether the incident can fire at all. So a patch that rejects a faction here is also seen by `CanFireNow`, and removing every faction makes the whole raid incident unavailable so the storyteller picks something else (clean). A preset faction short-circuits `CanFireNowSub` to true.

`IncidentWorker_RaidFriendly.TryResolveRaidFaction` picks `CandidateFactions(parms).RandomElementByWeight(fac => fac.PlayerGoodwill + 120.00001f)` unless `parms.faction` is set. `ResolveRaidStrategy` there is just `ImmediateAttackFriendly`.

### 1.2 Raid strategy

`IncidentWorker_RaidEnemy.ResolveRaidStrategy(IncidentParms parms, PawnGroupKindDef groupKind)`:

- No-op when `parms.raidStrategy != null`.
- Else `DefDatabase<RaidStrategyDef>.AllDefs.Where(CanUseStrategy).TryRandomElementByWeight(d => d.Worker.SelectionWeightForFaction(map, parms.faction, parms.points), out parms.raidStrategy)`. `CanUseStrategy` = `def.Worker.CanUseWith(parms, groupKind)` and (if `parms.raidArrivalMode == null`) at least one of `def.arriveModes` passes `x.Worker.CanUseWith(parms)`.
- **Fallback:** if nothing is selectable it logs `"No raid strategy found, defaulting to ImmediateAttack..."` as an **error** and sets `RaidStrategyDefOf.ImmediateAttack`. A filter that empties the pool therefore does not cancel the raid; it produces an error and an unfiltered-by-us default.

`RaidStrategyWorker.CanUseWith(IncidentParms, PawnGroupKindDef)` (virtual) rejects: `faction.def.disallowedRaidStrategies` containing the def; `SelectionWeightForFaction(...) <= 0`; points below `MinimumPoints(faction, groupKind)`; `TileMutatorDef.blacklistedRaidStrategies` on the map tile; `RaidStrategyDef.layerWhitelist/layerBlacklist` vs. the map's planet layer. Subclasses add more (see 3).

`RaidStrategyWorker.SelectionWeightForFaction(Map, Faction, float)` (public, non-virtual) uses `def.selectionWeightCurvesPerFaction` for the faction def if present, else the virtual `SelectionWeight(Map, float)` (`selectionWeightPerPointsCurve`).

### 1.3 Arrival mode

`IncidentWorker_Raid.TryResolveRaidArriveMode(IncidentParms parms)` (public virtual):

- Returns **false** immediately if `parms.raidArrivalMode != null` (the caller guards this).
- If `parms.raidArrivalModeForQuickMilitaryAid` (set by `FactionDialogMaker.CallForAid`) and no `forQuickMilitaryAid` mode has positive weight, it picks `EdgeDrop` (60%) or `CenterDrop` (40%) directly, bypassing the strategy's list.
- Otherwise: `parms.raidStrategy.arriveModes.Where(m => m.Worker.CanUseWith(parms)).TryRandomElementByWeight(m => ModeWeight(parms, m), out parms.raidArrivalMode)`. `ModeWeight` (private static) is `mode.Worker.GetSelectionWeight(parms)`, raised to at least `mode.minSpaceSelectionWeight` when the target map's tile layer `isSpace`.
- `ResolveRaidArriveMode(parms)` (public virtual) wraps it: on false it logs an error and sets `PawnsArrivalModeDefOf.EdgeWalkIn`. Because `TryResolveRaidArriveMode` also returns false when a mode is already set, calling `ResolveRaidArriveMode` with a preset mode logs that error and overwrites the preset with `EdgeWalkIn`. `QuestNode_Raid.GenerateIncidentParms` and `QuestGen_Threat.Raid` call `ResolveRaidArriveMode` right after copying a quest-supplied `arrivalMode`, so this looks like a vanilla quirk (not investigated further; see Uncertainties).

`PawnsArrivalModeWorker.CanUseWith(IncidentParms)` (virtual) rejects: faction `techLevel` below `def.minTechLevel`; faction `arrivalModeWhitelist` (non-empty and lacking the def) or `arrivalModeBlacklist` containing it; `raidArrivalModeForQuickMilitaryAid && !def.forQuickMilitaryAid`; a mode not in `parms.raidStrategy.arriveModes`; and `CanUseOnMap(map)`. `CanUseOnMap` checks biome whitelist/blacklist, `BiomeDef.onlyAllowWhitelistedArrivalModes`, `CanUseOnTile` (layer whitelist/blacklist; `PlanetLayerDef.onlyAllowWhitelistedArrivalModes` requires the mode to *list* the layer), and `def.walkIn && !map.CanEverExit`. `GetSelectionWeight(parms)` uses `selectionWeightCurvesPerFaction` for the faction def, else `selectionWeightCurve` at `parms.points`, else 0.

## 2. Recommended patch points

| Goal | Patch | Notes |
| --- | --- | --- |
| Remove a faction from raids (and from `CanFireNow`) | Postfix the overrides `IncidentWorker_RaidEnemy.FactionCanBeGroupSource` and `IncidentWorker_RaidFriendly.FactionCanBeGroupSource` (the base `IncidentWorker_PawnsArrive` method is not enough: both subclasses override it), setting `__result = false` for disabled factions | Covers selection and `CanFireNowSub`. The Anomaly subclasses (`PsychicRitualSiege`, `ShamblerAssault`) inherit `RaidEnemy`'s override and still reach it through `CanFireNowSub` only when `parms.faction == null`; skip the entity and cult factions explicitly. Does not touch preset factions (quests, scripted raids) |
| Weight factions | Postfix `FactionDef.RaidCommonalityFromPoints(float)` multiplying `__result` by a per-`FactionDef` setting | Called by the weighted raid picker and by the unweighted `TryGetRandomFactionForCombatPawnGroup`, which `IncidentWorker_Ambush_EnemyFaction` and `IncidentWorker_CaravanDemand` also use, so ambushes and demands are weighted too. Alternative: prefix/postfix `PawnGroupMakerUtility.TryGetRandomFactionForCombatPawnGroupWeighted` (static; raid-only caller is `IncidentWorker_RaidEnemy`) and re-pick. The faction `0.4f` "last raid faction" damping is inline in that method and is not patchable separately |
| Filter raid strategies | Postfix `RaidStrategyWorker.CanUseWith(IncidentParms, PawnGroupKindDef)` is virtual and overridden by subclasses, so Harmony needs the base method plus each overriding subclass. Simpler and safer: postfix `RaidStrategyWorker.SelectionWeightForFaction(Map, Faction, float)` (public, non-virtual) and return 0 for disabled defs | A weight of 0 makes `CanUseWith` false in the base class (`SelectionWeightForFaction(...) <= 0`) and removes the def from the weighted pick in one place. Also scale weights here for "tune" settings |
| Filter arrival modes | Postfix `PawnsArrivalModeWorker.GetSelectionWeight(IncidentParms)` (virtual: subclasses do not override it in 1.7; checked by reading all `PawnsArrivalModeWorker_*` sources) returning 0 for disabled modes. Or postfix `PawnsArrivalModeWorker.CanUseWith(IncidentParms)` (also overridden by `EmergeFromWater`) | Weight 0 drops the mode from `TryRandomElementByWeight`, but `ModeWeight` can raise it back to `minSpaceSelectionWeight` on space maps (0.1 on drop modes), so also patch `CanUseWith` if space maps matter. `RaidStrategyDef.arriveModes` is used by `CanUseStrategy`, which tests `CanUseWith`, not the weight, so a strategy whose only modes were disabled via weight would still be offered and then fail at the mode step |
| Guard against an empty pool | Prefix/postfix `IncidentWorker_RaidEnemy.ResolveRaidStrategy` and `IncidentWorker_Raid.TryResolveRaidArriveMode` | When our filter would leave nothing, fall back to the vanilla pool for that call (or keep the vanilla pick) so the game does not log its "defaulting" errors and drop to `ImmediateAttack`/`EdgeWalkIn` |
| Per-raid decision (e.g. skip quest raids) | Read `parms` in the same patches | See section 5 |

Do not patch `TryGenerateRaidInfo` to veto raids: it is also run with `debugTest` and from dev tooling, and returning false after faction/strategy resolve has already mutated `parms`.

## 3. Def names and how each mode is represented

All defs are in `Data/Core/Defs/Misc/PawnsArrivalModeDefs/PawnsArrivalModes.xml` (modes) and `Data/Core/Defs/Storyteller/RaidStrategies_*.xml` (strategies) unless stated. `PawnsArrivalModeDefOf` exposes the first eight below plus three `[MayRequireAnomaly]` ones; `RaidStrategyDefOf` exposes only `ImmediateAttack`, `ImmediateAttackFriendly` and the Anomaly `PsychicRitualSiege`, `ShamblerAssault`.

### Arrival modes

| defName | Worker | `walkIn` | Notes |
| --- | --- | --- | --- |
| `EdgeWalkIn` | `PawnsArrivalModeWorker_EdgeWalkIn` | yes | Weight curve 1.0 at 300 pts falling to 0.4 at 700. No layer or tech restriction |
| `EdgeWalkInGroups` | `..._EdgeWalkInGroups` | yes | 0 at 100 pts, 0.3 at 300, 0.5 at 700 |
| `EdgeWalkInDistributed` | `..._EdgeWalkInDistributed` | yes | weight 0, used by hard-coded callers (Sightstealer swarm) |
| `EdgeDrop` | `..._EdgeDrop` | no | Drop pods at the map edge. `minTechLevel` Industrial; `layerWhitelist` Surface, Orbit (Odyssey) |
| `EdgeDropGroups` | `..._EdgeDropGroups` | no | Same restrictions as `EdgeDrop`; `minSpaceSelectionWeight` 0.1 |
| `CenterDrop` | `..._CenterDrop` | no | Drop pods on the colony. Surface only; Industrial+; Mechanoid-specific curve |
| `RandomDrop` | `..._RandomDrop` | no | Scattered pods. Surface and Orbit; Industrial+ |
| `MechClusterDrop` | `..._ClusterDrop` | no | Constant weight 1, not in any `RaidStrategyDef.arriveModes` |
| `EmergeFromWater` | `..._EmergeFromWater` | no | Only usable on surface tiles with a river or coast (`CanUseWith` override); blacklisted on Orbit |
| `SpecificDropDebug` | `..._SpecificLocationDrop` | no | Weight 0, debug |
| Anomaly: `EdgeWalkInHateChanters`, `EdgeWalkInDistributedGroups`, `EdgeWalkInDarkness` | matching workers | yes | `Data/Anomaly/Defs/Misc/PawnArrivalModeDefs/PawnArrivalModes.xml` |

Drop pods are therefore four defs (`EdgeDrop`, `EdgeDropGroups`, `CenterDrop`, `RandomDrop`) distinguished by worker class; "drop pod" is not a flag. Walk-in modes are those with `walkIn = true` (the `PawnsArrivalModeDef.walkIn` field).

### Strategies (the raid "behaviour")

| defName | Worker | `arriveModes` | Representation |
| --- | --- | --- | --- |
| `ImmediateAttack` | `RaidStrategyWorker_ImmediateAttack` | EdgeDrop, EdgeWalkIn, CenterDrop, RandomDrop, EdgeDropGroups, EdgeWalkInGroups, (Anomaly) EdgeWalkInDarkness | Weight 1; Mechanoid weight 0 |
| `ImmediateAttackFriendly` | `..._ImmediateAttackFriendly` | inherits `ImmediateAttack` | Used by `RaidFriendly` |
| `ImmediateAttackSmart` | `..._ImmediateAttackSmart` | EdgeDrop, EdgeWalkIn, CenterDrop, RandomDrop, EdgeDropGroups, EdgeWalkInGroups | Needs `faction.def.canUseAvoidGrid` |
| `StageThenAttack` | `..._StageThenAttack` | EdgeDrop, EdgeWalkIn, EdgeDropGroups, EdgeWalkInGroups | Mechanoid weight 1 |
| `EmergeFromWater` | `..._ImmediateAttack` | EmergeFromWater | Normal weight 0; Mechanoid 0.25 from 1000 pts |
| `ImmediateAttackBreaching`, `ImmediateAttackBreachingSmart` | `..._ImmediateAttackBreaching[Smart]` | EdgeWalkIn | Mechanoid weight 0 until 700 pts, then rising; Biotech Yttakin disallow both |
| `ImmediateAttackSappers` | `RaidStrategyWorker_ImmediateAttackSappers` (extends `..._WithRequiredPawnKinds`) | EdgeDrop, EdgeWalkIn, EdgeDropGroups, EdgeWalkInGroups | `minPawns` 2; needs a `PawnKindDef.canBeSapper` option; lord job is `LordJob_AssaultColony(sappers: true)` |
| `Siege` | `RaidStrategyWorker_Siege` | EdgeDrop, EdgeWalkIn | `minPawns` 4, `raidLootValueFactor` 0, `layerWhitelist` Surface only, requires `faction.def.canSiege`; `MakeLordJob` returns `LordJob_Siege` (the mortar/shell budget is `parms.points * Rand.Range(0.2, 0.3)`, min 60). `Find.Storyteller.difficulty.classicMortars` changes mortar behaviour inside `LordToil_Siege` |
| Anomaly `PsychicRitualSiege` | `..._PsychicRitualSiege` | EdgeWalkIn | Only via `IncidentWorker_PsychicRitualSiege` |
| Anomaly `ShamblerAssault` | `..._ShamblerAssault` | EdgeWalkInDistributedGroups | Only via `IncidentWorker_ShamblerAssault` |
| (code only) `RaidStrategyWorker_SiegeMechanoid` | no def references it in any shipped XML | | Dead code in 1.7 |

Mortars are not their own def: "siege" is the `Siege` strategy whose `LordJob_Siege`/`LordToil_Siege` builds sandbags and mortars. Sappers are a strategy plus a worker that requires `canBeSapper` pawn kinds. Strategy selection also depends on `PawnGroupMaker` content: `RaidStrategyWorker_WithRequiredPawnKinds.CanUseWith` returns false when the faction has no matching option.

### Does EdgeWalkIn + ImmediateAttack fit every faction and map?

No.

- **Mechanoids:** `ImmediateAttack` has a per-faction curve of 0 for `Mechanoid` (`RaidStrategies_Basic.xml`). Mechanoid raids pick among `StageThenAttack` (1), `EmergeFromWater` (0.25 at 1000+ pts, coast/river maps only) and breaching (0 until 700 pts). `Siege` needs `canSiege`, which `Mechanoid` does not set (default false in `FactionDef`). `CenterDrop`/`RandomDrop` carry Mechanoid-specific weight curves.
- **Odyssey space/orbital maps:** the Orbit `PlanetLayerDef` sets `isSpace`, `onlyAllowWhitelistedArrivalModes`, `onlyAllowWhitelistedIncidents` and `raidPointsFactor` 0.85 (`Data/Odyssey/Defs/PlanetLayerDefs/PlanetLayers.xml`). `EdgeWalkIn` has no `layerWhitelist`, so `CanUseOnTile` rejects it on Orbit, and `def.walkIn && !map.CanEverExit` blocks every walk-in mode. Only `EdgeDrop`, `EdgeDropGroups`, `RandomDrop` (and `MechClusterDrop`) list Orbit; `CenterDrop` and `Siege` are Surface-only. So on a space map `ImmediateAttack` can only use the three drop modes, and `Siege` and the sappers/breaching strategies (walk-in or Surface) may have no usable mode.
- **Drop-only factions:** Odyssey `TradersGuild` and `Salvagers` define `arrivalModeWhitelist` of `EdgeDrop`, `EdgeDropGroups`, `CenterDrop`, `RandomDrop` (`Data/Odyssey/Defs/FactionDefs/Factions_Misc.xml`). Walk-in modes are never valid for them on any map.
- **Maps that cannot be exited:** `Map.CanEverExit` is `Biome.canExitMap` and false for pocket maps, which makes every `walkIn` mode invalid there.
- **Tech level:** every drop mode listed above has `minTechLevel` Industrial, so tribal and neolithic factions can only walk in.
- **Anomaly and other hidden factions:** `raidsForbidden` is true for `HoraxCult` (Anomaly) and for the `AncientsBase` parent of the `Ancients` and `AncientsHostile` defs (Core). `Entities` has `raidCommonalityFromPointsCurve` of constant 0. None is a candidate in the normal picker; the cult and entities are reached only through their own incidents, which preset their faction.
- **Fallbacks are not safe:** the vanilla fallbacks (`ImmediateAttack`, `EdgeWalkIn`) can themselves be invalid for the situation (e.g. `EdgeWalkIn` on Orbit), so a mod must not rely on "default to the basic pair".

## 4. Raids that bypass the selection path

Bypassing means one of: a different incident worker class that never calls `IncidentWorker_Raid`; or a `RaidEnemy`/`RaidFriendly` fire with `faction`, `raidStrategy` and/or `raidArrivalMode` preset so steps are skipped.

Different workers (no raid pipeline at all, all arrival hard-coded):

- `IncidentWorker_MechCluster` (Royalty): `MechClusterGenerator` + `MechClusterUtility.SpawnCluster`, no raid parms. `ThreatsGenerator` can fire it (`AllowedThreatsGeneratorThreats.MechClusters`).
- Anomaly: `IncidentWorker_ChimeraAssault`, `DevourerAssault`, `GorehulkAssault` (fixed `EdgeWalkIn`, `Faction.OfEntities`, own `LordJob`), `SightstealerSwarm` (fixed `EdgeWalkInDistributed`), `HateChanters` (fixed `EdgeWalkInHateChanters`), plus swarm/fleshbeast/ghoul/revenant/sightstealer-arrival workers. All derive from `IncidentWorker`, not `IncidentWorker_Raid`, and are not touched by any patch on the three chokepoints.
- `IncidentWorker_Infestation`, `AggressiveAnimals`, `Ambush_EnemyFaction` (uses the unweighted faction picker), `CaravanDemand`, etc. are separate incidents.

`IncidentWorker_Raid` subclasses that override the choices:

- `IncidentWorker_ShamblerAssault`: `TryResolveRaidFaction` = `Faction.OfEntities`, `ResolveRaidStrategy` = `ShamblerAssault`. Mode comes from the strategy's single `arriveModes` entry.
- `IncidentWorker_PsychicRitualSiege`: faction `Faction.OfHoraxCult`, strategy `PsychicRitualSiege`.

Preset parms on `RaidEnemy`/`RaidFriendly` (the incident's own picking is skipped for whatever is preset):

| Source | Sets |
| --- | --- |
| `QuestNode_Raid`, `QuestGen_Threat.Raid` (quest generation) | `forced`, `faction`, optional `raidArrivalMode`/`raidStrategy`; calls `ResolveRaidStrategy`/`ResolveRaidArriveMode` **at quest generation time**, the result saved in the `QuestPart_Incident` (see 5) |
| `QuestPart_RandomRaid` | `forced`, `quest`, `faction`, optional mode/strategy |
| `QuestPart_SurpriseReinforcement`, `TimedDetectionRaids` | `faction` only; mode and strategy are still picked through the normal path, but faction is not (`TryResolveRaidFaction` returns early) |
| `Instruction_DownRaider` (tutorial) | `EdgeWalkIn` + `ImmediateAttack`, no faction (the faction is still picked) |
| `SitePartWorker_RaidSource` | `forced`; nothing else preset, faction is still picked |
| `ScenPart_PursuingMechanoids` | `forced`, Mechanoid faction, `RandomDrop` + `ImmediateAttack` |
| `MechhiveUtility.FireRaid` (queued via `Find.Storyteller.incidentQueue`) | `forced`, Mechanoid faction, `EdgeDrop` + `ImmediateAttack` |
| `ComplexThreatWorker_RaidTerminal` (`SignalAction_Incident`) | faction, `EdgeWalkIn` + `ImmediateAttack` |
| `QuestNode_Root_Gravcore_MechanoidRelay`, `QuestNode_Root_SanguophageMeetingHost` | quest-supplied `RandomDrop`/`EdgeWalkIn` + `ImmediateAttack` |
| `StorytellerComp_ClassicIntro` | forces the introductory `RaidEnemy` (40 pts, `raidForceOneDowned`) |
| `CompAbilityEffect_RaidEnemy` (faction, strategy, arrival mode and spawn centre all from the ability's props), `CompAbilityEffect_RandomAlliedMilitaryAid`, `RoyalTitlePermitWorker_CallAid`, `FactionDialogMaker.CallForAid` | `RaidFriendly` fires with faction/points/`raidArrivalModeForQuickMilitaryAid`; these are player-initiated friendly raids |

The mainline storyteller threat path (`StorytellerComp_ThreatsGenerator` via `ThreatsGenerator.MakeThreat`) calls `GetIncidentParms`, which sets `forced = true` and `faction = parms.faction` (usually null). It does not preset mode or strategy, so it goes through the normal pipeline.

## 5. Detecting a quest-fired raid

At fire time:

- `QuestPart_Incident.Notify_QuestSignalReceived` sets `incidentParms.quest = quest` before `TryExecute`. `QuestPart_RandomRaid` also sets `incidentParms.quest = quest`. `IncidentParms.quest` is a `Quest` reference, saved by `ExposeData`. Test `parms.quest != null`.
- `IncidentParms.questTag` is set to a hardcoded tag by `QuestNode_Raid` and `QuestGen_Threat.Raid` (`QuestGenUtility.HardcodedTargetQuestTagWithQuestID(tag)`) and is only non-empty when the quest script gave a tag. `RaidStrategyWorker.MakeLords` copies it onto each lord (`QuestUtility.AddQuestTag(lord, parms.questTag)`), so the resulting `Lord` has `questTags`. Do not rely on `questTag` alone: it is empty for `QuestPart_RandomRaid`.
- `IncidentParms.questScriptDef` exists but the raid quest parts read here do not set it. `IncidentParms.inSignalEnd` is quest-supplied; do not use it as a marker.
- `parms.forced` is **not** a quest signal: `ThreatsGenerator.GetIncidentParms`, `SitePartWorker_RaidSource`, `ScenPart_PursuingMechanoids` and `MechhiveUtility.FireRaid` also set it. `QuestPart_Incident` does log an error if `forced` is false, so forced is necessary for quests but not sufficient.
- The letter also carries `parms.quest` (`SendStandardLetter` passes it to `LetterMaker.MakeLetter`).

At quest-generation time (the quest's raid is pre-resolved when the quest is made, not when it fires): `QuestGen.Working` is true, `parms.quest` is still null, `parms.forced` is true, and `parms.questTag` may be set. `QuestNode_Raid.GenerateIncidentParms` and `QuestGen_Threat.Raid` call `ResolveRaidStrategy`, `ResolveRaidArriveMode` and `ResolveRaidAgeRestriction` on the real worker, so Incident Control's strategy and arrival patches **do** run for quest raids, once, when the quest is generated, and the result is stored in the quest part. A quest raid generated before the mod was added, or with a setting later changed, keeps the old strategy and mode. A patch that wants to leave quest raids alone must test `QuestGen.Working` (and `parms.quest`) in the strategy and arrival patches; the faction patch is not reached for quest raids because their faction is preset.

## 6. 1.6 comparison

Signatures of `IncidentWorker_Raid`, `IncidentWorker_RaidEnemy`, `IncidentWorker_RaidFriendly`, `RaidStrategyWorker`, `PawnsArrivalModeWorker`, `PawnsArrivalModeDef`, `RaidStrategyDef`, `IncidentParms`, `PawnGroupMakerUtility.TryGetRandomFactionForCombatPawnGroupWeighted`, `PawnsArrivalModeDefOf`, `RaidStrategyDefOf` and `QuestPart_Incident` in `Krafs.Rimworld.Ref` 1.6.4871 match 1.7.5021 (only field-initialiser and `extern` noise differs). The 1.6 assembly already has `PlanetTile`, `minSpaceSelectionWeight` and `layerWhitelist` members, so the Odyssey layer logic is present in 1.6 in shape. The three chokepoints and every patch in section 2 therefore compile against both. Method bodies, shipped 1.6 XML and the 1.6 Odyssey Orbit layer settings were not read, so the exact weights, the 0.4 last-faction factor, and the orbital whitelist behaviour in 1.6 are unverified.

## Open uncertainties

1. **1.6 behaviour.** Only signatures were compared for 1.6; no game or method bodies were inspected. The installed game is 1.7 only.
2. **`ResolveRaidArriveMode` with a preset mode** logs an error and overwrites the mode with `EdgeWalkIn` per the decompiled 1.7 code (because `TryResolveRaidArriveMode` returns false when a mode is preset). Whether quest scripts that pass `arrivalMode` really hit this in play was not tested; it matters if Incident Control prefixes `ResolveRaidArriveMode`.
3. **Space-map raid support.** Reading the code shows walk-in is invalid on Orbit, but no Odyssey space map was run to confirm which strategies still resolve there (for example whether any faction ends up with zero usable strategy/mode pairs and hits the vanilla error fallbacks).
4. **Weight postfix on `GetSelectionWeight`** assumes no mod replaces `workerClass` with a subclass that overrides it. Modded arrival modes or strategies are not covered by this research.
5. **`RaidCommonalityFromPoints` postfix** also changes ambush/caravan-demand faction picking. Whether that side effect is acceptable (or a prefix on the weighted picker is preferred) is a design choice not settled here.
6. **Faction toggling and the `desperate` retry.** The raid picker retries with `desperate: true`, which skips only the temperature check, so a patched `FactionCanBeGroupSource` must reject disabled factions in both calls (it does if it ignores the `desperate` flag).
7. **Mechanoid `canSiege`/Smart.** Read from XML defaults and `FactionDef` field declarations, not confirmed by running a Mechanoid raid.
