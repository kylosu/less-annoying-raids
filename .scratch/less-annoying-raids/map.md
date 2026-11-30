# Map: Less Annoying Raids first release

Label: `wayfinder:map`. Tickets are the other files in this folder. Each ticket's front lines give its type, status, assignee (the claim) and blockers. The frontier is every open ticket with no assignee whose blockers are all closed.

## Destination

An implementation-ready spec, at `.scratch/less-annoying-raids/spec.md`, and a ticket breakdown for Less Annoying Raids's first release. The release is seven switches on one settings page ([Cut the first release to seven switches](16-rescope-to-seven-switches.md), user, 2026-11-30):
- raids: drop pod raids, drop pods inside the base, sieges, sappers, breach raids
- events: mech clusters
- infestations: the darkness rule

## Notes

- RimWorld mod, 1.6 and 1.7. Read the repo's `AGENTS.md`, then `E:\Coding\Rimworld\GAME.md` for game facts. Game behaviour comes from the installed 1.7 `Assembly-CSharp.dll`, read with `ilspycmd`. 1.6 differences come from `Krafs.Rimworld.Ref` 1.6.4871 signatures. Never decompile or copy Incident Tweaker.
- The starting point is the idea spec in `KyleMHB/mod-ideas`, `specs/less-annoying-raids.md`. When this map reaches its destination, the working spec moves here and the mod-ideas spec keeps only the pitch and a link (decided while charting, 2026-11-27).
- Use the `domain-modeling` skill. Terms go in the repo's `GLOSSARY.md`.
- Research tickets record their findings on a `research/<name>` branch, which is pushed but never merged, with a pointer from the ticket.
- Tickets closed before the rescope were written for the larger mod. Their facts about patch points still hold; their scope doesn't.

## Decisions so far

- [Cut the first release to seven switches](16-rescope-to-seven-switches.md): the release is the seven switches above, on one page with Raids, Events and Infestations sections. Everything else moves to Out of scope.
- [What switching an incident off blocks](01-what-off-blocks.md): the storyteller and other random sources, but not quest events. Applies to the mech cluster switch.
- [Where settings are stored](04-settings-scope.md): global only in the first release.
- [How the storyteller picks incidents](05-storyteller-selection.md) and [Which incidents fire from outside the storyteller](08-other-triggers.md): block mech clusters in `CanFireNow` and in `IncidentWorker.TryExecute`, detecting quests from `parms.quest`.
- [How raids pick their faction, arrival mode and strategy](06-raid-selection.md): arrival mode and strategy are each chosen by weight and can be filtered there.
- [Raid fallback when every option is off](02-raid-fallback.md): when nothing fits, that raid ignores the arrival switches first, then the strategy switches, then both, and vanilla chooses. Silent in play, with a dev-mode log line.
- [How infestation cells are chosen, and how light counts](07-infestation-cells.md) and [How the darkness rule behaves](11-darkness-rule.md): off by default; two patches, on cell scoring and on hive reproduction, so hives only appear and spread at glow 0.3 or less.
- [Which mods patch the same methods](09-overlapping-mods.md): patch at `Priority.Last`, keep the strategy patches free of side effects, null-guard the def, check the result for an empty pool.
- [How compatibility warnings appear](15-compatibility-warnings.md): of these, only the Rim War and Winston Waves notes and their startup log lines survive the rescope, shown above the settings. VEE gets one in-game check before release; Rim War isn't tested.

## Reached

The destination was reached on 2026-11-30. [spec.md](spec.md) holds the spec, including its testing table. The build tickets, in order:
1. [Settings page and raid switches](20-settings-and-raid-switches.md)
2. [Mech cluster switch](21-mech-cluster-switch.md) and [Darkness rule](22-darkness-rule.md), independent of each other
3. [First Workshop release](23-release.md)

## Not yet specified

Nothing. Testing and ticket slicing are settled in the spec and the build tickets.

## Out of scope

- A switch for every incident, with the Incidents tab's grouping, search, *Changed only* filter and *Reset all* ([Settings screen layout](12-settings-screen.md)), and the player-started incident rules ([Player-started incidents and site raids](14-player-started-sources.md)): more than the first release needs (user, 2026-11-30).
- Switches for every arrival mode and strategy, and the deep drill infestation switch: the release keeps only the five raid switches the user named (user, 2026-11-30).
- [Category frequency](10-category-frequency.md): too complex for the first release, so nothing changes how often events happen (user, 2026-11-28).
- Multipliers, for incidents and for factions ([How faction raids are controlled](03-faction-raids.md)): they only change the mix within a category or among raiding factions, never the pace (user, 2026-11-28).
- [Importing Incident Tweaker settings](13-tweaker-import.md), and the Incident Tweaker note: with no incident list, the two mods barely overlap (user, 2026-11-29 and 2026-11-30).
- Caravan incidents, presets, quest weights and per-save settings: left for a later effort.
- Firing events from the settings: dev mode already does this (idea spec non-goal).
