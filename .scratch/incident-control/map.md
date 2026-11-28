# Map: Incident Control first release

Label: `wayfinder:map`. Tickets are the other files in this folder. Each ticket's front lines give its type, status, assignee (the claim) and blockers. The frontier is every open ticket with no assignee whose blockers are all closed.

## Destination

An implementation-ready spec, at `.scratch/incident-control/spec.md`, and a ticket breakdown for Incident Control's first release. The release covers:
- incident switches and multipliers
- raid arrival modes and strategies
- a raid multiplier for each faction
- infestations, including the darkness rule

## Notes

- RimWorld mod, 1.6 and 1.7. Read the repo's `AGENTS.md`, then `E:\Coding\Rimworld\GAME.md` for game facts. Game behaviour comes from the installed 1.7 `Assembly-CSharp.dll`, read with `ilspycmd`. 1.6 differences come from `Krafs.Rimworld.Ref` 1.6.4871 signatures. Never decompile or copy Incident Tweaker.
- The starting point is the idea spec in `KyleMHB/mod-ideas`, `specs/incident-control.md`. When this map reaches its destination, the working spec moves here and the mod-ideas spec keeps only the pitch and a link (decided while charting, 2026-11-27).
- Use the `domain-modeling` skill. Terms go in the repo's `GLOSSARY.md`.
- Research tickets record their findings on a `research/<name>` branch, which is pushed but never merged, with a pointer from the ticket.

## Decisions so far

- [How the storyteller picks incidents](05-storyteller-selection.md): categories have no rate of their own; it's set separately in each storyteller comp. The multiplier goes on `IncidentChanceFinal`, and switching off on `CanFireNow`. Category frequency needs a hook for each kind of comp, and lowering it is much easier than raising it.
- [What switching an incident off blocks](01-what-off-blocks.md): the storyteller and other random sources, but not quest events.
- [How faction raids are controlled](03-faction-raids.md): a raid multiplier for each faction, picked up automatically.
- [Where settings are stored](04-settings-scope.md): global only in the first release.
- [Which incidents fire from outside the storyteller](08-other-triggers.md): every incident runs through `IncidentWorker.TryExecute`, so patch it there. Quests are detected from `parms.quest` plus a few callers that need an allow scope. The rain short circuit isn't an incident.
- [How infestation cells are chosen, and how light counts](07-infestation-cells.md): vanilla's light check is only a soft score. A darkness rule needs two patches, one on the cell scoring and one on hive reproduction. The deep drill spawns insects but no hive.
- [How raids pick their faction, arrival mode and strategy](06-raid-selection.md): the faction, strategy and arrival mode are each chosen by weight, and each can be filtered there. Edge walk-in with an immediate attack doesn't fit mechanoids, orbit maps or some Odyssey factions, which reopened the raid fallback.
- [Which mods patch the same methods](09-overlapping-mods.md): almost every overlap stacks. The design constraints are to apply our patches at `Priority.Last`, key settings by `defName`, build the incident list late, keep the faction and strategy patches free of side effects, and null-guard the def. Rim War is the one real conflict: detect it, defer to it and warn. Incident Tweaker is warn-only.
- [Raid fallback when every option is off](02-raid-fallback.md): nothing is locked on. When nothing fits, that raid ignores the arrival switches first, then the strategy switches, then both, and vanilla chooses. Silent in play, with a dev-mode log line.
- [How the darkness rule behaves](11-darkness-rule.md): off by default. When it's on, hives can only appear where the game counts it as dark (glow 0.3 or less), and that includes hives spreading. The deep drill isn't covered by the rule but gets its own switch on the Infestations tab.

## Not yet specified

- **Testing seams.** Which harness batches prove each feature. These can be agreed once the patch points are known.
- **Ticket slicing and order.** How the first release splits into build tickets, and which slices are worth publishing early. This waits for the spec.
- **Compatibility handling.** The research is in. What's left is how warnings appear in the settings screen, and whether a load-order or in-game test is needed for Rim War and Vanilla Events Expanded.
- **Switches and multipliers.** Whether "off" is just a multiplier of 0 or a separate switch. The settings screen prototype will probably settle this.

## Out of scope

- [Category frequency](10-category-frequency.md): too complex for the first release, so nothing changes how often events happen. Incident multipliers only change odds within a category, and incidents alone in their category can only be switched off (user, 2026-11-28).
- Caravan incidents: they use a separate timing system. Left for a later effort (destination, 2026-11-27).
- Presets: left for a later effort (destination).
- Quest weights: a separate system. Left for a later effort (destination).
- Per-save settings: left for a later effort ([Where settings are stored](04-settings-scope.md)).
- Firing events from the settings list: dev mode already does this (idea spec non-goal).
