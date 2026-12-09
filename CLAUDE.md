# Block Buddies — project guide

A kids' falling-block puzzle game for Android, built in Unity. Read this before changing anything.

## Purpose and product decisions (owner's choices; don't change without asking)

- The game uses **falling-block rules**, named **"Block Buddies"**. Never use the "Tetris" name, its music (Korobeiniki) or its trade dress. All art and audio are original and generated in code.
  - **Own look on purpose (trademark caution, owner's choice, Dec 2026):** 11 pieces (the 7 classic four-block pieces plus **Mini** (3 in a row), **Corner** (3-block L), **Cup** (5-block U) and **Star** (5-block plus)), an **11-wide** board, and piece colors that deliberately differ from the classic color-per-shape scheme. Don't move back toward the classic 7-piece, 10-wide, classic-colors look.
- It is for the owner's kids. Each kid has their **own Android tablet**, played mostly in landscape. It is also tested on Android phones (portrait and landscape).
- **The game must stay free forever, with no ads and no tracking**: no in-app purchases, ad SDKs, analytics, sign-ins or network features. README.md states this promise publicly; keep the two in step. The code is licensed **GPL-3.0-or-later** (`LICENSE`), with a section-7 exception for linking with the Unity engine (in README.md).
- **Android 14+** (minSdk 34). It is **sideloaded as an APK**, with **no ads, no analytics and no internet permission**.
  - **Google Play release in preparation (owner's decision, Dec 2026).** Still free, no ads, no tracking. Done: package id, AAB build, targetSdk 36, upload key signing, 32-bit ARM, internal testing release, privacy policy. Store icon, feature graphic and 4 phone screenshots done (`StoreListing/`). Not done yet: 7" and 10" tablet screenshots, closed test (12 testers × 14 days).
  - **Privacy policy:** `docs/privacy/index.html`, served by GitHub Pages from `main` `/docs` at https://leoneces.github.io/block-buddies/privacy/ (the URL given to Play). Self-contained on purpose: no external fonts, scripts or trackers. Keep it in step with README's promise and with what the app stores on the device; change the effective date when the text changes. Developer: Leone Francisco Cesca; public contact: buddies_app@proton.me.
  - **Privacy is enforced at build time** by `Assets/Editor/AndroidPrivacy.cs` (strips INTERNET/network/AD_ID permissions; sets `allowBackup=false` + data-extraction rules so no Google backup or device transfer) and `AndroidBuild.Configure` (engine diagnostics and all Unity services off, internal install only). Analytics, web-request and video modules are removed from `Packages/manifest.json`: don't add them back. Check an APK with `aapt2 dump permissions`.
  - The title screen shows the promise *"No ads, ever. This game never collects any data."* (`Menus.BuildTitle` footer, shown only on Title; the card keeps room for it through `FitInParent.ReserveBottom`). Keep it there.
- **Scores:** each device keeps its own **top 10**. A new high score is celebrated, both live during play and on Game Over.
- **Player name:** asked once at first start. It is used **only in friendly messages**, never stored with scores, and can be changed in Options.
- **Controls:** big on-screen buttons. **Orientation:** auto (landscape and portrait layouts).
- **Extras:** ghost piece, Hold, background music, celebration effects.
- **Owner's look choices:** each piece is drawn as **one buddy**: its cells melt into one joined-up candy body (`SpriteFactory.Block(type, face, join)`, join = `Board.Up/Right/Down/Left` bits) with a **single living face** on the cell nearest its middle (`Board.FaceIndex`). If a line clear splits a piece, every leftover part gets its own face (`BoardView.UpdateGroups`). Faces: `enum Face` in SpriteFactory.cs: Smile, Blink, LookLeft, LookRight, Happy. **Pieces must NEVER look sad**: no frown or sad expression may be added, and game over makes every block grin (`BoardView.SetCelebrating`). Animation: random stacked buddies blink or glance (`BoardView.UpdateFaces`), the falling piece looks the way it moves, everyone grins on line clears / new best (`GameHud.Cheer`), and Hold/Next and the title screen's two rows of whole-piece buddies (`Menus.TitleBuddy`) use `FaceAnimator` (`Joins` + `FaceTarget`). The app icon is a mint Star buddy falling into a caramel Cup buddy (`IconGenerator.Foreground`), drawn with the same join/face rules. The Next box shows **one** piece (`GameHud.NextShown`; `GameRules.NextPreviewCount` can stay 3). Best is a single small line ("BEST 12,345") under the score.
- **Exiting:** the title screen has an **Exit** button (`IMenuActions.Quit`), because some Android phones ask for a second back swipe in full-screen apps ("swipe again to go back") and apps can't turn that off. Back on Title also quits. **Sound effects and music have separate on/off toggles.**
- **Not implemented on purpose (possible future asks):** T-spin bonuses, back-to-back bonuses, combos, choosing a start level, a custom splash screen, haptics.

## Tech stack and hard constraints

- **Unity 6000.6.12f1**, created from the 2D URP template. The active build target is Android.
- **Input System only** (`activeInputHandler: 1`). The legacy `UnityEngine.Input` class **throws at runtime**, so use `UnityEngine.InputSystem` (`Keyboard.current`, etc.).
- **UI is uGUI with legacy `Text`** using the built-in `LegacyRuntime.ttf` font (`UiFactory.Font`). Don't use TextMeshPro: its font assets were never imported.
- **Code-first: there are no prefabs, no hand-made scenes and no image or audio assets.**
  - Everything is created at runtime by `GameBootstrap` through `[RuntimeInitializeOnLoadMethod(AfterSceneLoad)]`.
  - `Assets/Scenes/SampleScene.unity` (camera plus a 2D light) is the only scene in the build. Its contents don't matter.
  - **Keep it this way.** A new visual or sound means code in `SpriteFactory` or `SoundBank`, not an asset file.
- **Assemblies:**
  - `Assets/Scripts/BlockBuddies.asmdef` (runtime) references `Unity.InputSystem` and `UnityEngine.UI`.
  - `Assets/Tests/EditMode/BlockBuddies.Tests.asmdef` (EditMode tests).
  - `Assets/Editor/AndroidBuild.cs` compiles into the default `Assembly-CSharp-Editor`.
- **Unity 6.6 name clash:** `UnityEngine.UI.SafeArea` exists, so our component is called `SafeAreaFitter`. Watch for clashes when naming new UI classes.

## Folder map

```
Assets/Scripts/
  Core/      Pure C# game rules. No UnityEngine use, so it is unit-testable outside Unity.
    Tetromino.cs      11 shapes (3–5 blocks), rotation (pure box rotation), wall kicks (SRS for the classic 7, SimpleKicks for the extras)
    Board.cs          11 x 24 grid (20 visible + 4 hidden rows), Fits/Place/FindFullRows/RemoveRows
    BagRandomizer.cs  bag randomizer (each of the 11 pieces once per bag), seedable, Peek(i) for the Next queue
    Scoring.cs        line points x level, drop points, level every 10 lines, gravity curve
    GameRules.cs      one game: spawn, gravity, lock delay, hold, line-clear delay, events
  Data/
    Settings.cs       PlayerPrefs: bb.sfx, bb.music, bb.name; Settings.Changed event
    HighScoreStore.cs top 10, JSON at persistentDataPath/scores.json (atomic tmp+move write)
    CrashLog.cs       on-device diagnostic log (see Diagnostics)
  Audio/
    Synth.cs          oscillators + envelopes → float[] → AudioClip (22050 Hz mono)
    SoundBank.cs      enum Sfx + every sound effect, built once at startup
    MusicComposer.cs  original 16-bar loop in text notation (melody, bass roots, drums)
    AudioManager.cs   singleton; Play(Sfx), music on/off from Settings, tempo per level, ducking
  Game/
    GameBootstrap.cs  builds camera, EventSystem, Canvas, background, HUD, effects, menus, audio
    GameController.cs app state machine, input (DAS/ARR), rule events → sound/FX, high-score flow
    BoardView.cs      200 UI Images = playfield; diff-cached rendering; clear anim; shake
    PiecePreview.cs   one piece centered in a rect (Hold / Next)
    ControlButton.cs  round touch button: ConsumePress() + IsHeld, multi-touch safe
    SpriteFactory.cs  ALL sprites generated: candy blocks with faces, ghost, panels, icons, gradient
    Effects.cs        Effects (confetti, pop-up words, flash) + Background (gradient, floaters)
  UI/
    UiFactory.cs      Palette, uGUI builders (Rect/Image/Panel/Text/MenuButton), PressBounce,
                      SafeAreaFitter, FitInParent
    GameHud.cs        in-game layout (landscape/portrait), stats, Hold/Next panels, TapTarget
    Menus.cs          all menu cards: Name, Title, Pause, Options, GameOver, HighScores, Diagnostics
Assets/Editor/AndroidBuild.cs   menu "Block Buddies/…": configure settings, build APK / App Bundle
Assets/Editor/UploadKey.cs      Play upload key: keystore path, password prompt + keytool check (never stored)
Assets/Editor/IconGenerator.cs  draws + installs the Android adaptive icon (menu: Generate / Preview App Icon)
Assets/Editor/StoreGraphics.cs  draws the Play Store icon + feature graphic into StoreListing/ (menu: Generate Store Graphics)
Assets/Editor/StoreScreenshots.cs  CLI helper for store screenshots: Game view size, scripted real moves, timed capture
StoreListing/                   generated Play Store graphics (outside Assets/, never in the game); don't hand-edit
Assets/Art/                     generated icon PNGs (IconBackground, IconForeground, AppIcon); don't hand-edit
Assets/Tests/EditMode/CoreTests.cs  NUnit tests (rules + high-score store)
Tools/dev.py                    compile check + core tests without the Unity Editor
```

## Runtime object tree (built by GameBootstrap)

```
Block Buddies (DontDestroyOnLoad)  GameBootstrap, AudioManager, GameController
└─ Canvas  (Screen Space Overlay, CanvasScaler 1080x1080 ref)
   ├─ Background          gradient + floating bubbles/blocks (full screen, behind safe area)
   └─ SafeArea            SafeAreaFitter keeps it inside Screen.safeArea
      ├─ GameHud          hidden on Title/Name; board, panels, ControlButtons
      ├─ Menus            dimmer + one card per MenuId (only the current one active)
      └─ Effects          last sibling → confetti/popups/flash above everything
EventSystem               InputSystemUIInputModule.AssignDefaultActions()
```

## Key conventions and tricks

### Coordinates (the easiest thing to get wrong)
- **Shape cells** (`Tetromino.GetCells`) sit inside an NxN box with **y pointing DOWN** (row 0 is the top), the way shapes are usually drawn. A clockwise rotation is `(x, y) → (N-1-y, x)`.
- **The board has y pointing UP**: y = 0 is the bottom row, and rows 20–23 are hidden.
- **Piece position** `(X, Y)` is the box's **top-left corner** in board coordinates, so a cell's board position is `(X + cx, Y - cy)`.
- **Kick offsets** use y UP and are added directly: `X + k.X, Y + k.Y`.
- **Spawn:** the piece's highest cell lands on row 19 (`GameRules.SpawnTopRow`), centered: `X = (Board.Width - BoxSize) / 2` (x = 4 for 3- and 2-wide boxes, 3 for I). If it doesn't fit there, the game tries one row higher, then declares game over.
- **Game over also happens** when a piece locks entirely inside the hidden rows ("lock out").

### Game rules timing (`GameRules`)
- Lock delay is 0.5 s, with up to 15 resets from moves or rotations. Reaching a new lowest row resets the counter.
- **Soft drop is deliberately much slower than the standard 20×.** The owner asked twice for it to be slower: now `SoftDropSpeed = 7` with at least 0.07 s per row (about 7 rows/s at level 1). It scores 1 point per row. Hard drop scores 2 points per row.
- **Line clear:**
  1. Full rows are scored immediately: the `LinesCleared` event fires and `ClearingRows` is filled.
  2. Rows stay on the board for `LineClearDelay` (0.65 s, lengthened at the owner's request so the animation is enjoyable) so `BoardView` can animate them.
  3. The rows are removed and the next piece spawns.
- Tests set `LineClearDelay = 0`.
- **Events:** `LinesCleared(n, points)`, `LevelChanged`, `HardDropped(rows)`, `Locked`, `Held`, `Spawned`, `GameOver`. The `GameController` reacts to these with sound and effects. **Keep `Core` free of Unity.**

### Rendering
- **Everything is UI `Image`s**, including the board. There are no SpriteRenderers or particle systems: confetti is pooled Images moved in `Effects.Update`.
- **BoardView:**
  - It has its own nested `Canvas`, so per-frame cell changes don't rebuild the whole UI.
  - **Board cells** (Core) store `Board.Encode(type, pieceId)`: low 4 bits = type + 1, the rest = the locked piece's number (`GameRules` counts them), so the view knows which cells form one buddy. Use `Board.TypeOf` / `PieceIdOf`, never `value - 1`.
  - It encodes each displayed cell as an int (0 = empty, 100+t = ghost, `BlockCode` = 1000 + type + join*16 + face*256 (+ active flag)) and only touches Images whose value changed.
  - Rows that are clearing are animated directly; afterwards their cache is reset to -1 so they get redrawn.
- **SpriteFactory:**
  - Sprites are made from `Texture2D`s through SDF and shape functions with 4×4 supersampling, and cached by key.
  - Textures are made non-readable after `Apply` (to save memory) unless `readable: true`. `AndroidBuild` relies on that flag when it draws the app icon.
  - Piece colors live in `SpriteFactory.PieceColors`; UI colors live in `Palette` (UiFactory.cs).
  - Icons are white and tinted with `Image.color`.
- **Rounded panels** are 9-sliced (`SpriteFactory.RoundedRect`). Change the corner size with `UiFactory.Panel(..., cornerScale)`, which sets `pixelsPerUnitMultiplier`.

### Layout
- **The short side of the screen is always 1080 UI units.** `GameBootstrap.UpdateScalerMatch` switches `matchWidthOrHeight` between 1 (landscape) and 0 (portrait) every frame. Design sizes with this in mind.
- **GameHud** uses **absolute layout**: children are anchored at the bottom-left with a centered pivot and placed with `UiFactory.Place(rt, cx, cy, w, h)`.
  - `LateUpdate` re-lays-out when the safe-area size changes.
  - **Landscape:** the board is centered, with Hold and stats on the left, Pause and Next on the right, and button clusters in the bottom corners.
  - **Portrait:** a top strip holds [Pause][Hold][Stats][Next], the board is in the middle, and the clusters are at the bottom.
  - The cell size is derived from the available space.
- **"NEW BEST!" badge:** in landscape it sits on the stats panel's top edge (`LayoutStatsTall`); in portrait it covers the "SCORE" label inside the panel (`LayoutStatsCompact`), because that panel touches the top of the screen and an edge badge was cut off (found while taking store screenshots, Dec 2026).
- **Button clusters** (`PlaceCluster`) are triangles: left ←, middle ↓ (lower), right →. The right cluster is ↺ / hard drop / ↻, with ↻ slightly bigger.
- **Soft drop vs hard drop:** in the owner's first device test, these two looked like duplicates, so they were made clearly different.
  - Soft drop is a round green button with a **"FAST"** caption.
  - Hard drop is a **rounded-square** purple button with a **"DROP"** caption.
  - Captions come from `ControlButton.Create(..., caption, square)`, sit under the button and use a best-fit font size. `CaptionSpace(btn)` lifts the clusters so the captions stay on screen.
- **Safe area vs full screen:** everything gameplay-related lives under `SafeArea`, so it stays clear of camera holes. Anything that should cover the *whole* screen while living under it gets the `FillScreen` component (UiFactory.cs), like the menu dimmer. The owner noticed the pause dimmer stopping at the camera hole. The Effects layer stays in the safe area so pop-up words line up with the board. Its flash image has `FillScreen`, and full-screen confetti showers use the `ScreenRect` of a hidden `FillScreen` child, so they span the real screen edges.
- **Menus** are cards with `VerticalLayoutGroup` + `ContentSizeFitter`, and children sized by `LayoutElement` heights. `FitInParent` shrinks a card that is too tall (landscape phones).

### App flow (`GameController`)
- **States:** `Menu → Playing ⇄ Paused → Ending (1.3 s board shake) → GameOver`.
- **MenuIds:** Name, Title, Pause, Options, GameOver, HighScores, Diagnostics.
- **Menus call back** through the `IMenuActions` interface, which `GameController` implements.
- **Options and High Scores** remember where they were opened from (`backTarget`) and dim the game when it is behind them (`SetDimBehind`).
- **Android Back** arrives as `Keyboard.escapeKey`:
  - `Menus.HandleBack()` gets it first (Diagnostics → Options).
  - Otherwise: Playing → Pause, Pause → resume, sub-menu → back, GameOver → Title. Title quits the app right away (`Application.Quit`; owner's choice).
- **Auto-pause** happens on `OnApplicationPause(true)` or a focus loss. The screen is kept awake only while Playing.
- **Input:**
  - Each `ControlButton` counts presses (`ConsumePress()`) and tracks `IsHeld`.
  - Left/right repeat after 0.17 s (DAS), then every 0.05 s (ARR); the last direction pressed wins.
  - Soft drop is active while ↓ is held. The Hold box is tappable (`TapTarget`).
  - **Keyboard in the Editor:** arrows/WASD move, Up/X/W rotate clockwise, Z/Q rotate counter-clockwise, Space hard drops, C/Shift holds, P/Esc pauses.
- **High scores:**
  - `bestAtStart` is taken when a game starts.
  - The in-game "NEW BEST!" (gold pulsing score, badge, jingle) appears only if `bestAtStart > 0`, so the very first game doesn't trigger it.
  - On Game Over, `store.Submit` returns a 0-based rank. A tie is placed *below* the existing equal score.
  - Rank 0 with a score above `bestAtStart` → "NEW HIGH SCORE" with fanfare and confetti. Ranks 1–9 → "You're #N". Otherwise → an encouraging message.
  - The new row is highlighted in High Scores through `menus.SetHighlightRank`.

### Audio
- **Everything is synthesized at startup** (`SoundBank.Build`, `MusicComposer.Build`). The music loop is about 30 s long and takes a moment to render.
- **Music notation** is `"Note:eighths"`, e.g. `"C6:2"`, or `"R:1"` for a rest. **Each bar must add up to 8 eighths.** Bass roots are listed one per bar.
- `AudioManager.Play` checks `Settings.SoundEffects` on every call. Music starts and stops on `Settings.Changed`. Tempo rises 2% per level (capped at +20%). The music is ducked while paused or on Game Over.

## Diagnostics (on-device logging)
- **`CrashLog`** starts at `BeforeSceneLoad`, hooks `Application.logMessageReceivedThreaded` and writes `persistentDataPath/logs/session-*.txt`.
  - On device that is `/storage/emulated/0/Android/data/io.github.leoneces.blockbuddies/files/logs/`.
  - Each file starts with a device-info header. Every error or exception is written with its stack trace and the last 200 log lines.
  - Repeated errors are counted rather than rewritten. At most 50 detailed errors are written per session. The last 5 sessions are kept.
- **Breadcrumbs:** `Debug.Log("[BB] …")` lines (game started, paused, level) and `CrashLog.Note(...)` (game-over summary). Add one at any new important moment.
- **Hidden Diagnostics screen:** tap "Version x.y.z" at the bottom of Options 5 times. It browses sessions, has a "Test error" button and a "Clear old logs" button.
- **Native crashes** can't be caught by scripts. Read them with `adb logcat -b crash` and decode them with the build's `.symbols.zip`.

## Build, install, test

- **Unity menu:**
  - **Block Buddies → Configure Android Settings**: sets name, package id `io.github.leoneces.blockbuddies` (owner's choice for the Play Store, Dec 2026; **never change it once published**, a new id is a different app; it was `com.home.blockbuddies` before), version, minSdk 34, **targetSdk 36** (pinned, not Auto: `TargetSdk`; Play's minimum since Aug 2026, raise it when Play does), IL2CPP, **ARMv7 + ARM64** (32-bit added at the owner's request, Dec 2026, because some family tablets aren't ARM64; Play sends each device only its own libraries, the sideload APK carries both), auto-rotation, no internet permission, crash-report API off, stack traces with file and line numbers, symbols zip, and the generated app icon (it calls `IconGenerator.GenerateAndApply`).
  - **Build APK** → `Builds/BlockBuddies.apk`.
  - **Build APK (Development)** → `Builds/BlockBuddies-dev.apk`.
  - **Build App Bundle (Google Play)** → `Builds/BlockBuddies.aab`, for uploading to Play only (can't be sideloaded). It switches `buildAppBundle` on and puts the debug symbols inside the bundle (for Play Console crash reports) just for that build, then restores the APK settings. It is signed with the **Play upload key** (`UploadKey.cs`):
    - The keystore is **outside the project**: `%USERPROFILE%\keys\blockbuddies-upload.jks` (alias `upload`), or the path in `BB_KEYSTORE`. `.gitignore` blocks `*.jks` / `*.keystore`. The owner keeps the file and password backed up in their password manager. **Never ask for or handle the password**; the owner types it.
    - The password comes from a masked prompt in the Editor (kept in memory until the next script reload) or `BB_KEYSTORE_PASS` for command-line builds. It is never written to disk. A keytool check rejects a wrong password before the build starts.
    - Signing is switched on only for this build and reset afterwards (`useCustomKeystore`, path and alias cleared, then saved), so ProjectSettings never keeps the keystore path.
    - With Play App Signing, Google re-signs the app with its own key. A lost upload key can be reset through Play Console support.
- **Command line** (Unity must be **closed**):
  `"C:\Program Files\Unity\Hub\Editor\6000.6.12f1\Editor\Unity.exe" -batchmode -quit -projectPath . -buildTarget Android -executeMethod AndroidBuild.BuildApk -logFile -` (or `AndroidBuild.BuildAppBundle`)
- **To release a new version,** bump `Version` and **`VersionCode`** in `AndroidBuild.cs` (Play refuses an upload whose VersionCode was already used). Installing over an existing copy also needs the same signing key: APKs use the Unity debug keystore of the building PC, while Play installs carry Google's app signing key, so neither can update the other.
- **Build outputs:**
  - `Builds/` is git-ignored. Keep each APK/AAB together with its symbols zip. `AndroidBuild.RenameSymbols` renames Unity's zip to `<output>-<Version>-v<VersionCode>-apk|aab.symbols.zip`, because the APK and AAB of one version would otherwise overwrite each other's.
  - `BlockBuddies_BackUpThisFolder_ButDontShipItWithYourGame/` holds IL2CPP's generated C++ and symbols. It is fine to ignore or delete.
- **adb** isn't on PATH. It ships with Unity at `C:\Program Files\Unity\Hub\Editor\6000.6.12f1\Editor\Data\PlaybackEngines\AndroidPlayer\SDK\platform-tools\adb.exe`. Example: `adb install -r Builds/BlockBuddies.apk` and `adb logcat -s Unity`.
- **Tests:**
  - In Unity: Window → General → Test Runner → EditMode.
  - Without Unity: `python Tools/dev.py test`. This runs the Core tests. The HighScoreStore tests need Unity's `JsonUtility`, so they only run in Unity.

## Working on this project with Claude (workflow notes)

- **The best way to work with the open Editor is the Unity CLI** (`unity`, on PATH) plus the `com.unity.pipeline` package, which is installed. Always pass `--project-path` with this project's folder (or run `unity` from inside it).
  - Recompile: `unity command script recompile`, then poll `script recompile_status` until it's `completed`.
  - Run all Unity tests (25, including HighScoreStore): `unity command test run --mode editor --filter-type assembly --filter BlockBuddies.Tests`.
  - Check for errors: `unity command console status` (`consoleErrors` must be 0).
  - See the game:
    1. `unity command editor.playmode start`
    2. Start a game without touching the name or PlayerPrefs: `unity command script eval "UnityEngine.Object.FindAnyObjectByType<BlockBuddies.Game.GameController>().Play(); return 1;"`
    3. `unity command capture game_view --output-path <png>` (includes the overlay UI)
    4. `editor.playmode stop`
  - The Game view is 1280×720 landscape. `StoreScreenshots.SetResolution(w, h)` (through `PlayModeWindow.SetCustomRenderingResolution`) switches it, e.g. to 1080×1920 portrait; set it back to 1280×720 afterwards. Still ask the owner to check real devices.
  - `capture game_view` scales the image to the window size (a portrait frame comes out squashed into 1280×720). For full-resolution images use `UnityEngine.ScreenCapture.CaptureScreenshot(path)` in an eval (written at the end of the frame), or `StoreScreenshots.CaptureAfter(seconds, path)`.
- **Without the CLI:** while the Editor is open, batchmode builds and tests fail ("project already open"). Ask the owner to close Unity, or have them use the Unity menu.
- **Checking that code compiles without the Editor:** run `python Tools/dev.py compile`.
  - It builds a copy of Unity's generated `BlockBuddies.csproj` (git-ignored, so it must exist) with all of `Assets/Scripts`, `Assets/Editor` and `Assets/Tests`, using `dotnet`.
  - Run it after every change. It catches API mistakes, which are common: enum names change between Unity versions. For example, it's `Il2CppStacktraceInformation.MethodFileLineNumber`, and `PlayerSettings.useAnimatedAutorotation` / `Android.startInFullscreen` are obsolete.
- **Unity's console output** is in `Logs/Editor.log` in the project. Unity only recompiles when its window has focus.
- **The visuals can't be seen from the CLI.** After UI or layout changes, ask the owner to press Play and check the Game view at a landscape size (e.g. 1920×1200) and a portrait size (e.g. 1080×2400).
- **Debug.Log** in new code: use the `[BB]` prefix so the lines are easy to find in logcat and in the CrashLog breadcrumbs.

## Recipes

- **New sound effect:** add a value to `enum Sfx`, synthesize it in `SoundBank.Build` with `Tone`/`Note`, and call `AudioManager.Instance?.Play(Sfx.X)`.
- **New setting:** add a property in `Settings` (raising `Changed`), add a button in `Menus.BuildOptions`, and update its label and color in `RefreshOptions`.
- **New menu screen:**
  1. Add a `MenuId` value.
  2. Write `BuildX()` with `Card(...)` and call it from `Build()`.
  3. Refresh it in the `Show()` switch.
  4. Wire navigation through `IMenuActions` / `GameController`.
  5. Handle Back in `GameController.HandleBack`.
- **Change colors or style:** piece colors are in `SpriteFactory.PieceColors`, UI colors in `Palette`, block look in `SpriteFactory.MakeBlockTexture`, and the background gradient in `Background.Create` (the same color is in the camera and splash settings).
- **Change difficulty:** `Scoring.SecondsPerRow` (gravity), `GameRules.LockDelay` / `LineClearDelay`, and `GameController.Das` / `Arr`.
- **Button sizes:** `btn` in `GameHud.LayoutLandscape` / `LayoutPortrait`. The clamps are in UI units, where the short screen side is 1080.
- **App icon:** edit `IconGenerator.Foreground` / `Background`.
  - It's an **adaptive icon**: two 432 px layers. Launchers show only the middle 288 px and may cut it to a circle, so keep the content within about 144 px of the center.
  - Unity 6.6 only supports `AndroidPlatformIconKind.Adaptive`; Round and Legacy are obsolete and are compile errors.
  - **Preview before applying:** `unity command script eval "IconGenerator.RenderPreview(@\"<png>\"); return 1;"` draws a sheet with circle, squircle and rounded-square shapes, plus a phone-size copy, on dark and light backgrounds.
  - **Apply** with `IconGenerator.GenerateAndApply()` or the menu.
  - Launchers cache icons. If a phone still shows the old one after an update, uninstall and reinstall the app (this erases scores) or restart the launcher.
- **Store graphics:** `StoreGraphics.Generate()` (menu **Block Buddies → Generate Store Graphics**, or `unity command script eval "StoreGraphics.Generate(); return 1;"` with the Editor open; it needs the GPU to read the font atlas). It writes `StoreListing/icon-512.png` (512×512 RGBA, full-bleed square: Play adds the rounded mask, drawn by `IconGenerator.PlayStoreIcon` at 2× scale so it's sharp) and `StoreListing/feature-graphic.png` (1024×500, 24-bit RGB with **no alpha**, which Play requires). The feature graphic matches the title screen: rainbow `UiFactory.Rainbow`-order letters in the bold built-in font with the dark purple outline, the tagline, and a stack of happy buddies. `IconGenerator` draws through `P()` (its `scale`), so a change to the icon updates both; at scale 1 the launcher icon stays byte-identical.
- **Store screenshots** (phone ones in `StoreListing/phone-*.png`, 1080×1920): enter Play Mode at the target size, start a game with `GameController.Play()`, and play real moves with `StoreScreenshots.Autoplay` / `ClearLines` / `Hold`. Lessons:
  - **Never show a player name:** the title greeting ("Hi, <name>!") and the start popup ("Go, <name>!") use it. Set the title's `titleGreeting` text to "Hi there!" on screen only (don't touch PlayerPrefs), and wait ~1.5 s after starting a game. Game Over messages always contain the name: don't use that screen.
  - **Gravity keeps running between CLI commands** and drops pieces into towers. Keep `EditorApplication.isPaused = true` while placing pieces.
  - **Unpause a moment before the move you want to capture:** the first frame after a pause gets the whole paused time as `unscaledDeltaTime`, so animations jump ahead. Capture a line clear ~0.25–0.3 s after the drop.
  - **Don't let a scripted game reach Game Over:** it submits a score to the Editor's own high score list. Stop Play Mode instead (that submits nothing).
- **Rename the app or change the package id:** the constants at the top of `AndroidBuild.cs`. A new package id installs as a separate app, so the old scores won't carry over.
