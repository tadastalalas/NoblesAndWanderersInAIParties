# Nobles and Wanderers in AI Parties

A mod for Mount & Blade II: Bannerlord. AI lords hire wanderers from taverns, and idle nobles ride along in their clan's parties. A hired wanderer can become a surgeon, a governor, a party leader and one day a lord.

Based on the original mod by [cezary-1](https://github.com/cezary-1/Wanderers-In-AI-Parties-And-Nobles-).

- **Download:** [Nexus Mods](https://www.nexusmods.com/mountandblade2bannerlord/mods/8600)
- **Game versions:** 1.5.7 and 1.4.8
- **Required:** [Harmony](https://www.nexusmods.com/mountandblade2bannerlord/mods/2006), [UIExtenderEx](https://www.nexusmods.com/mountandblade2bannerlord/mods/2102)
- **Optional:** [Mod Configuration Menu](https://www.nexusmods.com/mountandblade2bannerlord/mods/612), for changing the settings in game

## Features

All features, with their settings and source files, are listed in [FEATURES.md](FEATURES.md).

## Building

Create a file named `supported-game-versions.txt` one folder above this one, with one game version per line, for example `v1.5.7`. Then run:

```
dotnet build -c Release
```

This builds the mod for the version on the first line. For another version, add `-p:OverrideGameVersion=v1.4.8`.

## License

[MIT](_Module/LICENSE.txt)
