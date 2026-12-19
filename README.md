# SleepNotifier

See who just got into bed in Valheim. The notification appears in the same HUD feed as item pickups.

> Astrid just got into bed. Waiting to sleep (2/3).

The fraction counts players in bed out of all connected players, including you. Your own entry into bed counts toward the next notification. A moon and hourglass in the status effect row show the fraction from the last notification. The icon clears once every other player has left their bed or disconnected.

## Installation

Install BepInExPack for Valheim and add SleepNotifier to the host's game or the dedicated server. Install it on each client that should display the notifications. Players without the mod still count toward sleep.

## Build

Set `VALHEIM_DIR` to the game directory and `BEPINEX_DIR` to your BepInEx directory. Run `make` to build and install into that profile, or `make package` to run the tests and create a Thunderstore ZIP.
