# Nobles and Wanderers in AI Parties

A mod for Mount & Blade II: Bannerlord. AI lords hire wanderers from taverns, and idle nobles ride along in their clan's parties. A hired wanderer can become a surgeon, a governor, a party leader and one day a lord.

Based on the original mod by [cezary-1](https://github.com/cezary-1/Wanderers-In-AI-Parties-And-Nobles-).

- **Download:** [Nexus Mods](https://www.nexusmods.com/mountandblade2bannerlord/mods/8600)
- **Game version:** 1.5.8
- **Required:** [Harmony](https://www.nexusmods.com/mountandblade2bannerlord/mods/2006), [UIExtenderEx](https://www.nexusmods.com/mountandblade2bannerlord/mods/2102)
- **Optional:** [Mod Configuration Menu](https://www.nexusmods.com/mountandblade2bannerlord/mods/612), for changing the settings in game

## Features

All features are described on the [Nexus page](https://www.nexusmods.com/mountandblade2bannerlord/mods/8600).

Other mods can talk to this one: see [Docs/Api.md](Docs/Api.md).

## Building

Create a file `supported-game-versions.txt` one folder above this one, with the single line `v1.5.8`. Then:

```
dotnet build NoblesAndWanderersInAIParties.csproj -c Release
```

## License

[MIT](_Module/LICENSE.txt)
