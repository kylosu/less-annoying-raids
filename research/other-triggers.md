# Which incidents fire from outside the storyteller

Verified 2026-11-27 against RimWorld 1.7.5021 rev1365 (all DLCs are in the one `Assembly-CSharp.dll`), decompiled with ilspycmd to a temp folder. 1.6 was compared by signature against `Krafs.Rimworld.Ref` 1.6.4871 (no bodies, so 1.6 behaviour is inferred, not read).

## Question

In 1.7 with all DLCs, which code paths fire an incident without the storyteller choosing it (deep drill, game conditions, chained incidents, rituals, Anomaly, quests, dev mode)? For each: what it fires, how to detect it at the point of firing, and whether it is a quest event. Also: what fires short circuits ("Zzztt...") other than the storyteller. And: the single best patch point that blocks every non-quest source.

## Short answer

- Every `IncidentDef` execution goes through one method: `RimWorld.IncidentWorker.TryExecute(IncidentParms)`. `Storyteller.TryFire` (storyteller picks, the incident queue) calls it, and so does every other path below. Nothing calls `TryExecuteWorker` except `TryExecute`.
- The `CanFireNow` check is not a choke point: many paths call `TryExecute` without it.
- The "Zzztt..." that players still see at 0 is almost certainly not an incident. `SteadyEnvironmentEffects.RollForRainFire` calls `ShortCircuitUtility.TryShortCircuitInRain(Thing)` directly. It reuses the same letter label (`LetterLabelShortCircuit` = "Zzztt..."), but never touches `IncidentDef`/`IncidentWorker`, so no incident patch can stop it.
- Quest events are identifiable by `IncidentParms.quest != null` in most but not all quest paths (see table).

## What `parms` tells you

`IncidentParms` (1.7; same fields in 1.6): `forced`, `quest`, `bypassStorytellerSettings`, `questTag`, `questScriptDef`, `target`, `points`, `faction`. `FiringIncident` also has `source` (the `StorytellerComp`) and `sourceQuestPart`, but those are not on `TryExecute`'s parameter.

- Storyteller comps build parms with `forced = false` (`StorytellerComp.GenerateParms`, `StorytellerUtility.DefaultParmsNow`).
- `ThreatsGenerator.GetIncidentParms` sets `forced = true`, and `Storyteller.MakeIncidentsForInterval` then sets `parms.quest` from the quest part, so quest threat generators look like quest events (forced and quest set).
- `QuestPart_Incident.Notify_QuestSignalReceived` forces `forced = true` and sets `quest`. `QuestPart_RandomRaid` sets both.

## Paths that fire an incident

"TE" means it calls `IncidentWorker.TryExecute`. "CFN" means it calls `CanFireNow` first. Types are in namespace `RimWorld` unless noted.

