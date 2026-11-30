# First Workshop release

Type: build
Status: closed
Assignee: orchestrator (sonnet subagents)
Blocked by: 20-settings-and-raid-switches.md, 21-mech-cluster-switch.md, 22-darkness-rule.md
Recommended model: sonnet

Partly HITL: the user publishes, and approves the preview image and the Steam page.

## What to do

- Add a RimWorld Dev Tests adapter and the cases in [spec.md](spec.md), section Testing. Use the Templates RimWorld agent read route, and the harness guide for setup.
- Pass the harness `perf` batch and the `perf.*` cases, which `release-check` requires.
- Load with Vanilla Events Expanded once: the settings page opens and raids still generate.
- Make the Workshop preview image (Templates `Steam/workshop-page-guide.md`).
- Write the README, CHANGELOG and Steam description from their templates, with the unslop pass. Check the About.xml description still matches.
- Set `modVersion` for the release.
- Publish with the `steam-workshop-utils` skill, on the user's go-ahead.

## Done when

The mod is on the Workshop, with the tests and perf checks passing for 1.7 and the 1.6 build compiling.
