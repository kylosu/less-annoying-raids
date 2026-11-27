# Infestation cell selection and light

Verified 2026-11-27 against RimWorld `1.7.5021 rev1365` (`Assembly-CSharp.dll`, decompiled with ilspycmd 9.1) and the `Krafs.Rimworld.Ref` 1.6.4871 reference assembly. All types are in namespace `RimWorld` unless noted. Incident Tweaker was not consulted.

## Question

How are infestation cells chosen, and how does light count? Specifically: how `InfestationCellFinder` scores cells and whether vanilla already checks light; how deep drills and other infestation sources pick cells; how hives reproduce; what happens when no cell qualifies; and the best hook for a "darkness rule" (hives only where there is no light) that covers every source.

## Answer

### 1. `InfestationCellFinder` scoring (1.7)

`TryFindCell(out IntVec3, Map)` scores every cell on the map with the private `GetScoreAt(IntVec3, Map)`, keeps those with score above 0 as `LocationCandidate`s, and picks one at random weighted by score. It then moves to a nearby free cell with `CellFinder.FindNoWipeSpawnLocNear(..., radius 2, validator: GetScoreAt(x) > 0f && no Hive/TunnelHiveSpawner)`. It returns false only when there are no candidates.

`GetScoreAt` returns 0 (cell rejected) for any of:

- distance to the nearest colony building over 30 (`CellFinderUtility.DistToColonyBuilding`);
- not walkable, fogged, or blocked by a Pawn, Hive, TunnelHiveSpawner or wipeable impassable building;
- not under a thick roof (`!cell.Roofed || !roof.isThickRoof`);
- no region, or closed area size under 2;
- temperature under -17 C;
- mountainousness (rock and thick-roof sample, radial pattern) under 0.17.

For surviving cells the score is a product of factors, then `Pow(x, 1.2)`, and a final floor of `MinRequiredScore = 7.5f`: scores below it become 0. The product is `distance-to-unroofed^1.55` (traversal or straight-line), times `InverseLerp(0, 12, straightLineDistToUnroofed)`, times a blocker factor, times mountainousness, times the light factor, times a temperature ramp (-17 to -7 C).

**Light is already a soft factor, not a gate.** The factor is `Mathf.Lerp(1f, 0.18f, map.glowGrid.GroundGlowAt(cell))`. `GlowGrid.GroundGlowAt(IntVec3 c, bool ignoreCavePlants = false, bool ignoreSky = false)` is the measure (the default overload, so cave-plant light and sky light are included).

- Sky glow only counts for unroofed cells (`!roofGrid.Roofed(c)` adds `skyManager.CurSkyGlow`). The finder requires a thick roof, so sky light never contributes here. Only artificial or cave light does.
- Artificial light is `max(r,g,b)/255 * 3.6`, capped at 0.5 (`Mathf.Min(0.5f, b)`), unless the accumulated alpha is 1, which returns 1.0.
- So the worst case in vanilla is a multiplier of about `Lerp(1, 0.18, 0.5) = 0.59`, then raised to the 1.2 power inside the final pow. A brightly lit cell is made less likely but is never excluded. There is no threshold test on glow.
- Vanilla's own darkness band is `GlowGrid.PsychGlowAtGlow`: `> 0.9` Overlit, `> 0.3` Lit, otherwise Dark. `DarknessCombatUtility` (1.7) uses a separate `SkyGlowDarkThreshold = 0.35` for outdoor sky only. Neither is used by the finder.

### 2. Which sources use the finder (1.7)

