# How compatibility warnings appear

Type: wayfinder:grilling
Status: closed
Assignee:
Blocked by: none

## Question

[Which mods patch the same methods](09-overlapping-mods.md) settled that Rim War, Winston Waves and Incident Tweaker are detected by packageId and noted, with nothing disabled. [Player-started incidents and site raids](14-player-started-sources.md) settled that Rim War and Winston Waves raids go through. What's left:
- Where and how the notes appear on the settings screen ([Settings screen layout](12-settings-screen.md)), and what each one says.
- Whether detected mods also get a line in the log.
- Whether the release needs an in-game test with Vanilla Events Expanded (installed locally) or Rim War (not installed), or whether the research is enough.

## Resolution

Decided by the user, 2026-11-30, accepting all four recommendations.

**Where the notes appear**
- One row of notes above the three tabs, so it shows on every tab. Each note appears only when its mod is loaded (detected by packageId). The wording, to be translated like all player-facing text:
  - **Rim War:** Rim War is loaded. It replaces most storyteller raids with its own warbands, which these switches don't block. Arrival-mode and strategy switches may not apply to warbands.
  - **Winston Waves:** Winston Waves is loaded. Its waves aren't blocked by these switches.
  - **Incident Tweaker:** Incident Tweaker is loaded. Both mods control incidents. An incident switched off in either one won't fire.
- The Raids tab repeats the Rim War and Winston Waves notes under its fallback note.

**Log**
- One warning line at startup for each detected mod, so it shows up in bug reports from players who never opened the settings.

**Testing**
- **Vanilla Events Expanded** (installed locally): one in-game check before release. With VEE switching some incidents off, the Incidents list still builds, the incidents VEE removed don't appear, and a saved switch for a removed incident survives a reload.
- **Rim War** (not installed): no test. Ship the warning and the null guard on `__instance.def`, then fix anything players report.