| Path (type.method) | Fires | `forced` / `quest` | CFN | Source kind | Quest event? |
| --- | --- | --- | --- | --- | --- |
| `Storyteller.StorytellerTick` -> `MakeIncidentsForInterval` -> `TryFire` (every `StorytellerComp_*`, including `StorytellerComp_DeepDrillInfestation`, `_OnOffCycle`, `_RandomMain`, `_CategoryMTB`, `_Triggered`, `_FactionInteraction`, ...) | anything | `forced` false, `quest` null | yes (in `TryFire` and in comps) | storyteller | no |
| Deep drill: `StorytellerComp_DeepDrillInfestation.MakeIntervalIncidents` (MTB per usable drill, via `DeepDrillInfestationIncidentUtility.GetUsableDeepDrills`) | `DeepDrillInfestation` category incident | not forced | yes | this is a storyteller comp, so it is the storyteller path, not a separate one | no |
| Queued incidents: `IncidentQueue.IncidentQueueTick` -> `Storyteller.TryFire(queued: true)` | whatever was queued | whatever the enqueuer set | yes (`TryFire`) | see the queue-enqueuer rows below | depends |
| `StorytellerComp_DissolutionTriggered`, `_Triggered` enqueue | storyteller-def incident | not forced | yes | storyteller | no |
| `TileMutatorWorker_LavaFlow.Tick` (MTB 6 days, enqueues `LavaFlow`) | `LavaFlow` | not forced | yes | random, not storyteller | no |
| `ThreatsGenerator` via `QuestPart_ThreatsGenerator.MakeIntervalIncidents` (`IIncidentMakerQuestPart`), fired by `Storyteller.MakeIncidentsForInterval` | raids, mech clusters, etc. | `forced` true, `quest` set | yes | quest | yes (`parms.quest`) |
| `QuestPart_Incident.Notify_QuestSignalReceived` (built by `QuestNode_Incident`, `_CreateIncidents`, `_Raid`, `_ManhunterPack`, `QuestGen_Threat`) | any | `forced` true, `quest` set | yes | quest | yes |
| `QuestPart_RandomRaid` | `RaidEnemy`/`RaidFriendly` | `forced` true, `quest` set | yes | quest | yes |
| `QuestPart_SurpriseReinforcement.QuestPartTick` | `RaidEnemy` | not forced, **`quest` null** | no | quest | yes, but `parms.quest` does not show it |
| `SignalAction_Incident.DoAction` (spawned by `ComplexThreatWorker_RaidTerminal`, ancient complex terminal) | `RaidEnemy` | `forced` true, `quest` null | yes | scripted map content, not a quest part | no |
| `SitePartWorker_RaidSource.StartRaid` (Royalty site part; MTB per tick interval, `Rand.MTBEventOccurs`) | `RaidEnemy` | `forced` true, `quest` null | yes | quest-generated site, but a random roll | ambiguous: tied to a quest site, parms carry no quest |
| `TimedDetectionRaids.CompTickInterval` (`RimWorld.Planet`; started by `QuestPart_StartDetectionRaids` or site/world-object logic) | `RaidEnemy` | not forced, `quest` null | no | scripted timer after a player action | not a quest part |
| `ScenPart_PursuingMechanoids.FireRaid_NewTemp` | `RaidEnemy` | `forced` true, `quest` null | no | scenario script | no |
| `ScenPart_CreateIncident.Tick` | scenario-chosen (Eclipse, ToxicFallout, SolarFlare by default) | not forced; uses `DefaultParmsNow` | no | scenario | no |
| `GameCondition_DroughtInitial.GameConditionTick` | `Drought` | not forced | no | chained: game condition spawned by `IncidentWorker_MakeInitialDrought` fires a second incident after 240000 ticks | no |
| `IncidentWorker_CaravanMeeting.TryExecuteWorker` | `TravelerGroup` | forwards its own parms | no | chained incident | inherits the parent's parms |
| `GameComponent_Anomaly` level and void code (`incidentQueue.Add` at about lines 300, 500, 666): `levelDef.incidentsOnReached`, `VoidCuriosity`, `HarbingerTreeSpawn` | those incidents | `forced` true, `quest` null | yes (queue) | Anomaly progression script | no |
| `PsychicRitualToil_SummonAnimals`, `_SummonPitGate`, `_SummonShamblers`, `_VoidProvocation` (queue) | `FrenziedAnimals`, `HerdMigration`, `PitGate`, `ShamblerSwarm`, provocation incidents | most `forced` true; `VoidProvocation` sets `bypassStorytellerSettings` instead | yes (queue) | Anomaly rituals (player action) | no |
| `RitualAttachableOutcomeEffectWorker_FarmAnimalsWanderIn`, `_GauranlenPosSprout`, `_InsectJellyTunnels`; `RitualOutcomeEffectWorker_Skylantern` | `FarmAnimalsWanderIn`, `GauranlenPodSpawn`, `Infestation_Jelly`, `WanderersSkylantern` | not forced, `quest` null | no | Ideology ritual outcome (player action) | no |
| `CompAbilityEffect_RaidEnemy`, `_Infestation`, `_RandomAlliedMilitaryAid` | `RaidEnemy`, `Infestation` (forced), `RaidFriendly` | Infestation `forced` true, others not | no | pawn ability (player action) | no |
| `RoyalTitlePermitWorker_CallAid`, `FactionDialogMaker.CallForAid` | `RaidFriendly` | not forced | no | Royalty aid request (player action) | no |
| `FactionDialogMaker` trade requests (queue) | `OrbitalTraderArrival`, `TraderCaravanArrival` | `forced` true | yes (queue) | player request | no |
| `Dialog_ChooseNewWanderers` -> `Storyteller.TryFire` | `GameEndedWanderersJoin` | not forced | yes | game-ending flow | no |
| `MechhiveUtility.FireRaid` (queue; used by mechhive quests) | `RaidEnemy` | `forced` true, `quest` null | yes | quest script helper | arguably yes, but no `parms.quest` |
| `Instruction_DownRaider` | `RaidEnemy` | not forced | no | tutorial | no |
| Dev mode: `Verse.DebugActionsIncidents` (lines about 46, 78, 133, 327, 383, 442) and `Verse.DebugActionsMisc` (205, 219), `DebugToolsPawns` (gatherings) | any | `forced` true in nearly every menu | mixed | dev mode | no |
| `Verse.Pawn_HealthTracker` trait random disease (`randomDiseaseMtbDays`): calls `IncidentWorker_Disease.ApplyToPawns` directly, never `TryExecute` | a disease incident's effect | n/a | no | random, trait-driven | no |
| `PitGate.FireRandomIncidentByWeight`, `PitGate.TryFireIncident` | `PitGateIncidentDef` waves | n/a | own `CanFireNow()` | building tick; a different def type, not `IncidentDef` | no |
| `SteadyEnvironmentEffects.RollForRainFire` -> `ShortCircuitUtility.TryShortCircuitInRain` | short-circuit explosion and letter "Zzztt..." | n/a | n/a | random weather rule, no incident | no |

