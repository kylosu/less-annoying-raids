# Importing Incident Tweaker settings

Type: wayfinder:grilling
Status: closed (out of scope)
Assignee:
Blocked by: none

## Question

Should the first release import a player's Incident Tweaker settings? Reading its settings file is data, not its code. Should it be offered once, on demand, or not at all? This decides whether the feature belongs to this map, or is ruled out of scope.

## Out of scope

The user ruled this out of the first release on 2026-11-29. The first release is switches only, so the only Incident Tweaker setting that converts cleanly is an incident at 0, and every other multiplier would be dropped. We've never seen a copy of its settings file, and its format can't come from its code. Incident Tweaker also has no 1.6 or 1.7 build, so the import would only help players whose Config folder still holds a file from an earlier game version. Switching a handful of incidents off by hand is quick with search and the *Changed only* filter.

If players ask after release, the version to build is an on-demand *Import from Incident Tweaker* button in the settings, not a prompt on load. It starts as a fresh effort, and it needs a sample settings file first.
