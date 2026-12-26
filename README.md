# Rimverse

![Rimverse](About/Preview.png)

> **Status:** Rimverse is being rebuilt from scratch for RimWorld 1.7. The code here is stage 0, a technical test build: a ready ship, star systems made from a seed, warp, slow travel through the void and a shuttle. It is not a playable release yet.

The new Rimverse turns RimWorld into a whole living universe: your own ships, star systems, galaxies, civilizations with real fleets, and a crew that can live its entire life in space.

It is built on top of [Interstellar Framework](https://steamcommunity.com/sharedfiles/filedetails/?id=3807072789), which runs the star systems and planets. Rimverse adds everything around them: the universe, the ships, the travel and the civilizations.

## Requirements

- RimWorld **1.7** with the **Odyssey** DLC
- [Harmony](https://steamcommunity.com/workshop/filedetails/?id=2009463077)
- [Interstellar Framework](https://steamcommunity.com/sharedfiles/filedetails/?id=3807072789) and the mods it requires, [Concord](https://steamcommunity.com/sharedfiles/filedetails/?id=3758333473) and [RimLogging](https://steamcommunity.com/sharedfiles/filedetails/?id=3733484696)
- [Vehicle Framework](https://steamcommunity.com/workshop/filedetails/?id=3014915404)

Royalty, Ideology, Biotech and Anomaly are optional.

## The previous version

The old Rimverse (0.0.1) is kept in the [`arquivo/rimverse-antigo`](https://github.com/AgricheX/Rim-Verse/tree/arquivo/rimverse-antigo) branch, and its last published build is still on the [releases page](https://github.com/AgricheX/Rim-Verse/releases). Saves from it will not open in the new version.

## Building

The project targets .NET 10. Put the RimWorld 1.7 assemblies in `Libs/Game` and the assemblies of Harmony, Interstellar Framework and Vehicle Framework in `Libs/Mods` (neither folder is part of the repository), then run `dotnet build -c Release` in `Source/Rimverse`.

## Author

Made by me, **Agriche**.