| Source | Path to a cell | Uses `InfestationCellFinder.TryFindCell`? |
|---|---|---|
| `IncidentWorker_Infestation` (storyteller) | `CanFireNowSub` calls `TryFindCell`; `TryExecuteWorker` calls `InfestationUtility.SpawnTunnels(count, map, spawnAnywhereIfNoGoodCell: false, ignoreRoofedRequirement: parms.infestationLocOverride.HasValue, null, parms.infestationLocOverride)` | Yes. The first tunnel via `FindRootTunnelLoc`; extra tunnels via `CompSpawnerHives.FindChildHiveLocation` around the first |
| `IncidentWorker_InsectJelly` | `CanFireNowSub` calls `TryFindCell`; `InfestationUtility.SpawnJellyTunnels` uses `FindRootTunnelLoc(spawnAnywhere: true, ignoreRoof: true)` then `FindChildHiveLocation` | Yes, with a fallback that ignores the finder when it fails |
| Quests: `QuestNode_Infestation`, `QuestGen_Get`, `QuestNode_GetMap` | Only check `TryFindCell` to see if a map is infestable | Yes (gate only) |
| `QuestPart_Infestation.Notify_QuestSignalReceived` | `SpawnTunnels(hivesCount, map, spawnAnywhereIfNoGoodCell: true, ignoreRoofedRequirement: true, tag, overrideLoc)` | Yes, then falls back to a random cell near the map centre (thick roof within radius 3, then any standable cell) |
| `SignalAction_Infestation.Complete` | `SpawnTunnels(...)` with fields set by the quest | Same as above, depending on its flags |
| `CompAbilityEffect_Infestation` (player or pawn ability) | Calls `IncidentDefOf.Infestation.Worker.TryExecute` with `forced = true` and `infestationLocOverride = target.Cell` | No. The cell is given; the finder is skipped |
| Deep drill: `StorytellerComp_DeepDrillInfestation` fires `IncidentWorker_DeepDrillInfestation` | `GetUsableDeepDrills` (`CompCreatesInfestations.CanCreateInfestationNow`), then `CellFinder.FindNoWipeSpawnLocNear(drill.Position, radius 2, walkable and no drill, hive or tunnel)` | No. The finder is not involved |
| Wastepack infestation (Biotech) | `CocoonInfestationUtility`, a cocoon spawn near `parms.spawnCenter` | No (different mechanic: cocoons, not hives) |
| Map generation (`GenStep_InsectLairCave`, `GenStep_CaveHives`, `TileMutatorWorker_InsectMegahive`, `RoomPart_InsectHive`, `GenStep_UndercaveInterest`) | `HiveUtility.SpawnHive` / `SpawnHives` at generated cells | No |

The deep drill incident spawns a `TunnelHiveSpawner` with `spawnHive = false` and `insectsPoints = Clamp(points * Rand(0.3, 0.6), 200, 1000)`. It creates insects at the drill but **no hive**. The `1.7 equivalent` of `CompCreatesInfestations` is the same class, unchanged. Its limits are one infestation per drill per 420000 ticks (7 days) and none if another drill within 10 cells fired recently. Its incident has `category DeepDrillInfestation` and targets `Map_PlayerHome`, `Map_TempIncident`, `Map_Misc`, `Map_RaidBeacon`.

`TunnelHiveSpawner.Spawn(map, loc)` (a `GroundSpawner`) calls `HiveUtility.SpawnHive(loc, map, FullRefund, ..., canSpawnHives: true, canSpawnInsects: true, dormant: false, aggressive: true, spawnJellyImmediately: true, spawnSludge: false)` when `spawnHive` is true.

Every hive spawned by `HiveUtility.SpawnHive` also runs `SpawnExtras`, which spawns 0 to 2 `GlowPod`s within 5 cells (and, with Odyssey, 0 to 1 `EggSac`; sludge terrain only when `spawnSludge`, which is false for tunnel hives). A `GlowPod` carries `CompProperties_Glower` with `glowRadius 6`, colour `(113,141,117)`, and is not flagged as a cave plant, so it raises `GroundGlowAt` to the 0.5 cap near itself.

### 3. Hive reproduction (1.7)

`CompSpawnerHives.CompTick` fires when the hive is awake and `TicksGame >= nextHiveSpawnTick`. It calls `TrySpawnChildHive(ignoreRoofedRequirement: false, out Hive)`, which calls the public static `FindChildHiveLocation(IntVec3 pos, Map, ThingDef parentDef, CompProperties_SpawnerHives, bool ignoreRoofedRequirement, bool allowUnreachable)` and then `TrySpawnChildHive(IntVec3 loc, out Hive)`.

