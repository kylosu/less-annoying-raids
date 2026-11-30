# How the storyteller picks incidents

Type: wayfinder:research
Status: closed
Assignee:
Blocked by: none
Findings: branch `research/storyteller-selection`, file `research/storyteller-selection.md`

## Question

In RimWorld 1.7, and where 1.6 differs, how does a storyteller go from a tick to a fired incident? We need to know:
- How the storyteller comps decide when to fire and which category to use (`StorytellerComp_*`, `IncidentCategoryDef`).
- How an incident is chosen within a category: `IncidentDef.baseChance`, `BaseChanceThisGame`, `ChanceFactorNow`, and the weighting.
- Which methods to patch to apply a **multiplier** to one incident, and a frequency to a whole category, without editing defs.
- Why an incident that is alone in its category, or fired by its own comp (orbital traders, for example), ignores a weight multiplier.
- What "frequency" could mean for a whole category given how each comp works, for example the threat cycle compared with random comps.

## Resolution

Researched by a subagent against the decompiled 1.7.5021 game. 1.6 was checked by signature only. The full findings are on the branch.

- **How a tick becomes an incident.** Every 1000 ticks, `Storyteller.StorytellerTick` asks each storyteller comp for incidents, once per map, caravan and the world. Each one goes through `TryFire`, which runs `CanFireNow` and then `TryExecute`.
- **Categories have no frequency of their own.** `IncidentCategoryDef` has no rate or weight. All the timing is in the comps.
- **Choosing within a category.** The weight is `StorytellerComp.IncidentChanceFinal`, which combines `BaseChanceThisGame`, the population factors, `ChanceFactorNow` and a recency factor. A single candidate with a weight above 0 is always picked, which is why a multiplier does nothing for an incident alone in its pool. A weight of 0 does remove it.
- **Comps that never use that weight:**
  - `ThreatsGenerator`
  - `Disease`, which goes by biome
  - `CategoryIndividualMTBByBiome`
  - `DeepDrillInfestation`
  - every comp with a fixed incident, such as the orbital trader `OnOffCycle`, `FactionInteraction`, `SingleMTB` and `ShipChunkDrop`
- **Patch points:**
  - For a multiplier, postfix `IncidentChanceFinal`, or the `BaseChanceThisGame` getter, but not both.
  - For switching off, postfix `CanFireNow`.
- **Category frequency needs a hook for each kind of comp:**
  - For `OnOffCycle`, scale `IncidentCycleUtility.IncidentCountThisInterval`. Above about `onDays*0.9/minSpacingDays`, the cycle fires nothing.
  - For MTB comps, scale the `mtb` passed to `Rand.MTBEventOccurs`.
  - Randy's `RandomMain` uses one global timer, so category weights only change each category's share, not the total.
  - To lower frequency only, thin `Storyteller.MakeIncidentsForInterval`.
- **Pitfalls:**
  - The comps' methods are iterators, so knowing which comp is running needs a transpiler on `MoveNext`.
  - Thinning `ThreatBig` to 0 stops Randy firing anything after day 13. Emptying the pool through `CanFireNow` avoids this.
  - Editing `props.mtbDays` would break "patch behaviour, not defs".
- **Left open:**
  - Whether the seeded `OnOffCycle` schedule shifts in a running save.
  - How to show disease and biome-MTB incidents.
  - DLC patch folders weren't checked for extra comps.
