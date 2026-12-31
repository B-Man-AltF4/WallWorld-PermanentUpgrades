# Permanent Upgrades — a mod for Wall World

**Get out alive and your upgrades come with you. Get destroyed and you lose them.**

Every run becomes a choice: leave now with what you have, or push on and risk it all. The mod also adds a key for every weapon, dust, ore and vacuum multipliers, and a settings menu inside the game.

For [Wall World](https://store.steampowered.com/app/2187290/Wall_World/) on Windows, and on Linux or Steam Deck through Proton. Works with or without the Deep Threat DLC. Made for game version 1.2.4.512.

**[Download the latest version](https://github.com/B-Man-AltF4/WallWorld-PermanentUpgrades/releases/latest)** · [See it in game](#see-it-in-game) · [Install on Windows](#install-on-windows) · [Install on Linux and Steam Deck](#install-on-linux-and-steam-deck) · [Settings](#settings)

## See it in game

**Leave early and keep your upgrades.** Hold <kbd>Y</kbd> for 7 seconds. The spider can't shoot or move while you hold it, so pick your moment. Let go to cancel.

![A red warning during a run: Escaping in 4.7, controls off, let go of Y to stay, upgrades kept: 14](docs/screenshots/countdown.png)

**Then it takes off,** right past the camera.

![Animation: the spider jumps off the wall, tumbles, fires its boosters and flies past the camera](docs/screenshots/escape.gif)

![The end screen: You left early, upgrades kept: 14](docs/screenshots/left-early.png)

**A key for every weapon.** The row at the bottom shows the weapons you have and their keys. The game's own keys stay as they are.

![A run with the stake thrower aimed, and a row at the bottom: Y Leave early, then 5 to 9, each next to a picture of its weapon](docs/screenshots/weapon-keys.png)

**Tips for the gadgets inside the spider.** The row of key tips now also shows how to take out a bomb, booster or generator.

![Inside the docked spider, with the tip: hold right mouse button, take bomb, booster, generator](docs/screenshots/gadget-tip.png)

**Settings inside the game,** on the title screen and in the hub.

![The Permanent Upgrades settings menu with two columns: leaving and rewards, and upgrades to carry over](docs/screenshots/mod-settings.png)

## Install on Windows

1. Download **`PermanentUpgrades-<version>-with-BepInEx.zip`** from the [latest release](https://github.com/B-Man-AltF4/WallWorld-PermanentUpgrades/releases/latest). It includes [BepInEx 5](https://github.com/BepInEx/BepInEx), the mod loader, so there is nothing else to download.
2. Open the game folder. In Steam, right-click **Wall World** → **Manage** → **Browse local files**. It is usually `C:\Program Files (x86)\Steam\steamapps\common\Wall World`.
3. Copy **everything inside the zip** into that folder, so that `winhttp.dll` and the `BepInEx` folder sit right next to `WallWorld.exe`.
4. Start the game. **Mod settings** now shows at the top right of the title screen.

![The top right of the title screen with the Mod settings button next to Quit](docs/screenshots/title-button.png)

## Install on Linux and Steam Deck

Wall World runs through Proton here, so the download is the same one.

1. Download **`PermanentUpgrades-<version>-with-BepInEx.zip`** from the [latest release](https://github.com/B-Man-AltF4/WallWorld-PermanentUpgrades/releases/latest). On Steam Deck, do this in Desktop Mode.
2. Open the game folder. In Steam, right-click **Wall World** → **Manage** → **Browse local files**. It is usually `~/.local/share/Steam/steamapps/common/Wall World`.
3. Copy **everything inside the zip** into that folder, so that `winhttp.dll` and the `BepInEx` folder sit right next to `WallWorld.exe`.
4. In Steam, right-click **Wall World** → **Properties** → **General** → **Launch Options**, and enter:

   ```
   WINEDLLOVERRIDES="winhttp=n,b" %command%
   ```

   Without this, Proton ignores the mod loader and the game starts without the mod.
5. Start the game. **Mod settings** now shows at the top right of the title screen.

### Already using BepInEx 5?

Download `PermanentUpgrades-<version>.zip` instead. It has only the mod. Copy its `BepInEx` folder into the game folder.

### Updating

Close the game and copy the new version over the old one. Your settings and kept upgrades stay.

## How it works

- Buy upgrades during a run as usual.
- Hold <kbd>Y</kbd> for 7 seconds to leave. You have to be in the spider, not out mining. Your upgrades are waiting in the next run.
- If the spider is destroyed, you lose every kept upgrade. You can soften this or turn it off in the settings.
- Finishing the game also keeps your upgrades.
- Every run starts with all the weapons you have ever found. Digging up one you already have gives you an upgrade chip instead.

## Keys

| Key | Weapon | Key | Weapon |
|---|---|---|---|
| <kbd>5</kbd> | Machine gun | <kbd>0</kbd> | Railgun |
| <kbd>6</kbd> | Shotgun | <kbd>G</kbd> | Laser machine gun |
| <kbd>7</kbd> | Stake thrower | <kbd>H</kbd> | Singularity generator |
| <kbd>8</kbd> | Bomb thrower | <kbd>V</kbd> | Locust machine gun (DLC) |
| <kbd>9</kbd> | Cluster grenade launcher | <kbd>N</kbd> | Chemical weapon (DLC) |

These keys are free in the normal game, so rockets, tesla coil, laser and devastator stay on <kbd>1</kbd> to <kbd>4</kbd>. The row shows once you own at least two weapons. If you give one of these keys to the game or to leaving early, that weapon takes another free key.

**Gadgets, with the game's normal keys:**

- **Turret, harvester, repair station:** dock at a mine (<kbd>R</kbd>), press <kbd>B</kbd>, then click one. It costs ore, and you get one per mine entrance.
- **Bomb, booster, generator:** these are boxes inside the docked spider. Leave the seat (<kbd>E</kbd>), hold the right mouse button to pull one out, and click the left one to drop it.

## Settings

Click **Mod settings** on the title screen or in the hub. It works with mouse, keyboard or controller, and changes are saved at once.

| Setting | What it does | Default |
|---|---|---|
| Leave key | The key you hold to leave. Keys the game uses are refused. | Y |
| Hold time | How long you hold it | 7 seconds |
| While holding | Whether you can move while holding | Can't move |
| Leave from | Only from the spider, or from anywhere | Spider only |
| Key hints | The hints at the bottom of the screen | On |
| Weapon keys | A key for each weapon | On |
| On defeat | Lose all kept upgrades, only this run's, or nothing | Lose all |
| Dust earned | 1x to 4x | 1x |
| Ore collected | 1x to 4x | 1x |
| Vacuum storage | 1x to 4x the ore you can carry per trip | 1x |
| Upgrades to carry over | Machine gun, exosuit, sonar, other weapons, gadgets, spider, upgrade chips, found weapons and found gadgets, each on or off | All on except spider, upgrade chips and found gadgets |

Want permanent upgrades with no risk? Set **On defeat** to **Lose nothing**.

The same settings are in `BepInEx/config/wallworld.permanentupgrades.cfg`.

## Good to know

- Tested on Linux through Proton and Wine. **Not yet tested on Windows, with a real controller, or together with other mods.** If something doesn't work, please [open an issue](https://github.com/B-Man-AltF4/WallWorld-PermanentUpgrades/issues) and attach `BepInEx/LogOutput.log`.
- The mod doesn't edit your save. Extra dust from the multiplier stays if you remove the mod, because the game saves dust itself.
- The mod's own text is English only.

## Uninstall

Delete `BepInEx/plugins/PermanentUpgrades` from the game folder. To remove the mod loader too, delete `winhttp.dll`, `doorstop_config.ini` and the whole `BepInEx` folder, and clear the launch option on Linux. The `BepInEx` folder also holds your kept upgrades and mod settings.

## Building from source

You need the game with BepInEx 5 installed, because the build uses their DLLs, which aren't included here. The scripts are for Linux and need `csc` (part of Mono) and Python 3.

```sh
./build.sh "/path/to/Wall World/BepInEx/core" "/path/to/Wall World"     # builds PermanentUpgrades.dll
./package.sh "/path/to/Wall World/BepInEx/core" "/path/to/Wall World"   # also makes the release zips in dist/
```

## Credits

The code and texts were written with Claude, an AI model by Anthropic. The mod adds no AI-made art or sound: the escape animation uses the game's own.

Permanent Upgrades is a fan-made mod. It isn't affiliated with or endorsed by Alawar, the makers of Wall World. The release includes [BepInEx](https://github.com/BepInEx/BepInEx) and its libraries, unmodified; their licenses are in [`third-party`](third-party).

## License

MIT. See [LICENSE](LICENSE).