- **It does not use `InfestationCellFinder`.** Cell choice is `FindChildHiveLocation`: up to three passes (preferred min distance, min distance 0, then random cell near without reachability if `allowUnreachable`), each testing the private static `CanSpawnHiveAt(c, map, parentPos, parentDef, minDist, ignoreRoofedRequirement)`.
- `CanSpawnHiveAt` requires: roofed (unless `ignoreRoofedRequirement`), walkable, distance at least `minDist` from the parent, no `InsectJelly` or `GlowPod` on the cell, no `Hive` or `TunnelHiveSpawner` in the 3x3 around it. **There is no light check and no thick-roof check.**
- `TrySpawnChildHive(IntVec3, out Hive)` refuses when `canSpawnHives` is false, when the map already has 30 hives (`HiveUtility.TotalSpawnedHivesCount(map) < 30`, `MaxHivesPerMap = 30`), or `enemyReproductionRateFactor <= 0`, or the location is invalid.
- When no location is found the child is simply not spawned, and `CompTick` calls `CalculateNextHiveSpawnTick()` so it retries after another interval. This is a clean failure.
- `HiveUtility.SpawnHives` (map-gen rooms) also calls `TrySpawnChildHive(IntVec3, out Hive)` directly with a `Standable` cell, bypassing `FindChildHiveLocation`.
- `InfestationUtility.SpawnTunnels` and `SpawnJellyTunnels` call `FindChildHiveLocation` for the second and later tunnels, so the incident's extra hives are also subject to `CanSpawnHiveAt`.

### 4. When no cell qualifies

- `IncidentWorker_Infestation.CanFireNowSub` and `IncidentWorker_InsectJelly.CanFireNowSub` return false when `TryFindCell` fails (and when `Faction.OfInsects` is null; the infestation also returns false at 30 or more hives).
- `IncidentWorker.CanFireNow` (non-forced) caches its result per game tick (`lastCheckCanRunTick` / `lastCanRunResult`).
- `StorytellerComp.UsableIncidentsInCategory` keeps only defs where `incident.Worker.CanFireNow(parms)` is true, and `Storyteller` (`line 228`) re-checks `CanFireNow` before `TryExecute`. So an infestation that cannot place a cell is never offered, and the storyteller chooses among the other usable incidents of that category. I verified the filter; I did not read each `StorytellerComp` subclass's weighted pick.
- `TryExecuteWorker` for `IncidentWorker_Infestation` always returns true. If `SpawnTunnels` returned null (a cell disappeared between the check and the execute, or `forced` skipped `CanFireNow`), the incident still reports success and sends a letter targeting null. Callers that invoke `TryExecute` directly without `CanFireNow` (the ability `CompAbilityEffect_Infestation`) skip the `TryFindCell` gate entirely.
- `IncidentWorker_DeepDrillInfestation.TryExecuteWorker` returns false when it finds no usable drill or when `FindNoWipeSpawnLocNear` returns the drill's own position.

### 5. 1.6 differences

The 1.6.4871 reference assembly has no method bodies, so only signatures and members could be compared. For `InfestationCellFinder` the member list and constant values are identical to 1.7 (same constants `MinRequiredScore 7.5`, `MinMountainousnessScore 0.17`, `MinCellTempToSpawnHive -17`, `MaxDistanceToColonyBuilding 30`; same private method set, including `GetScoreAt` and `CalculateLocationCandidates`). `InfestationUtility`, `CompSpawnerHives` (the private `CanSpawnHiveAt` and public `FindChildHiveLocation` signatures match; only compiler-generated members differ), `TunnelHiveSpawner`, `IncidentWorker_Infestation`, `IncidentWorker_DeepDrillInfestation`, `CompCreatesInfestations`, `DeepDrillInfestationIncidentUtility`, `HiveUtility` and `IncidentWorker_InsectJelly` have the same signatures. `GlowGrid.GroundGlowAt(IntVec3, bool ignoreCavePlants = false, bool ignoreSky = false)`, `PsychGlowAt` and `PsychGlowAtGlow` exist with the same signatures, and `IncidentParms.infestationLocOverride` exists. Behaviour (the method bodies, such as the 0.18 light lerp) is not verifiable for 1.6 from the NuGet package. The installed game is 1.7, and 1.6 is compile-checked only.

## Recommended patch points

A darkness rule needs two patches, because first hives and child hives take different routes:

