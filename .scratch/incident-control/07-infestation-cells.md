# How infestation cells are chosen, and how light counts

Type: wayfinder:research
Status: closed
Assignee:
Blocked by: none
Findings: branch `research/infestation-cells`, file `research/infestation-cells.md`

## Question

In RimWorld 1.7, and where 1.6 differs, how does the game choose where an infestation's hives spawn? We need to know:
- How `InfestationCellFinder` scores cells, and whether vanilla already checks light. If it does, at what threshold and using which glow measure (`GlowGrid` ground glow, sky glow, and so on).
- How the deep drill's infestation (`CompCreatesInfestations` or its 1.7 equivalent) and any other infestation sources pick cells. Does each go through the same finder?
- How hives spread from existing hives, and whether that uses the same cell choice.
- What happens when no cell qualifies. Does the incident fail cleanly, and does the storyteller pick something else?
- Where a **darkness rule** (only spawn where there is no light) would hook in so it applies to every source.

## Resolution

Researched by a subagent against the decompiled 1.7.5021 game. 1.6 was checked by signature only. The full findings are on the branch.

- **Vanilla already prefers dark cells, softly.** `InfestationCellFinder.GetScoreAt` scales a cell's score by its ground glow, which is at least 0.59 in the worst case. A lit cell is never excluded. Hives need a thick roof, so only artificial light counts.
- **Sources that use the finder:** the infestation incident, insect jelly and quest map checks.
- **Sources that don't:**
  - the deep drill, which spawns insects near the drill but no hive
  - hive reproduction, through `CompSpawnerHives.CanSpawnHiveAt`, which has no light check
  - the extra tunnels of an infestation
  - the infestation ability's set location
  - a quest's set location and its fallback near the map centre
- **No dark cell:** `CanFireNow` returns false, and the storyteller picks another incident.
- **Recommended patches:** a postfix on `GetScoreAt` that zeroes lit cells, and one on `CanSpawnHiveAt` that rejects lit cells. A threshold of 0.3 matches the game's own sense of "dark".
- **Risks:**
  - Hives spawn glow pods near themselves, so a strict rule can stop a cluster from spreading.
  - Harmony inlining of the private methods is untested.
