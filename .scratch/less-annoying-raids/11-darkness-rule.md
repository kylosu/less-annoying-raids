# How the darkness rule behaves

Type: wayfinder:grilling
Status: closed
Assignee:
Blocked by: none (07-infestation-cells closed)

## Question

How should "infestations only spawn in darkness" behave?
- Is the threshold fixed at fully dark, or a slider?
- Does it also apply to hives spreading from existing hives, and to the deep drill?
- What does the player see when no dark cell exists?
- Is it on by default?

Facts from [How infestation cells are chosen](07-infestation-cells.md) that this decision needs:
- The deep drill spawns insects without hives.
- Glow pods can stop a hive cluster from spreading under a strict rule.
- Set locations from abilities and quests bypass the finder.

## Resolution

Decided with the user on 2026-11-28.

- **"Dark" means the game's own dark: ground glow of 0.3 or less**, the level at which colonists call a place dark (`GlowGrid.PsychGlowAtGlow`). A cell lit above that can't get a hive. The threshold is fixed, with no slider. Rejected: fully unlit only (every lamp's faint edge would protect a large area, so infestations would almost stop), and a slider (one more setting to explain, for little gain).
- **It also applies when hives spread.** New hives growing from an existing hive need a dark cell too, so one dark corner can't spread into a lit room. The hives' own glow pods count as light like any other, so clusters spread more slowly. Rejected: only new infestations (leaves that hole), and ignoring the pods' light (needs custom light maths, since the glow grid adds all light together).
- **Off by default.** Installing the mod changes nothing until the player switches it on.
- **No dark cell anywhere:** the infestation can't fire and the storyteller picks a different event, the same as vanilla when no cell fits. Nothing shows in play.
- **Deep drill infestations aren't covered by the rule.** They spawn insects at the drill and never make a hive. At the user's request they get their own on/off switch on the Infestations tab. It's the same setting as the deep drill infestation incident's switch in the incident list, shown in both places, not a second setting. Placement belongs to [Settings screen layout](12-settings-screen.md).
- **Set locations aren't covered.** The infestation ability and quests that choose the cell keep their cell, which matches [What switching an incident off blocks](01-what-off-blocks.md).

### Notes for the spec

- Postfix `InfestationCellFinder.GetScoreAt`: when `__result > 0` and `map.glowGrid.GroundGlowAt(cell) > 0.3`, set it to 0. That covers the infestation and insect jelly incidents, their `CanFireNow` checks and the quest map checks.
- Postfix `CompSpawnerHives.CanSpawnHiveAt` the same way. That covers hive reproduction and an infestation's second and later tunnels. Don't patch `TrySpawnChildHive`, because map generation calls it.
- The rule only applies when a cell is chosen. A hive that becomes lit later stays.
- Check in game that Harmony reaches both private methods (inlining is untested).
