# Map: Incident Control first release

Label: `wayfinder:map`. Tickets are the other files in this folder. Each ticket's front lines give its type, status, assignee (the claim) and blockers. The frontier is every open ticket with no assignee whose blockers are all closed.

## Destination

An implementation-ready spec, at `.scratch/incident-control/spec.md`, and a ticket breakdown for Incident Control's first release. The release covers:
- incident switches
- raid arrival modes and strategies
- infestations, including the darkness rule

Everything is an on/off switch; nothing in the first release changes odds or frequency (user, 2026-11-28).

## Notes

- RimWorld mod, 1.6 and 1.7. Read the repo's `AGENTS.md`, then `E:\Coding\Rimworld\GAME.md` for game facts. Game behaviour comes from the installed 1.7 `Assembly-CSharp.dll`, read with `ilspycmd`. 1.6 differences come from `Krafs.Rimworld.Ref` 1.6.4871 signatures. Never decompile or copy Incident Tweaker.
- The starting point is the idea spec in `KyleMHB/mod-ideas`, `specs/incident-control.md`. When this map reaches its destination, the working spec moves here and the mod-ideas spec keeps only the pitch and a link (decided while charting, 2026-11-27).
- Use the `domain-modeling` skill. Terms go in the repo's `GLOSSARY.md`.
- Research tickets record their findings on a `research/<name>` branch, which is pushed but never merged, with a pointer from the ticket.

## Decisions so far

- [How the storyteller picks incidents](05-storyteller-selection.md): categories have no rate of their own; it's set separately in each storyteller comp. Switching off goes on `CanFireNow`. Category frequency needs a hook for each kind of comp, and lowering it is much easier than raising it.
- [What switching an incident off blocks](01-what-off-blocks.md): the storyteller and other random sources, but not quest events.
- [Where settings are stored](04-settings-scope.md): global only in the first release.
- [Which incidents fire from outside the storyteller](08-other-triggers.md): every incident runs through `IncidentWorker.TryExecute`, so patch it there. Quests are detected from `parms.quest` plus a few callers that need an allow scope. The rain short circuit isn't an incident.
- [How infestation cells are chosen, and how light counts](07-infestation-cells.md): vanilla's light check is only a soft score. A darkness rule needs two patches, one on the cell scoring and one on hive reproduction. The deep drill spawns insects but no hive.
- [How raids pick their faction, arrival mode and strategy](06-raid-selection.md): the faction, strategy and arrival mode are each chosen by weight, and each can be filtered there. Edge walk-in with an immediate attack doesn't fit mechanoids, orbit maps or some Odyssey factions, which reopened the raid fallback.
- [Which mods patch the same methods](09-overlapping-mods.md): almost every overlap stacks. The design constraints are to apply our patches at `Priority.Last`, key settings by `defName`, build the incident list late, keep the faction and strategy patches free of side effects, and null-guard the def. Rim War is the one real conflict: detect it, defer to it and warn. Incident Tweaker is warn-only.
- [Raid fallback when every option is off](02-raid-fallback.md): nothing is locked on. When nothing fits, that raid ignores the arrival switches first, then the strategy switches, then both, and vanilla chooses. Silent in play, with a dev-mode log line.
- [How the darkness rule behaves](11-darkness-rule.md): off by default. When it's on, hives can only appear where the game counts it as dark (glow 0.3 or less), and that includes hives spreading. The deep drill isn't covered by the rule but gets its own switch on the Infestations tab.
- [Settings screen layout](12-settings-screen.md): switches only, in three tabs. Incidents is a grouped list (by category, or by source on a toggle) with search and a *Changed only* filter. *Reset all* asks for confirmation. The Raids tab has arrival-mode and strategy checklists, and shows the fallback note once something is off. Infestations has the darkness rule, the deep drill switch and incident shortcuts.
- [Player-started incidents and site raids](14-player-started-sources.md): switches don't block what the player starts on purpose (abilities, rituals, aid and trade requests), and quest-site raids count as quest events. The rain short circuit and trait diseases follow their incident's switch. Rim War and Winston Waves raids go through.
- [How compatibility warnings appear](15-compatibility-warnings.md): one row of notes above the tabs for Rim War, Winston Waves and Incident Tweaker, shown only when the mod is loaded, with the raid notes repeated on the Raids tab and a startup log line for each. VEE gets one in-game check before release; Rim War isn't tested.

## Not yet specified

- **Testing seams.** Which harness batches prove each feature. These can be agreed once the patch points are known.
- **Ticket slicing and order.** How the first release splits into build tickets, and which slices are worth publishing early. This waits for the spec.

## Out of scope

- [Category frequency](10-category-frequency.md): too complex for the first release, so nothing changes how often events happen (user, 2026-11-28).
- Multipliers, for incidents and for factions ([How faction raids are controlled](03-faction-raids.md)): they only change the mix within a category or among raiding factions, never the pace, and do nothing for incidents on their own timer. Too little for the first release, which is switches only (user, 2026-11-28).
- [Importing Incident Tweaker settings](13-tweaker-import.md): only incidents set to 0 would carry over, for players upgrading from an older game version, and we've never seen the file format. If players ask, a later effort adds an on-demand import button (user, 2026-11-29).
- Caravan incidents: they use a separate timing system. Left for a later effort (destination, 2026-11-27).
- Presets: left for a later effort (destination).
- Quest weights: a separate system. Left for a later effort (destination).
- Per-save settings: left for a later effort ([Where settings are stored](04-settings-scope.md)).
- Firing events from the settings list: dev mode already does this (idea spec non-goal).