Notes on specific questions:

- **Game conditions:** nothing else fires incidents. `IncidentWorker_MakeGameCondition` makes a condition; only `GameCondition_DroughtInitial` chains into another incident. A condition can block incidents (`GameConditionDef.preventIncidents`, read in `CanFireNow`), but does not fire them.
- **Deep drill:** a storyteller comp. Players cannot separate it from the storyteller by `parms`. Its category is `DeepDrillInfestation`; `Difficulty.deepDrillInfestationChanceFactor <= 0` disables it independently.
- **Quest generation itself:** `IncidentWorker_GiveQuest` (a storyteller incident, via `StorytellerComp_RandomQuest` etc.) creates quests. Orbital scanner and ancient uplink (`CompOrbitalScanner.LocateSignal`, `CompAncientUplink.Notify_Hacked`) call `QuestUtility.GenerateQuestAndMakeAvailable` directly, not an incident. Switching `GiveQuest*` off stops new quests from the storyteller; the quest's own later incidents still carry `parms.quest`.
- **Short circuits other than the storyteller:** only the rain path. It fires when `Rand.Chance(0.02)` passes on ticks divisible by 97, then `0.2 * electric-buildings * rainRate`, for an unroofed `allBuildingsColonistElecFire` building that is powered and has `CompProperties_Power.shortCircuitInRain` or a battery with more than 100 stored. Core defs set the flag on buildings in `Buildings_Furniture.xml`, `Buildings_Joy.xml` and `Buildings_Misc.xml`. `IncidentWorker_ShortCircuit` (`ShortCircuitUtility.DoShortCircuit`) is only reached from the storyteller or dev mode.

## Detecting the source at the firing point

There is no field that says "storyteller". Practical signals:

- **Quest:** `parms.quest != null` covers `QuestPart_Incident`, `QuestPart_RandomRaid` and `QuestPart_ThreatsGenerator`. It misses `QuestPart_SurpriseReinforcement`, `MechhiveUtility.FireRaid` and `SitePartWorker_RaidSource`.
- **Storyteller vs other:** `Storyteller.TryFire` is the entry for the storyteller and queued incidents. A prefix on it can set a thread-static flag and a finalizer clear it, so a `TryExecute` prefix knows it was reached from there. Queued incidents from rituals, trade requests and Anomaly scripts also go through `TryFire(queued: true)`, so the flag does not separate them from the storyteller.
- **Dev mode:** debug menu delegates are lambdas in `Verse.DebugActionsIncidents` / `DebugActionsMisc` compiler-generated closures. Two ways to detect them: check `Prefs.DevMode` plus a stack-frame check for a declaring type starting with `Verse.DebugActions`, or set a thread-static flag in patches on the specific menu methods. Almost every dev incident sets `forced = true`, but so do many non-dev paths, so `forced` alone is not enough.
- **Allowing a known non-random caller:** a thread-static "allow" scope set by a prefix/finalizer on the caller method (for example `QuestPart_SurpriseReinforcement.QuestPartTick`) is more robust than a stack walk and costs nothing in the common case.

