# Incident Control

The player's controls over which storyteller events happen and how raids arrive.

## Incidents

**Incident**:
One kind of event the game can fire, such as a raid, an infestation or a trader arriving.
_Avoid_: Event (in settings and code), story event

**Incident category**:
The group an incident is chosen from, such as big threats or misc. Incidents compete for a pick only within their category.
_Avoid_: Event type

**Multiplier**:
The player's factor on how likely one incident is, or how often raids come from one faction. 1 is vanilla.
_Avoid_: Weight, chance

**Switched off**:
An incident the player has blocked. It doesn't fire from the storyteller or any other random source, only from quests and dev mode.
_Avoid_: Disabled, removed

**Quest event**:
An incident fired as part of a quest the player has accepted. Switches never block it.
_Avoid_: Scripted event

**Random source**:
Anything other than a quest or dev mode that fires an incident: the storyteller, a building like the deep drill, or another incident.

## Raids

**Arrival mode**:
How raiders reach the map, such as walking in from the edge or landing in drop pods at the centre.
_Avoid_: Spawn type, entry

**Raid strategy**:
What raiders do once they arrive, such as attacking at once, besieging with mortars or sapping.
_Avoid_: Tactic, raid type

**Fallback raid**:
What a raid does when the player's switches leave it no allowed arrival mode or strategy. It's being decided again, in the ticket on the raid fallback.

**Faction multiplier**:
A multiplier on how often a faction is chosen to raid, available for every faction including modded ones.

## Infestations

**Darkness rule**:
The option that hives may only spawn where there is no light.
