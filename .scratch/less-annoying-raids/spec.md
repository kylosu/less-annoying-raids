# Spec: Less Annoying Raids first release

Status: ready for build tickets
Map: [map.md](map.md). Every decision below links the ticket that holds its reasoning.

## Summary

Seven checkboxes on one settings page. Every checkbox is unticked by default, which is vanilla. Ticking one blocks something, or for the darkness rule, turns the rule on. Players can block the raid types and events they hate and leave the rest of the storyteller alone. Harmony patches apply the settings at the point the game makes a choice, so removing the mod restores vanilla and saves carry no mod data.

| Section | Checkbox label | Field | When ticked, blocks |
| --- | --- | --- | --- |
| Raids | Block drop pod raids | `blockDropPods` | arrival modes `EdgeDrop`, `EdgeDropGroups`, `CenterDrop`, `RandomDrop` |
| Raids | Block drop pods inside the base | `blockDropPodsInBase` | arrival modes `CenterDrop`, `RandomDrop` |
| Raids | Block sieges | `blockSieges` | raid strategy `Siege` |
| Raids | Block sappers | `blockSappers` | raid strategy `ImmediateAttackSappers` |
| Raids | Block breach raids | `blockBreachRaids` | raid strategies `ImmediateAttackBreaching`, `ImmediateAttackBreachingSmart` |
| Events | Block mech clusters | `blockMechClusters` | incident `MechCluster` from random sources |
| Infestations | Hives only in the dark | `darknessRule` | hives appearing or spreading where ground glow is above 0.3 |

All fields default to false. In the rest of this spec, "ticked" means the field is true.

Scope: [Cut the first release to seven switches](16-rescope-to-seven-switches.md). Def names were checked against the installed 1.7 `Data` folder.

## Settings

- `LessAnnoyingRaidsSettings` holds seven `bool` fields, saved with `Scribe_Values.Look` under stable names. Settings are global ([Where settings are stored](04-settings-scope.md)).
- Arrival modes and strategies are matched by `defName`, so a mod that removes or renames a def leaves nothing to crash on ([Which mods patch the same methods](09-overlapping-mods.md)).
- The settings page is one `Listing_Standard` with three headings: Raids, Events, Infestations. Each switch is a checkbox with a tooltip:
  - **Block drop pods inside the base** is greyed out and shown ticked while **Block drop pod raids** is ticked, since it's already covered. Its own saved value is kept.
  - **Block sieges** tooltip: only surface maps, and only factions that can besiege.
  - **Raids section note**, shown only when at least one raid checkbox is ticked: "If no allowed option fits a raid, it ignores some of these switches for that raid, so it still happens." ([Raid fallback when every option is off](02-raid-fallback.md))
  - **Hives only in the dark** tooltip: hives can only appear or spread where colonists would call it dark. Glow pods from hives count as light.
- **Compatibility notes** at the top of the page, each shown only when its mod is active (`ModsConfig.IsActive`) ([How compatibility warnings appear](15-compatibility-warnings.md)):
  - Rim War (`Torann.RimWar`, from its About.xml): "Rim War is loaded. It replaces most storyteller raids with its own warbands, which these switches don't block. Arrival-mode and strategy switches may not apply to warbands."
  - Winston Waves (`VanillaStorytellersExpanded.WinstonWave`, from the installed copy): "Winston Waves is loaded. Its waves aren't blocked by these switches."
  - The Incident Tweaker note from that ticket is dropped: with no incident list, the two mods barely overlap.
  - One `Log.Warning` at startup per detected mod, saying the same.
- All player-facing text goes through `Translate()` with `LessAnnoyingRaids_` keys in `Languages/English/Keyed/LessAnnoyingRaids.xml`.

## Raid switches

Patch points come from [How raids pick their faction, arrival mode and strategy](06-raid-selection.md). Every patch is a postfix at `Priority.Last` that only ever sets a result to false or 0, never true, so another mod's veto is never overridden. Patches have no side effects, because progression storytellers call these methods to simulate raids.

- **Arrival modes:** postfix `PawnsArrivalModeWorker.CanUseWith(IncidentParms)` to return false, and `PawnsArrivalModeWorker.GetSelectionWeight(IncidentParms)` to return 0, for a blocked mode. Both are needed: `ModeWeight` raises a weight of 0 back to `minSpaceSelectionWeight` on space maps.
- **Strategies:** postfix `RaidStrategyWorker.SelectionWeightForFaction` to return 0 for a blocked strategy. A weight of 0 also makes `CanUseWith` false.
- **Quest raids are exempt,** as quest events are for every switch ([What switching an incident off blocks](01-what-off-blocks.md)). The filters do nothing when `parms.quest != null` or while `QuestGen.Working` is true, since a quest picks its strategy and arrival mode when it's generated. Quest generation doesn't go through `ResolveRaidStrategy`, so the fallback couldn't save a quest whose options were all blocked.
- **Raids that skip the pipeline** aren't affected: mech clusters, the Anomaly assaults, and any raid whose parms already set the mode or strategy. That includes Rim War warbands and Winston Waves.

### Fallback

From [Raid fallback when every option is off](02-raid-fallback.md). Nothing is locked on.

- A static `RaidFallback` scope holds two flags, `IgnoreArrivalSwitches` and `IgnoreStrategySwitches`. The filter postfixes above do nothing while their flag is set.
- A prefix on `IncidentWorker_RaidEnemy.ResolveRaidStrategy` first clears both flags, then (unless `parms.raidStrategy` is already set) checks whether any `RaidStrategyDef` passes `Worker.CanUseWith(parms, groupKind)` with the filters active. If none passes, it relaxes one set at a time and checks again:
  1. Ignore arrival-mode switches, keep strategy switches.
  2. Ignore strategy switches, keep arrival-mode switches.
  3. Ignore both.
