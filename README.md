# Less Annoying Raids

Less Annoying Raids lets you block the raid types and events you hate and leave the rest of the storyteller alone. It adds seven checkboxes to the mod settings, all off by default, for RimWorld 1.6 and 1.7. Harmony is the only dependency.

## Features

- **Block drop pod raids.** Raiders never arrive by drop pod, at the map edge or inside the base.
- **Block drop pods inside the base.** Raiders never drop onto your colony or scatter in pods across the map. Edge drops are still allowed. This switch is greyed out while the first one is ticked, since that already covers it.
- **Block sieges.** No mortar siege camps. Sieges only happen on surface maps and only from factions that can besiege.
- **Block sappers.** Raiders never dig through walls and rock.
- **Block breach raids.** Raiders never come with breaching weapons.
- **Block mech clusters.** The storyteller and other random sources never land a mech cluster.
- **Hives only in the dark.** Hives can only appear or spread where the ground glow is 0.3 or lower, which is the game's own threshold for dark. Glow pods from hives count as light.

The mod patches the game's choices as they are made, so it adds no defs. It saves nothing to your save file, and you can add it to an existing save or remove it from one.

## Usage

Open Options, then Mod settings, then Less Annoying Raids, and tick the switches you want. Settings are global, not per save.

## Limits

- Quests are exempt from every switch. A quest raid keeps its drop pods or siege, and a quest can still bring a mech cluster.
- If no allowed option fits a raid, the raid ignores some of the ticked switches for that raid so that it still happens. The settings page says so when a raid switch is ticked.
- Rim War warbands and Winston Waves are not blocked. The settings page shows a note when either mod is loaded.
- The darkness rule does not cover the deep drill. A hive that becomes lit after it appears stays.

## Installation

Subscribe on the [Steam Workshop](https://steamcommunity.com/sharedfiles/filedetails/?id=3848782107), or copy the mod folder into `RimWorld/Mods`. Harmony must load before Less Annoying Raids.

## Building from source

Requires the .NET SDK.

- RimWorld 1.7: `dotnet build Source/LessAnnoyingRaids.csproj -c Release`
- RimWorld 1.6: `dotnet build Source/LessAnnoyingRaids.csproj -c Release -p:RimWorldVersion=1.6`

Output goes to `1.7/Assemblies` and `1.6/Assemblies`. `deploy.ps1` copies both builds to `RimWorld/Mods/LessAnnoyingRaids`.

## Credits

Less Annoying Raids is written from scratch. Incident Tweaker by another author covers similar ground, and its source was not used.

## License

Released under the **GNU General Public License v3.0**. See [`LICENSE`](LICENSE) for the complete terms.

Commercial use is allowed. Distributed modified versions must remain under GPLv3 and make corresponding source available as required by the license.

## Links

Support me on Ko-fi, or ask about my mods on Discord.

[![Support me on Ko-fi](https://img.shields.io/badge/Support_me_on_Ko--fi-72a4f2?style=for-the-badge&logo=kofi&logoColor=white)](https://ko-fi.com/I7L525WMJ6)
[![Discord](https://img.shields.io/badge/Discord-Join_the_server-5865F2?style=for-the-badge&logo=discord&logoColor=white)](https://discord.gg/jSdyTbSYWQ)
[![GitHub Repository](https://img.shields.io/badge/GitHub-Repository-181717?style=for-the-badge&logo=github&logoColor=white)](https://github.com/KyleMHB/less-annoying-raids)
