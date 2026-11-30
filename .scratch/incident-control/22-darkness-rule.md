# Darkness rule

Type: build
Status: closed
Assignee: implementer (sonnet)
Blocked by: 20-settings-and-raid-switches.md
Recommended model: sonnet

## What to build

From [spec.md](spec.md), section Darkness rule:
- A postfix on `InfestationCellFinder.GetScoreAt` that sets the score to 0 for a cell with ground glow above 0.3 when `darknessRule` is ticked.
- The same test in a postfix on `CompSpawnerHives.CanSpawnHiveAt`. Don't patch `TrySpawnChildHive`.

## Done when

- Both builds compile.
- In game with the box ticked, on a map with a lit roofed area and a dark one, infestation cells are only found in the dark area, and a hive in the dark doesn't spread into lit cells beside it. With the box unticked, vanilla behaviour returns.
- Harmony reaches both methods: check that the patches run (inlining is untested).
