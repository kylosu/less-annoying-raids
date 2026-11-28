# What category frequency means to the player

Type: wayfinder:grilling
Status: closed (out of scope)
Assignee:
Blocked by: none (05-storyteller-selection closed)

## Question

Incident Tweaker's multipliers only change an incident's odds against others in its category. What control should fix that, and what does it mean in play? For example, "orbital traders half as often", or "big threats less often", given how each storyteller comp decides when to fire.

This also covers whether the control is per category, per incident as a real frequency, or both, and how it interacts with the storyteller's pacing and difficulty.

Facts from [How the storyteller picks incidents](05-storyteller-selection.md) that this decision needs:
- Categories have no rate of their own. Frequency means something different for each kind of comp: the threat cycle, MTB comps, and Randy's single timer, where it only changes each category's share.
- Raising a cycle's count past a ceiling makes it fire nothing.
- Lowering is easy; raising is hard.
- Incidents alone in their pool ignore a weight multiplier.

## Out of scope

Ruled out of the first release by the user on 2026-11-28, as too complex. The first release doesn't change how often anything happens, so the destination no longer includes category frequency. It would need a separate hook for each kind of storyteller comp, raising it hits a ceiling, and Randy only allows changing shares.

What this leaves in the first release:
- Incident multipliers stay as they were decided. They change an incident's odds against the others in its category, not how many events happen.
- An incident that's alone in its category or fires from its own comp, such as orbital traders on Cassandra, can only be switched off. A multiplier between 0 and 1 does nothing for it.

If it comes back, it starts as a fresh effort. The research in [How the storyteller picks incidents](05-storyteller-selection.md) still holds.
