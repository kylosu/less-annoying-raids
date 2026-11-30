# How raids pick their faction, arrival mode and strategy

Type: wayfinder:research
Status: closed
Assignee:
Blocked by: none
Findings: branch `research/raid-selection`, file `research/raid-selection.md`

## Question

In RimWorld 1.7, and where 1.6 differs, how does a raid choose its faction, its arrival mode (`PawnsArrivalModeDef`) and its strategy (`RaidStrategyDef`)? We need to know:
- Where each choice is made, and the methods to patch to filter out disallowed options and to weight factions.
- What edge walk-in with an immediate attack is, by def name, and whether it fits every raiding faction and map. Map types to check include space maps in Odyssey and mechanoid factions.
- How siege (the mortars), sappers and the drop pod modes are represented.
- Which raids don't go through this path: mechanoid clusters, Anomaly entities, quest raids and others.
- How to tell whether a raid was fired by a quest.

## Resolution

Researched by a subagent against the decompiled 1.7.5021 game and the shipped XML. 1.6 was checked by signature only. The full findings are on the branch.

- **Where the choices are made.** `IncidentWorker_Raid.TryGenerateRaidInfo` picks the faction, then the strategy, then the arrival mode. It skips any choice the parms already set.
- **Recommended patches:**
  - Postfix the `RaidEnemy` and `RaidFriendly` overrides of `FactionCanBeGroupSource`, to filter factions.
  - Postfix `FactionDef.RaidCommonalityFromPoints`, to weight factions. This also changes ambush and caravan-demand picks.
  - Postfix `RaidStrategyWorker.SelectionWeightForFaction`. A weight of 0 also makes `CanUseWith` false.
  - Postfix `PawnsArrivalModeWorker.GetSelectionWeight`, plus `CanUseWith` for space maps.
- **When nothing is left.** If every option is filtered out, vanilla logs an error and uses `ImmediateAttack` with `EdgeWalkIn`.
- **Edge walk-in with an immediate attack isn't always possible:**
  - Mechanoids have an `ImmediateAttack` weight of 0.
  - Odyssey orbit maps, and the Salvagers and Traders Guild factions, only allow drop modes.
  - Drop modes need Industrial tech, so tribes can only walk in.
- **How the options are represented:**
  - Drop pods are `EdgeDrop`, `EdgeDropGroups`, `CenterDrop` and `RandomDrop`.
  - Siege is the `Siege` strategy, for the surface only and only for factions with `canSiege`.
  - Sappers are `ImmediateAttackSappers`.
- **Raids that skip the pipeline:** mech clusters and the Anomaly assaults (Chimera, Devourer, Gorehulk, sightstealers, HateChanters). Quest and scripted raids set some choices in advance.
- **Quest raids** are detected with `parms.quest != null`. `forced` doesn't work, because `ThreatsGenerator` sets it too. Quests pick their strategy and arrival mode when the quest is generated (`QuestGen.Working`).
- **Consequence:** [Raid fallback when every option is off](02-raid-fallback.md) is reopened, because its fallback doesn't fit every faction and map.