- Vanilla's own selection then runs with whatever flags are set, so vanilla's "defaulting to ImmediateAttack/EdgeWalkIn" error never fires because of us.
- `IncidentWorker_Raid.TryResolveRaidArriveMode` gets the same check for the arrival mode on its own, as a safety net, using step 1 only.
- Flags are cleared at entry to each prefix and by a finalizer on `IncidentWorker_Raid.TryGenerateRaidInfo`. Progression storytellers, quests and Rim War call `ResolveRaidStrategy` outside `TryGenerateRaidInfo`, so clearing at entry is what stops one raid's relaxation leaking into the next.
- When a step relaxes anything, and only in dev mode, write `Log.Message` naming the raid's faction and which switches were ignored. Nothing shows in normal play.
- Raid and Event Manager can empty the pool by XML before our filter runs, so the check looks at the result, not at our own switches.

## Mech clusters

From [How the storyteller picks incidents](05-storyteller-selection.md), [Which incidents fire from outside the storyteller](08-other-triggers.md) and [What switching an incident off blocks](01-what-off-blocks.md).

- Postfix `IncidentWorker.CanFireNow(IncidentParms)` at `Priority.Last`: when `blockMechClusters` is ticked, `__instance.def?.defName == "MechCluster"` (null-guarded, since Rim War can leave `def` null) and `parms.quest == null`, return false. The storyteller then picks another incident instead of losing its roll.
- Prefix `IncidentWorker.TryExecute(IncidentParms)` with the same test, returning false, to catch random sources that skip `CanFireNow`. Before adding it, search the decompiled game for callers that fire `MechCluster` outside the storyteller and quests. If there are none, leave the prefix out, because it would also block dev mode's "Execute incident".
- Quests that spawn a mech cluster still do. Dev mode can still fire one.

## Darkness rule

From [How infestation cells are chosen, and how light counts](07-infestation-cells.md) and [How the darkness rule behaves](11-darkness-rule.md).

- Postfix `InfestationCellFinder.GetScoreAt(IntVec3, Map)`: when `darknessRule` is ticked, `__result > 0` and `map.glowGrid.GroundGlowAt(cell) > 0.3f`, set `__result` to 0. This covers the infestation and insect jelly incidents, their `CanFireNow` checks and quest map checks. With no dark cell, the infestation can't fire and the storyteller picks something else.
- Postfix `CompSpawnerHives.CanSpawnHiveAt` the same way. This covers hive reproduction and an infestation's later tunnels. Don't patch `TrySpawnChildHive`, because map generation calls it.
- The threshold is a fixed 0.3, the game's own "dark" (`GlowGrid.PsychGlowAtGlow`). No slider.
- Not covered: the deep drill (no hive), the infestation ability's chosen cell, and quests that set the cell. A hive that becomes lit later stays.
- Both patched methods are private or small; check in game that Harmony reaches them (inlining is untested).

## Compatibility

From [Which mods patch the same methods](09-overlapping-mods.md).

- All patches are postfixes at `Priority.Last` (the fallback prefix and finalizer aside), so infestation mods that skip `GetScoreAt` with a prefix are still covered.
- Simple Leadership and Vanilla Expanded Framework can reassign the strategy after `ResolveRaidStrategy`. Research recommended a final guard postfix that re-picks the strategy. This spec overrides that: re-picking after another mod's deliberate choice fights that mod, and the release is meant to stay small. If players report a blocked siege from Simple Leadership, add the guard then.
- No Center Drop Raids, No Drop Raids and Raid and Event Manager stack with ours: blocked in either place means blocked.

## Testing

The in-game checks use the RimWorld Dev Tests harness (Templates `tools/rimworld-dev-tests`). The mod has no adapter yet; the release ticket adds it.

| Feature | Check |
| --- | --- |
| Block drop pod raids | Ticked: 20 generated raids against a surface colony use no drop mode. Unticked: drop modes appear again. |
| Block drop pods inside the base | With only this ticked, raids can edge-drop but never `CenterDrop` or `RandomDrop`. |
| Block sieges, sappers, breach raids | Each blocked strategy never appears across 20 generated raids from a faction that can use it. |
| Fallback | Block every drop mode on an orbit map (or every strategy a mechanoid raid can use): the raid still fires, with no error, and the dev log line names what was ignored. |
| Block mech clusters | Ticked: `CanFireNow` is false for a storyteller mech cluster and true when `parms.quest` is set. |
| Quest raids | Ticked drop pod block: a quest raid generated with a drop mode keeps it. |
| Hives only in the dark | Ticked: on a map with a lit and a dark roofed area, infestation cells are only found in the dark area; a hive in the dark doesn't spread into the lit cells next to it. |
| Settings | Each checkbox survives a game restart. |
| Vanilla Events Expanded | Loads with VEE, settings page opens, raids still generate. |
| Performance | The harness's `perf` batch, plus `perf.*` cases for `CanUseWith`, `GetScoreAt` and `CanFireNow`. |

The 1.6 build is compile-checked only, because the installed game is 1.7.

## Out of scope

Listed on the [map](map.md): a switch for every incident, switches for every arrival mode and strategy, the deep drill switch, multipliers, category frequency, presets, per-save settings and importing Incident Tweaker settings.
