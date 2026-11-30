# Raid fallback when every option is off

Type: wayfinder:grilling
Status: closed
Assignee:
Blocked by: none

## Question

What happens when the player's switches leave a raid with no allowed arrival mode or strategy that fits its faction and map?

## History

On 2026-11-27, while charting, the user chose this: edge walk-in with an immediate attack can't be switched off, and it's the fallback. Rejected at the time: cancelling the raid, and using vanilla's choice for that raid. **Superseded by the resolution below.**

## Reopened

Reopened on 2026-11-27, after [How raids pick their faction, arrival mode and strategy](06-raid-selection.md). That pair doesn't fit every raid:
- Mechanoids never use an immediate attack.
- Odyssey orbit maps, and the Salvagers and Traders Guild factions, only allow drop modes.

So the always-on option can't be one fixed pair. Choices to weigh:
- For each raid, fall back to vanilla's choice from all of its options.
- Pick the nearest allowed option, for example edge drop on orbit and staging for mechanoids.
- Make edge walk-in, edge drop and an immediate or staged attack all impossible to switch off.

## Resolution

Decided with the user on 2026-11-28.

- **Nothing is locked on.** Every arrival mode and strategy can be switched off, edge walk-in and immediate attack included. This replaces the decision in History.
- **When nothing fits, the raid ignores some of the player's switches, for that raid only.** Vanilla then chooses from what fits the raid's faction and map. This works for modded factions, strategies and arrival modes with no list to maintain. Rejected: a hand-built ladder of nearest options (it can't know about modded defs), locking several options on (takes control away and still fails for modded drop-only or no-walk-in factions), and cancelling the raid (rejected while charting; it silently changes difficulty).
- **Relax one set at a time, keeping strategy switches longest:**
  1. Keep the player's strategy switches and ignore their arrival-mode switches.
  2. If no allowed strategy fits even then, ignore the strategy switches and keep the arrival-mode switches.
  3. Only if that fails too, ignore both.

  Strategies are where the big difficulty jumps are (siege, sappers, breaching). Arrival modes are what the map and tech level usually rule out. Examples: on orbit with every drop mode off, step 1 gives a drop with an allowed strategy. Mechanoids with immediate attack and staging off reach step 2, so they get a vanilla strategy but the player's arrival choices still hold.
- **Silent in play.** In dev mode only, write a plain log line (`Log.Message`, never `Log.Error`) naming the raid and which switches were ignored. Any warning on the settings screen belongs to [Settings screen layout](12-settings-screen.md).

### Notes for the spec

- Filter arrival modes in `PawnsArrivalModeWorker.CanUseWith`, not only by weight. `ModeWeight` raises a weight of 0 back to `minSpaceSelectionWeight` on space maps. `CanUseStrategy` tests `CanUseWith`, so a strategy whose allowed modes are all off drops out early. That leaves the strategy step as the place an empty pool shows up.
- Use a guard around `IncidentWorker_RaidEnemy.ResolveRaidStrategy` (and around `IncidentWorker_Raid.TryResolveRaidArriveMode` as a safety net) to run the three steps. Each step re-runs vanilla's selection with fewer of our filters active, so vanilla's "defaulting to ImmediateAttack/EdgeWalkIn" error never fires because of us.