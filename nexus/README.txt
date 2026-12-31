PERMANENT UPGRADES - a mod for Wall World
Version 1.11.0

Get out alive and your upgrades come with you. Get destroyed and you lose them.


WHAT IT DOES

- Upgrades you buy during a run can carry over to the next one.
- To keep them, leave the run early: hold Y for 7 seconds. The spider
  can't shoot or move while you hold the key.
  Let go to cancel. At zero it jumps off the wall and flies away,
  right past the camera.
- If the spider is destroyed, you lose every kept upgrade.
- Finishing the game also keeps your upgrades.
- Every run starts with all the weapons you have ever found.
- Weapon keys: each weapon has its own key, shown at the bottom of the
  screen.

You have to be in the spider to leave, not out mining.


KEYS

Weapons, while you sit in the spider. A row of small pictures at the bottom
of the screen shows the weapons you have and their keys, once you own at
least two:
   5 machine gun                 0 railgun
   6 shotgun                     G laser machine gun
   7 stake thrower               H singularity generator
   8 bomb thrower                V locust machine gun (Deep Threat DLC)
   9 cluster grenade launcher    N chemical weapon (Deep Threat DLC)

These keys are free in the normal game, so nothing else moves: rockets, tesla
coil, laser and devastator stay on 1 to 4, and Z, X and the Ctrl wheel work as
before. If you give one of these keys to the game or to leaving early, that
weapon takes another free key and the picture shows it.

Gadgets, all with the game's normal keys:
   Turret, harvester, repair station   dock at a mine (R), press B, then click
                                       one. It costs ore. One per mine
                                       entrance.
   Bomb, booster, generator            boxes inside the docked spider. Leave
                                       the seat (E), hold the right mouse
                                       button to pull one out, press the left
                                       one to drop it. A tip shows this.


INSTALL

1. Copy everything inside the zip into the game folder, next to
   WallWorld.exe. In Steam: right-click Wall World, Manage, Browse local files.
2. Only if you took the zip WITHOUT BepInEx: also install BepInEx 5 (the
   win_x64 build, 5.4.21 or newer 5.x) into the same folder:
   https://github.com/BepInEx/BepInEx/releases
3. Linux and Steam Deck only: right-click Wall World in Steam, Properties,
   General, Launch Options, and enter:
   WINEDLLOVERRIDES="winhttp=n,b" %command%
4. Start the game. "Mod settings" shows on the title screen.

You should end up with
   BepInEx/plugins/PermanentUpgrades/PermanentUpgrades.dll


SETTINGS

Click "Mod settings" on the title screen (next to Quit) or in the hub's left
menu. It works with mouse, arrow keys and Enter, or a controller. Changes are
saved at once.

The same settings are in BepInEx/config/wallworld.permanentupgrades.cfg:

Keep between runs (each can be turned on or off)
   MachineGun, Exosuit, Sonar, OtherWeapons, Gadgets, FoundWeapons   on
   Spider, UpgradeChips, FoundGadgets                                off

   FoundWeapons and FoundGadgets give you the item itself from the start of
   every run once you have found it, even after a defeat. FoundGadgets covers
   the sonar, replicators, drones, bombs and so on. Finding one you already
   have gives an upgrade chip. Gadgets you found before installing this
   version count once you find them again, or if you kept an upgrade for them.

OnDefeat
   LoseEverything   defeat loses all kept upgrades (default)
   LoseThisRun      defeat only loses upgrades bought in that run
   LoseNothing      upgrades are always kept, however the run ends

Currency
   DustMultiplier   1 to 4 times the dust you earn (default 1)
   OreMultiplier    1 to 4 times the ore you bring in (default 1)
   VacuumMultiplier 1 to 4 times the ore your vacuum can hold (default 1).
                    Storage unlocked in the shop is multiplied too.

Leaving early
   LeaveKey         the key (default Y, None turns leaving early off).
                    The menu refuses keys the game already uses.
   HoldSeconds      how long to hold it (default 7)
   LockMovement     no moving or dashing while holding (default on)
   MustBeInSpider   no leaving while out mining (default on)
   ShowHint         the key hints at the bottom of the screen: leaving,
                    weapons and gadgets (default on)

Controls
   WeaponKeys       a key for each weapon (default on)


UNINSTALL

Delete BepInEx/plugins/PermanentUpgrades. The mod does not edit
your save, but extra dust you earned with the multiplier stays, because the
game saves dust itself. Kept upgrades and found gadgets are
stored in BepInEx/config/PermanentUpgrades as text files, one set per
profile. After a defeat the old upgrade list is saved as a .bak file.


GOOD TO KNOW

- Made for game version 1.2.4.512, with or without the Deep Threat DLC.
- Tested on Linux through Wine/Proton. Not yet tested on Windows, with a
  real controller, or together with other mods.
- The mod's own text is English only.
