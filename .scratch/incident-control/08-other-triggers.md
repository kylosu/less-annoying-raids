# Which incidents fire from outside the storyteller

Type: wayfinder:research
Status: closed
Assignee:
Blocked by: none
Findings: branch `research/other-triggers`, file `research/other-triggers.md`

## Question

In RimWorld 1.7 with all DLCs, which code paths fire an incident without the storyteller choosing it? Examples include buildings like the deep drill, game conditions, other incidents that chain, rituals, and quests (`QuestNode`s that fire incidents).

For each path we need:
- what it fires
- how to detect it at the point of firing
- whether it is a quest event

[What switching an incident off blocks](01-what-off-blocks.md) blocks every path except quests and dev mode. Also check the report from Incident Tweaker's comments that short circuits still happen at 0, and find what else fires them.

## Resolution

Researched by a subagent against the decompiled 1.7.5021 game. 1.6 was checked by signature only. The full findings are on the branch.

- **Where to block.** Every incident runs through `IncidentWorker.TryExecute`, so a prefix there that returns false blocks every source. A postfix on `CanFireNow` makes the storyteller pick another incident instead of losing its roll. `CanFireNow` alone isn't enough, because abilities, rituals, scenario parts, `TimedDetectionRaids` and others skip it.
- **The deep drill** is a storyteller comp, so it's already covered.
- **Other sources:**
  - the Drought chain
  - the caravan meeting, which chains TravelerGroup
  - Ideology and Anomaly rituals
  - Anomaly progression
  - abilities
  - Royalty aid and trade requests
  - scenario parts
  - `TimedDetectionRaids`
  - the tutorial
  - `LavaFlow`
- **Quest events.** `parms.quest != null` covers most of them. It misses `QuestPart_SurpriseReinforcement`, `MechhiveUtility.FireRaid` and `SitePartWorker_RaidSource`, which need an allow scope on their callers.
- **Dev mode.** `forced` isn't a reliable sign. Detect it from the debug-action caller instead.
- **The rain short circuit** isn't an incident. `SteadyEnvironmentEffects.RollForRainFire` calls `ShortCircuitUtility.TryShortCircuitInRain` directly, so blocking Zzztt needs its own patch.
- **Not covered by the `TryExecute` patch:** trait diseases (`IncidentWorker_Disease.ApplyToPawns`) and PitGate waves.
- **Left open**, now the ticket [Player-started incidents and site raids](14-player-started-sources.md).
