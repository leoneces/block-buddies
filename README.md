# Block Buddies

**A cheerful falling-block puzzle game for kids. Free forever, with no ads and no tracking.**

Block Buddies is a colorful take on the classic falling-block puzzle, made in Unity 6 for Android 14 and newer. It was built for a family's own kids, to give them a game that respects them: just playing, with no ads, no purchases and nobody watching.

The blocks are little buddies with faces. They blink, glance around and grin when you clear a line. They're never sad: even when the game ends, they cheer.

## Our promise

This game is, and must always stay:

- **Free.** No price, no in-app purchases, no premium version, no "coins".
- **Ad-free.** No ads of any kind: no banners, no videos, no "watch an ad to continue".
- **Tracking-free.** No analytics, no advertising IDs and no data collection. The app doesn't even ask for internet access, so it can't send anything anywhere.
- **Private.** Scores and the player's name stay on the device. They are left out of cloud backups and device-to-device transfers.

The game shows this promise on its title screen: *"No ads, ever. This game never collects any data."*

The full [privacy policy](https://leoneces.github.io/block-buddies/privacy/) says the same in detail (source: [`docs/privacy/index.html`](docs/privacy/index.html)).

These promises are enforced by the build itself, not only by good intentions:

- `Assets/Editor/AndroidPrivacy.cs` removes the internet, network and advertising-ID permissions from every APK. It also turns off backups and forces the app onto internal storage only.
- `Assets/Editor/AndroidBuild.cs` turns off Unity's engine diagnostics and every Unity cloud service: analytics, ads, purchasing, crash reporting and performance reporting.
- Unity's analytics, web-request and video modules are removed from the project.

You can check any APK yourself with `aapt2 dump permissions BlockBuddies.apk`: it lists no internet permission.

**Contributions must keep these promises.** Please don't add ad SDKs, analytics, tracking, in-app purchases, account sign-ins or network features.

## Features

- Falling-block rules with its own twist: 11 pieces from 3 to 5 blocks (including the Mini, Corner, Cup and Star buddies) on an 11-wide board, rotation with wall kicks, a fair bag randomizer, ghost piece, Hold and a Next preview.
- Big touch buttons made for small hands, with layouts for landscape (tablet) and portrait (phone).
- Animated block faces that are always happy.
- Celebrations: confetti, pop-up words and cheering blocks for line clears and new best scores.
- Top 10 scores on each device.
- Original music and sound effects, all generated in code, each with its own on/off switch.
- Battery-friendly: 30 fps in menus, 60 fps only while playing.
- Everything (art, sound and music) is created in code: there are no image or audio files to license.

## Build

In Unity 6, use **Block Buddies → Build APK**. The APK is written to `Builds/BlockBuddies.apk`, together with a `.symbols.zip` you should keep with it for reading crash reports.

## Install

The game isn't on any app store. You can install the APK in either of two ways:

- **Copy the file:** put the APK on the device and open it. Allow "Install unknown apps" when asked.
- **Use adb:** run `adb install -r Builds/BlockBuddies.apk`. Unity ships `adb` in `Editor\Data\PlaybackEngines\AndroidPlayer\SDK\platform-tools\`.

## Diagnostics

Crash information is written to a log **on the device only**; it is never uploaded. In the game, open **Options** and tap the version number 5 times to open the log viewer.

## Built with AI

This project was made with heavy use of AI. Almost all of the code, art, music, sound and
documentation was written by **Claude** (Anthropic's AI model) working in **Claude Code**. The
author directed the work: choosing the features and look, testing every build on real devices and
deciding what to change. Commits written with Claude carry a `Co-Authored-By: Claude` line.

[CLAUDE.md](CLAUDE.md) is the project's knowledge base for the AI: the product decisions,
architecture, conventions and workflow it follows. It's also the best guide for people.

## For developers

See [CLAUDE.md](CLAUDE.md) for the architecture, conventions and recipes.

`python Tools/dev.py compile` checks that the code compiles, and `python Tools/dev.py test` runs the rule tests. Neither needs the Unity Editor.

## License

Copyright (C) 2026 Leone Cesca

Block Buddies is free software: you can redistribute it and/or modify it under the terms of the
**GNU General Public License, version 3** (or, at your option, any later version), as published by
the Free Software Foundation. See [LICENSE](LICENSE) for the full text.

In short: anyone may use, study, share and change this game. But if you share a modified version,
you must share its complete source code under the same license, so any ads or tracking added to a
copy would be in plain sight. The license doesn't forbid ads or tracking; the promise above is the
author's commitment for this project, and contributions must keep it.

**Additional permission (GPL-3.0 section 7):** this game is built with the Unity engine, which is
not free software. As a special exception, the copyright holder gives you permission to combine
Block Buddies with the Unity engine and runtime libraries, and to distribute the resulting builds,
without the Unity components being covered by the GPL. All other parts must still follow the GPL.

