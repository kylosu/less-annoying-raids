# Less Annoying Raids

The player's controls over which storyteller events happen and how raids arrive.

## Incidents

**Incident**:
One kind of event the game can fire, such as a raid, an infestation or a trader arriving.
_Avoid_: Event (in settings and code), story event

**Switched off**:
An incident, arrival mode or raid strategy the player has blocked. A switched-off incident doesn't fire from the storyteller or any other random source, only from quests and dev mode. In the first release only mech clusters, drop pod arrival modes, sieges, sappers and breach raids can be switched off.
_Avoid_: Disabled, removed

**Quest event**:
An incident fired as part of a quest the player has accepted, including raids from a quest's site and its surprise reinforcements, which don't carry the quest in their parms. Switches never block it.
_Avoid_: Scripted event

**Random source**:
Anything other than a quest or dev mode that fires an incident: the storyteller, a building like the deep drill, or another incident. Raids from mods with their own raid system, such as Rim War and Winston Waves, aren't treated as random sources.

## Raids

**Arrival mode**:
How raiders reach the map, such as walking in from the edge or landing in drop pods at the centre.
_Avoid_: Spawn type, entry

**Raid strategy**:
What raiders do once they arrive, such as attacking at once, besieging with mortars or sapping.
_Avoid_: Tactic, raid type

**Fallback raid**:
What a raid does when the player's switches leave it no allowed arrival mode or strategy that fits its faction and map. For that raid only, it ignores the player's arrival-mode switches. If that isn't enough, it ignores the strategy switches instead, and if that still fails, both. Vanilla then chooses from what fits. No option is locked on.
_Avoid_: Default raid

## Infestations

**Darkness rule**:
The option that hives may only appear where the game counts it as dark, the level at which colonists call a place dark. It covers new infestations and hives spreading from existing ones. It's off by default.
_Avoid_: Light rule
