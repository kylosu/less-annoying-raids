# Settings screen layout

Type: wayfinder:prototype
Status: closed (superseded by 16-rescope-to-seven-switches.md, 2026-11-30)
Assignee:
Blocked by: none (category frequency ruled out of scope)

## Question

How should the settings screen look and behave? It has the Incidents, Raids and Infestations tabs. The questions are:
- How incidents are grouped (by category, by source mod or DLC, or both) and how search works.
- Whether "off" is a separate switch or a multiplier of 0.
- How to show that a multiplier does nothing for an incident that's alone in its category or has its own timer, such as orbital traders. Only switching it off works.
- Where the Infestations tab puts the darkness rule and the deep drill infestation switch. That switch is the same setting as the incident's own switch in the incident list ([How the darkness rule behaves](11-darkness-rule.md)).
- How a changed value is marked and reset.
- How the faction multipliers and the arrival mode and strategy switches are laid out. Nothing is locked on, but a raid with nothing that fits ignores some switches ([Raid fallback when every option is off](02-raid-fallback.md)), so whether to say that on the screen is a question here.

A rough mockup to react to, linked from this ticket.

## Resolution

Decided by the user, 2026-11-28, against the mockup `prototype-settings-screen.html`, kept on the throwaway branch `prototype/settings-screen` (three variants, `?variant=A|B|C`; it still shows multipliers, which were ruled out partway through).

While working this ticket the user ruled **all multipliers out of scope**, for incidents and factions (map, Out of scope). That removed the questions about "off" versus a multiplier of 0, and about incidents a multiplier can't affect. Every control below is an on/off switch.

**Incidents tab**
- One scrolling list grouped under collapsible headers (variant A). Each row is a checkbox and the incident's label, with a tag naming its source mod or DLC.
- Grouped by category by default. A *Group by* toggle switches to grouping by source mod or DLC, and the row tag then shows the category.
- Search matches the label, the defName and the mod name.
- A *Changed only* filter (from variant C) shows just the switched-off incidents.

**Changed entries and reset**
- A switched-off row is greyed out with a gold mark. There's no reset button on each row, since ticking the checkbox again is the reset.
- The toolbar shows *N switched off* and has *Reset all*, which asks for confirmation before switching everything back on, because settings are global and have no undo. Each tab resets only its own settings.

**Raids tab**
- One column with two checklists: arrival modes, then raid strategies.
- Each option's tooltip says which factions or maps can't use it (facts from [How raids pick their faction, arrival mode and strategy](06-raid-selection.md)).
- The fallback note ([Raid fallback when every option is off](02-raid-fallback.md)) shows only when at least one arrival mode or strategy is switched off.

**Infestations tab**
- *Hives*: the darkness rule checkbox, off by default.
- *Deep drill*: the deep drill infestation switch, tagged "also in Incidents list". It's the same setting as that incident's row, not a second one.
- *Infestation incidents*: shortcut switches for the infestation-type incidents, which are the same settings as their Incidents rows.

Rejected: variant B's list with a detail pane (a click per incident), variant C's dense table with preset dropdowns, raid toggle chips, and a reset button on each row.

Left for the compatibility fog on the map: where warnings for Rim War and Incident Tweaker appear on this screen.
