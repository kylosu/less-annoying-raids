# Settings page and raid switches

Type: build
Status: closed
Assignee: implementer (opus)
Blocked by: none
Recommended model: opus

Opus because the fallback flags are subtle: if they leak, every later raid silently ignores the player's switches.

## What to build

From [spec.md](spec.md), sections Settings, Raid switches and Fallback:
- The seven `bool` fields in `LessAnnoyingRaidsSettings`, saved with `Scribe_Values`, all defaulting to false.
- `SettingsCategory` and `DoSettingsWindowContents` in `LessAnnoyingRaidsMod`: one page with Raids, Events and Infestations headings, all seven checkboxes and their tooltips, the raid fallback note, and the Rim War and Winston Waves notes. Mech clusters and the darkness rule only need their checkboxes here; their patches come in their own tickets.
- The startup `Log.Warning` for Rim War and Winston Waves.
- The arrival-mode and strategy filter postfixes, with the quest exemption.
- The `RaidFallback` scope: the prefix on `ResolveRaidStrategy`, the arrival-mode safety net, clearing at entry and the finalizer, and the dev-mode log line.
- English keys in `Languages/English/Keyed/LessAnnoyingRaids.xml`.
- Replace the stale comment in `LessAnnoyingRaidsMod.cs` about the incident list.

## Done when

- Both builds compile and the translation check passes.
- In game on 1.7, the settings page shows the seven checkboxes and they survive a restart.
- With **Block drop pod raids** ticked, raids generated in dev mode against a surface colony never use a drop mode. The same holds for each blocked strategy.
- With every drop mode blocked on an orbit map, or every strategy a mechanoid raid can use, the raid still fires, there's no error, and the dev log line names what was ignored.
