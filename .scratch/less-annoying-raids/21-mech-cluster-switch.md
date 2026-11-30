# Mech cluster switch

Type: build
Status: closed
Assignee: implementer (sonnet)
Blocked by: 20-settings-and-raid-switches.md
Recommended model: sonnet

## What to build

From [spec.md](spec.md), section Mech clusters:
- A `Priority.Last` postfix on `IncidentWorker.CanFireNow` that returns false for `MechCluster` when `blockMechClusters` is ticked and `parms.quest == null`, null-guarding `__instance.def`.
- Search the decompiled 1.7 game for anything that fires `MechCluster` without going through `CanFireNow`, other than quests and dev mode. Add the `TryExecute` prefix only if something turns up, and say what in the commit.

## Done when

- Both builds compile.
- In game with the box ticked, the storyteller never fires a mech cluster: `CanFireNow` is false for one from the storyteller and true for one with `parms.quest` set. Dev mode's "Execute incident" still fires one.
