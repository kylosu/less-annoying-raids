# Which mods patch the same methods

Type: wayfinder:research
Status: closed
Assignee:
Blocked by: none (all four research tickets closed)
Findings: branch `research/overlapping-mods`, file `research/overlapping-mods.md`

## Question

Once the patch points are known, which popular mods patch the same methods or change the same values? Check at least:
- Vanilla Events Expanded
- Incident Tweaker (its behaviour from its page only)
- Raid and Event Manager
- No Center Drop Raids
- Rim War
- common infestation mods
- storyteller mods

For each one, say how it would combine with ours: multiplied, overridden, or conflicting. Use the RimWorld Logs DB route in the Templates RimWorld guide if a key is set up.

## Resolution

Researched by a subagent. It decompiled the locally installed mods, read the public Workshop pages for mods that aren't installed, and read Incident Tweaker's Workshop page only. Nothing was tested in game. The full table is on the branch.

- **Most overlaps stack.** Nearly every overlapping patch is a postfix that either ANDs a boolean or multiplies a float. Our "off" wins, and our multipliers multiply with theirs.
- **Vanilla Events Expanded** removes incident defs and overwrites `baseChance` at startup. Build our incident list when the settings open, keep saved keys for defs that are missing, and run our patches at `Priority.Last`.
- **Vanilla Expanded Framework** picks the strategy again using plain `SelectionWeight`. A tuned weight is lost there, but a weight of 0 still works through `CanUseWith`. Don't transpile `StorytellerComp_Disease`, because VEF already does.
- **Simple Leadership** forces Siege after the strategy is picked. Add a `Priority.Last` postfix on `ResolveRaidStrategy` and `TryResolveRaidArriveMode` to guard against it.
- **Infestation mods** skip `GetScoreAt` with a prefix. A postfix still runs after that, so a postfix is the right choice.
- **Raid workers from other mods,** such as Dire Raids, Factional War, Winston Waves and Landmarks Expanded, have their own raid incidents. Key settings by `defName`, and patch the shared methods rather than `RaidEnemy`'s.
- **Rim War** is the one real conflict. It vetoes vanilla raids and traders, and its `TryExecute` prefix sets `__instance.def` to null, so null-guard our patches. Warn about it, and detect it and defer to it. Its warband raids go through `RaidEnemy`, which raises a question added to [Player-started incidents and site raids](14-player-started-sources.md).
- **Winston Waves** replaces storyteller raids with its own waves. Note the clash in the settings.
- **Raid and Event Manager** only patches XML, so it stacks with ours. It can empty the raid pool before our filter runs, so the empty-pool guard must check the result.
- **Incident Tweaker** does the same job, so the chances multiply. Detect it by packageId and warn.
- **Progression storytellers** simulate raids by calling the faction and strategy methods, so those patches must have no side effects.
- **Left open:**
  - the mechanisms of Incident Tweaker, No Center Drop Raids, No Drop Raids and No Infestation
  - Rim War's current build
  - load-order effects, which weren't tested
  - mods checked only from their 1.6 DLLs