## Recommended patch point

A Harmony **prefix on `RimWorld.IncidentWorker.TryExecute(IncidentParms)`**, which returns false and sets `__result = false` when:

1. `this.def` is switched off in settings, and
2. `parms.quest == null` (not a quest event), and
3. the call is not inside an allow scope (dev-mode menu, plus the quest callers listed above whose parms carry no quest), and
4. the source is not one the player triggered on purpose, if the mod chooses to exempt those (see open questions).

Why this point:

- It is the one method every incident path funnels through, including paths that skip `CanFireNow` (abilities, rituals, scenario, timed raids, Drought chain, surprise reinforcement).
- Returning false skips `RecordIncidentFired`, the tale and the codex entry, and `Storyteller.TryFire` simply does not update `lastIncidentTick`.
- Side effects of a false result by caller: `ScenPart_CreateIncident` marks itself finished; `TimedDetectionRaids` does not count the raid or send its message; rituals, `CallAid` and `Skylantern` skip their success branch (for `CallAid` that means the favour is not charged); `QuestPart_*` ignores the result. That is consistent with "blocked", but a player-initiated source such as CallAid may deserve an exemption.

Complement, not replacement: a postfix on `IncidentWorker.CanFireNow(IncidentParms)` that returns false for switched-off incidents makes the storyteller pick another incident instead of wasting its roll on a blocked one (`TryFire` calls `CanFireNow` first, and so do the comps and `ThreatsGenerator`). It must not be the only block: `CanFireNow` is skipped by most non-storyteller paths, caches its result per worker per tick ignoring parms (`lastCheckCanRunTick`/`lastCanRunResult`), and is also called as a query by debug listers and `ThreatsGenerator.AnyIncidentPossible`.

Short circuit from rain needs its own patch because it is not an incident: a prefix on `ShortCircuitUtility.TryShortCircuitInRain(Thing)` that returns false (the method returns bool; false is its normal "did nothing" result) when the `ShortCircuit` setting is off.

Not covered by `TryExecute`: trait random disease (`Pawn_HealthTracker`, calls `IncidentWorker_Disease.ApplyToPawns`; patch `IncidentWorker_Disease.ApplyToPawns` or the call site if the disease switch should cover it), and `PitGate` waves (`PitGateIncidentDef`, a different def type, would need its own switch).

## 1.6

Signatures that this plan depends on match in `Krafs.Rimworld.Ref` 1.6.4871: `IncidentWorker.TryExecute`, `CanFireNow`, `TryExecuteWorker`, `IncidentParms.forced/quest/bypassStorytellerSettings`, `Storyteller.TryFire`, `ShortCircuitUtility.TryShortCircuitInRain`, `FiringIncident.sourceQuestPart`, `IIncidentMakerQuestPart.MakeIntervalIncidents`. Call sites and parms values for 1.6 are not verified (reference assemblies have no method bodies). Anomaly and Odyssey code in 1.6 may differ.

## Open uncertainties

- Which non-random, player-initiated paths (abilities, rituals, aid requests, trade requests) the mod should exempt. The decision stated for this research was "blocks storyteller and every other random source, not quest events or dev mode". By that wording the player-triggered rows above are not random, but a switched-off incident blocked from a ritual outcome will silently lose the ritual's reward. That is a product decision.
- Quest paths with no `parms.quest` (`QuestPart_SurpriseReinforcement`, `MechhiveUtility.FireRaid`, `SitePartWorker_RaidSource`) need an allow scope or caller-based detection. Whether `SitePartWorker_RaidSource` should count as a quest event is a judgement call; it is quest-created but rolls randomly.
- Dev-mode detection by stack inspection is reliable only for the vanilla debug menus; other mods' dev tools that call `TryExecute` will look like normal sources unless they run under `Prefs.DevMode`.
- Other mods can call `TryExecute` with whatever parms they like (not checked here; Incident Tweaker was deliberately not examined).
- The harness was not run: nothing here was confirmed in a running game. The rain short-circuit probabilities come from code, not observation.
- Not enumerated: every `QuestNode_*` that ends in a `QuestPart_Incident` (the node list above comes from files that reference the part), and `StorytellerComp` subclasses defined by DLC-specific XML outside Assembly-CSharp.
