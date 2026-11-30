# Cut the first release to seven switches

Type: wayfinder:grilling
Status: closed
Assignee:
Blocked by: none

## Question

The map had grown to a switch for every incident, with grouping, search, filters and compatibility notes. What does the first release actually need to block?

## Resolution

Decided by the user, 2026-11-30. The first release is seven switches and nothing else. Each one is on (vanilla) by default, except the darkness rule, which was already off by default.

**Raids**

| Switch | What it blocks |
| --- | --- |
| Drop pod raids | Arrival modes `EdgeDrop`, `EdgeDropGroups`, `CenterDrop`, `RandomDrop` |
| Drop pods inside the base | `CenterDrop`, `RandomDrop` only, for players who accept edge drops |
| Sieges (mortars) | Strategy `Siege` |
| Sappers | Strategy `ImmediateAttackSappers` |
| Breach raids | Strategies `ImmediateAttackBreaching`, `ImmediateAttackBreachingSmart` |

`MechClusterDrop` isn't a raid arrival mode the player picks from, so the drop pod switches leave it alone. The mech cluster switch covers it.

**Events**

| Switch | What it blocks |
| --- | --- |
| Mech clusters | Incident `MechCluster` from the storyteller and other random sources. Quest events still fire ([What switching an incident off blocks](01-what-off-blocks.md)). |

**Infestations**

| Switch | What it does |
| --- | --- |
| Darkness rule | Hives only appear, and only spread, where the game counts it as dark ([How the darkness rule behaves](11-darkness-rule.md)) |

Def names checked against the installed 1.7 `Data` folder. Breach strategies sit in Core there.

**What carries over:** the raid fallback ([Raid fallback when every option is off](02-raid-fallback.md)), the darkness rule's patches, settings stored globally, patches at `Priority.Last` with a null guard on the def, and the quest exception for mech clusters.

**What drops out:** the Incidents tab and its grouping, search, filters and reset; switches for every arrival mode and strategy; the deep drill switch; the player-started incident rules; the Incident Tweaker note. These move to Out of scope on the map. The settings screen becomes one page with three short sections (Raids, Events, Infestations), which replaces [Settings screen layout](12-settings-screen.md). The Rim War and Winston Waves notes from [How compatibility warnings appear](15-compatibility-warnings.md) stay, because they still affect the raid switches.
