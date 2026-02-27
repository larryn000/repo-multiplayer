# MorePlayers

A R.E.P.O. mod that lets you increase (or decrease) the maximum player count beyond the default 6-player lobby cap.

This is a maintained fork based on the original [zelofi/MorePlayers](https://github.com/zelofi/MorePlayers) v1.0.1, with the following fixes applied:

- **Loading screen fix** — The July 2025 R.E.P.O. update caused an infinite loading screen when lobbies had more than 6 players. This version automatically shrinks the Photon room's `MaxPlayers` to the actual connected player count the moment the host starts the run, so loading always completes.
- **Join fix** — Steam lobby `SetJoinable` is now correctly set to `true` during pre-game so players can join normally before the run starts.

## Requirements

- [BepInEx 5.4.x](https://thunderstore.io/c/repo/p/BepInEx/BepInExPack/)

## Install

**Recommended:** Use [Thunderstore Mod Manager](https://www.overwolf.com/app/Thunderstore-Thunderstore_Mod_Manager) or [Gale](https://thunderstore.io/c/repo/p/Kesomannen/GaleModManager/).

**Manual:**
1. Install BepInEx into your R.E.P.O. game folder.
2. Drop `MorePlayers.dll` into `BepInEx/plugins/`.
3. Launch the game once to generate the config file.

## Configuration

Edit `BepInEx/config/zelofi.MorePlayers.cfg` (generated on first launch):

```ini
[General]

## The max amount of players allowed in a server
# Setting type: Int32
# Default value: 10
MaxPlayers = 10
```

Practical limits: Photon PUN 2 becomes unstable above ~20 concurrent players. Values above 20 may cause lag, desyncs, or crashes.

## Building from Source

1. Set your R.E.P.O. install path:
   ```
   dotnet build /p:REPO_PATH="C:\Program Files (x86)\Steam\steamapps\common\REPO"
   ```
   On macOS:
   ```
   dotnet build /p:REPO_PATH="/Users/<you>/Library/Application Support/Steam/steamapps/common/REPO"
   ```
2. The built `MorePlayers.dll` is automatically copied to `BepInEx/plugins/` if that folder exists.

## Changelog

### 1.0.2
- Fix: `MonitorRoom` coroutine shrinks `MaxPlayers` to actual player count when host starts run — resolves infinite loading screen with >6 players (July 2025 game update regression)
- Fix: Steam lobby now correctly kept joinable (`SetJoinable(true)`) during pre-game

### 1.0.1 (zelofi original)
- Initial release with `TryJoiningRoomPatch` and `HostLobbyPatch`

## Credits

Original mod by [zelofi](https://github.com/zelofi/MorePlayers) — released for public use and iteration.
