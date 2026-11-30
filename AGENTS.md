# Project instructions

Read and follow `E:\Coding\Templates\AGENTS.md`. For RimWorld game knowledge read `E:\Coding\Rimworld\AGENTS.md` and its `GAME.md`.

Less Annoying Raids (packageId `kylemhb.lessannoyingraids`) lets players switch off or tune incidents, raid arrival modes, raid strategies and infestations, for RimWorld 1.6 and 1.7. Harmony is the only dependency. The spec is `specs/less-annoying-raids.md` in `KyleMHB/mod-ideas` (issue #5); tickets go in `.scratch/less-annoying-raids/`.

## Rules

- Written from scratch. Incident Tweaker (Workshop 2051895989) has no source or licence: read about what it does, never decompile or copy it.
- Patch behaviour, not defs. Settings are applied by Harmony patches at the point the game reads chances or picks options, so removing the mod restores vanilla.
- Player-facing text goes through `Translate()` with keys starting `LessAnnoyingRaids_` (see the Templates RimWorld guide, "Translatable by default").

## Layout

- `Source/`: the mod's C#. Intermediates go to `work/obj/<version>/`.
- `1.6/Assemblies`, `1.7/Assemblies`: build output, selected by `LoadFolders.xml`. There is no root `Assemblies/`.
- `Languages/English/Keyed/LessAnnoyingRaids.xml`: English text.

## Commands

- Build 1.7: `dotnet build Source/LessAnnoyingRaids.csproj -c Release`
- Build 1.6: `dotnet build Source/LessAnnoyingRaids.csproj -c Release -p:RimWorldVersion=1.6` (net472 against `Krafs.Rimworld.Ref` 1.6.4871; the installed game is 1.7, so 1.6 is compile-checked only)
- Translation check: runs after every build; by hand, `python ../RimWorldTranslate/rwtranslate.py --mod . check`
- Deploy both builds to `RimWorld/Mods/LessAnnoyingRaids`: `powershell -ExecutionPolicy Bypass -File deploy.ps1`
- Enable the commit hook once per clone: `git config core.hooksPath .githooks`
