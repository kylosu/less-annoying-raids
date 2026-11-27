# Raid fallback when every option is off

Type: wayfinder:grilling
Status: open
Assignee:
Blocked by: none

## Question

What happens when the player's switches leave a raid with no allowed arrival mode or strategy that fits its faction and map?

## History

On 2026-11-27, while charting, the user chose this: edge walk-in with an immediate attack can't be switched off, and it's the fallback. Rejected at the time: cancelling the raid, and using vanilla's choice for that raid.

## Reopened

Reopened on 2026-11-27, after [How raids pick their faction, arrival mode and strategy](06-raid-selection.md). That pair doesn't fit every raid:
- Mechanoids never use an immediate attack.
- Odyssey orbit maps, and the Salvagers and Traders Guild factions, only allow drop modes.

So the always-on option can't be one fixed pair. Choices to weigh:
- For each raid, fall back to vanilla's choice from all of its options.
- Pick the nearest allowed option, for example edge drop on orbit and staging for mechanoids.
- Make edge walk-in, edge drop and an immediate or staged attack all impossible to switch off.
