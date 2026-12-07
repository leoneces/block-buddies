# Block Buddies

A colorful falling-block puzzle game for kids, made in Unity 6 for Android 14 and newer. It has no ads, needs no internet, and is installed directly from an APK.

- Standard falling-block rules, with ghost piece, Hold and 3 Next pieces
- Big touch buttons, and layouts for landscape (tablet) and portrait (phone)
- Top 10 scores on each device, with celebrations for a new best
- Sound effects and music, each with its own on/off switch

## Build

In Unity, use **Block Buddies → Build APK**. The APK is written to `Builds/BlockBuddies.apk`, together with a `.symbols.zip` you should keep with it.

## Install

You can install the APK in either of two ways:

- **Copy the file:** put the APK on the device and open it. Allow "Install unknown apps" when asked.
- **Use adb:** run `adb install -r Builds/BlockBuddies.apk`. Unity ships `adb` in `Editor\Data\PlaybackEngines\AndroidPlayer\SDK\platform-tools\`.

## Diagnostics

In the game, open **Options** and tap the version number 5 times. This opens the log viewer.

## For developers

See [CLAUDE.md](CLAUDE.md) for the architecture, conventions and recipes.

`python Tools/dev.py compile` checks that the code compiles, and `python Tools/dev.py test` runs the rule tests. Neither needs the Unity Editor.