1. **`InfestationCellFinder.GetScoreAt(IntVec3, Map)` (private static): Harmony postfix.** If `__result > 0f` and `map.glowGrid.GroundGlowAt(cell) > threshold`, set `__result = 0f`.
   - It is called for every cell in `CalculateLocationCandidates` and in the `FindNoWipeSpawnLocNear` validator inside `TryFindCell`, and it is the only place that scores cells. So `TryFindCell` itself (the `CanFireNow` gate, `SpawnTunnels`, `SpawnJellyTunnels`, and the quest and map-selection checks) all see the rule consistently, and "no dark cell" makes `CanFireNowSub` false so the storyteller picks something else.
   - It only calls `GroundGlowAt` for cells that already passed vanilla's checks, so cost is small.
   - Alternative that avoids a private method: postfix `TryFindCell`, which can only accept or reject the single chosen cell and cannot re-draw, so the private `GetScoreAt` patch is better.
2. **`CompSpawnerHives.CanSpawnHiveAt(IntVec3, Map, IntVec3, ThingDef, float, bool)` (private static): Harmony postfix.** If `__result` is true and the cell is lit, set false.
   - This covers natural reproduction (`CompTick` to `TrySpawnChildHive` to `FindChildHiveLocation`) and the second and later tunnels of an incident or jelly spawn.
   - Failure is clean (the hive just retries next interval).
   - Avoid patching the public `TrySpawnChildHive(IntVec3, out Hive)` instead: `HiveUtility.SpawnHives` (map-gen rooms and POIs) calls it too, and a darkness rule there would change generated maps.
3. **Not covered by either patch, by design or by gap:**
   - Forced casts with `infestationLocOverride` (the ability) and quest `overrideLoc`: the cell is chosen by the player or quest. Decide whether the rule should apply (probably not).
   - `FindRootTunnelLoc` fallbacks when `spawnAnywhereIfNoGoodCell` is true (quests, jelly): these pick near the map centre without the finder and are not gated by patch 1. If quests must obey the rule, patch `InfestationUtility.FindRootTunnelLoc` (private) or accept the quest exception.
   - Deep-drill infestations: no hive is created, only insects at the drill. A darkness rule for hives does not apply to them. If it should, patch `IncidentWorker_DeepDrillInfestation.TryExecuteWorker`'s cell choice (there is no hook other than the lambda in that method).
   - Hives that become lit after they spawn (the player builds a lamp, or the hive's own glow pods). The rule only applies when choosing a cell.

**Threshold and measure.** Use `GlowGrid.GroundGlowAt(cell)` (default flags, matches vanilla's own call) with `PsychGlowAtGlow` semantics: dark means `<= 0.3`. A stricter "no light at all" test is `== 0f` but `GroundGlowAt` for a roofed cell with any light source is non-zero, so `0f` means truly unlit. Make the threshold a setting.

**Glow-pod feedback.** Each hive spawns up to 2 glow pods within 5 cells (radius-6 light, 0.5 glow near them), and `CanSpawnHiveAt` already rejects a cell holding a pod. With a strict threshold, a parent hive's own pods will light cells near it, so child hives would only appear at the edge of that light, or not at all. This is an inherent interaction, not a bug in the patch. Options: use a threshold of 0.3 or higher, or compute the glow ignoring the insects' own pods (needs a custom check, since `ignoreCavePlants` does not exclude `GlowPod`).

## Open uncertainties

- Patching private static methods with Harmony works, but I did not test that JIT inlining of `GetScoreAt` or `CanSpawnHiveAt` does not bypass the patch; both are called from loops and lambdas and are large, so inlining is unlikely. Verify in game.
- Run-time behaviour on 1.6 is unverified (compile-time signatures only). `CompSpawnerHives.CanSpawnHiveAt` and the `GetScoreAt` light lerp may differ in body.
- `GroundGlowAt` reads the glow grid, which is updated in `GlowGridUpdate_First`; in map generation or a freshly loaded map the grid may not be populated yet. Not relevant to incidents on a running map, untested at load.
- I did not read each storyteller comp's weighted-choice code beyond `UsableIncidentsInCategory`, so "storyteller picks something else" is verified only through the `CanFireNow` filter.
- Whether other mods (Vanilla Expanded Insectoids, etc.) add their own hive spawners that skip these methods is out of scope.
