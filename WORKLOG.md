# Food Delivery Simulator — Work Log

This file is the running record of our work.
It has three parts in every entry: **what you asked for**, **what was done**, and **what we are trying to do next**.
Every new change you request gets a new dated entry at the top.

Project folder: `C:\Users\Rock_Star\Desktop\ckp\Shuu Delivery App`
Built game file: `Builds\FoodDeliverySimulator.apk`

---

## How to read this file

- Newest entry is at the top.
- Each entry has the date, your request in plain words, and the result.
- "Pending" means you asked for it and it is not done yet.
- "Done" means the code is changed and, where noted, a new APK was built.

---

## 2026-12-29 — Merge half-done V3 from Downloads and build V3 APK

**What you asked for:**
Check the half-done changes in `C:\Users\Rock_Star\Downloads\Shuu-Delivery-App` and apply all of them to the current project.

**What was done:**
- Reviewed the Downloads repo (two commits past `ef1e93a`: gameplay/graphics improvements `3b20f5e` and V3 `0b429a4`). Code was written in a sandbox without Unity — never compiled or built.
- Copied all 21 changed/new source files plus `V3/README.md` into the current project:
  - Gameplay: faster walk (3.6 m/s) and auto-run (5.2 m/s), jump (`Space` / JUMP button / gamepad south), coyote time, jump animation pose, left/right driving arrow buttons (126x126) with left-side up/down, tuned steering (`maxYawTorque` 540, `steerSpeed` 16, grip 12).
  - Graphics/world: procedural normal maps (`_BumpMap`) for textured surfaces, real-time city reflection probe, Vignette post-effect, electric utility poles, upgraded wheels.
  - Weather & day/night: new `WeatherManager` (Morning/Afternoon/Evening/Night, Sunny/Cloudy/Rain, wet roads, scooter headlight, rain particles, city/rain ambience).
  - Audio: footsteps, jump whoosh, brake screech, rain loop, city ambience.
  - Settings: 4 graphics tiers (Low/Medium/High/Ultra) plus live Weather and Time buttons in Pause → Settings.
- Fixed gaps/bugs found during review:
  - Gave the runtime rain `ParticleSystem` a URP transparent material (`WeatherManager.cs`) — without it rain renders pink or invisible in URP.
  - Fixed a pre-existing EditMode test setup mistake (`Json_Save_RoundTrips_Everything` only unlocked district 1 and expected 2).
- Bumped app version to `3.0.0` (`versionCode` 5) in `ProjectSetup.cs`. Added `BuildScript.RebuildAllAndBuildV3APK`.
- Verified in Unity `6000.0.32f1`: clean compile, full asset/prefab/scene regeneration, APK build succeeded, APK signature block verified, **34/34 EditMode tests pass**.

**Result:**
- `V3/build/Shuu-Delivery-App-V3.apk`, `Builds\FoodDeliverySimulator_v3.apk`, and `Builds\FoodDeliverySimulator.apk` — all identical, signed, ~31.9 MB, version `3.0.0` (installs over V2).

**What we are trying to do next:**
Install V3 on your phone and try jumping, the new driving arrow layout, and Pause → Settings → Weather / Time toggles.

---

## 2026-12-29 — Android V2 build (graphics upgrade merged)

**What you asked for:**
Build the Android application V2 in the build folder from the code you wrote.

**What was done:**
- Regenerated all graphics assets, palettes, meshes, vehicle prefabs, and `Assets/Scenes/Game.unity` from the merged graphics-upgrade code (they were still cached from before the merge).
- Bumped version to `2.0.0` (`versionCode` 4, package `com.shuugames.fooddeliverysim`, ARM64, IL2CPP) in `Assets/Editor/ProjectSetup.cs` so it installs cleanly over older versions.
- Built and signed the APK with Unity `6000.0.32f1` in batch mode. Added `BuildScript.RebuildAllAndBuildV2APK` for future full rebuilds.
- Worked around three batch-shell environment issues: missing `PROGRAMDATA` (package manager crash), missing `PROCESSOR_ARCHITECTURE` (wrong NDK clang host folder `prebuilt/windows`), and an over-long Gradle cache path from another tool (260-char Windows limit).

**Result:**
- `Builds\FoodDeliverySimulator_v2.apk` (also copied over `Builds\FoodDeliverySimulator.apk`), about 30.3 MB, versionName `2.0.0`, versionCode `4`. Signature block verified.

**What we are trying to do next:**
Install `FoodDeliverySimulator_v2.apk` over the old app on your phone and check the upgraded graphics, animations, and UI.

---

## 2026-12-29 — Joystick, camera drag, tighter turns

**What you asked for:**
A joystick while driving, with up, down, left and right arrows. Remove the gas and brake buttons on the right. Use the right side of the screen to rotate the camera. Make the bike turn faster (tighter corner). Then build the latest app so you can test it.

**What was done:**
- Left side is now a joystick. Up accelerates, down brakes, left and right steer. Arrow marks sit around the stick. Horn and Get Off moved to the left so they do not cover the look area.
- Gas and brake buttons are gone.
- Dragging the right side of the screen orbits the camera.
- The scooter steers in sooner and yaws harder, so corners are tighter.
- Version is 0.2.1. New APK: `Builds\FoodDeliverySimulator.apk` (built after this entry).

**What we are trying to do next:**
You install 0.2.1 over the old app and try the stick, the camera drag, and a tight turn.

---

## 2026-12-29 — Faster testing: play in Unity, APK only for the phone

**What you asked for:**
A faster way to test after changes, because building a new APK takes too long.

**What was done:**
The default test loop is now Play mode inside the Unity Editor. Script changes show up in seconds. A new APK is built only when you ask to try it on the phone.

**How to test a change yourself:**
1. Open this project in Unity Hub (editor `6000.0.32f1`). Leave Unity open between changes.
2. Open the game scene if it is not already open, then press the Play button at the top.
3. Drive with **W / S** (or arrow keys), steer with **A / D**, horn **H**, interact **E**, pause **Esc**. The on-screen buttons also work with the mouse.
4. Press Play again to stop. Edit code, wait a few seconds for the scripts to recompile, press Play again.

**What we are trying to do next:**
Code changes are checked in Play mode. `Builds\FoodDeliverySimulator.apk` is rebuilt only for a phone test.

---

## 2026-12-29 — Game runs on your phone; change requests begin

**What you asked for:**
Install Unity, build the game, and give you an APK you could test on your Android phone with no cable. Then start taking change requests.

**What was done:**
- You installed the APK on your phone and tested it. **The game runs.**
- You asked for this work-log file. It is created now.

**What we are trying to do next:**
You will send a list of changes you want in the game. For each batch:
1. The game code in this folder is edited.
2. Unity rebuilds `Builds\FoodDeliverySimulator.apk` (about 10 minutes, warm cache).
3. The new APK is given to you to install over the old one. Your saved money and level stay.
4. A new dated entry is added at the top of this file.

---

## 2026-12-28 to 2026-12-29 — Full game build, install chain, and first APK

**What you asked for:**
"Build a complete, playable Android game called Food Delivery Simulator" — a low-poly 3D Indian-city delivery game with missions, traffic, economy, garage upgrades, offline save, touch controls. Milestones 1 to 6. A real game, not a demo. Then: "install it and build it", "test it on my Android device".

**What was done (code):**
- The repo already contained Milestone 1: project config, procedural low-poly city, scooter + rider, third-person camera, mobile touch controls, fuel and damage systems, EditMode tests.
- Milestones 2–6 were implemented in code:
  - Delivery mission loop: 12 orders, restaurant pickup, customer delivery, timers, reward math, star ratings, handover animation, completion screen (`Assets\Scripts\Mission\`).
  - Money, XP, levels, average rating (`Assets\Scripts\Core\EconomyManager.cs`).
  - Offline JSON save: money, level, owned bikes, upgrades, outfit, unlocked districts (`Assets\Scripts\Core\GameState.cs`, `SaveManager.cs`).
  - AI traffic: cars, autos, bus, scooters on lane circuits with obstacle braking (`Assets\Scripts\World\TrafficManager.cs`).
  - Pedestrians walking sidewalks (`Assets\Scripts\World\PedestrianManager.cs`).
  - Level-gated district gates (levels 2 / 4 / 8) with rideable road stubs beyond (`Assets\Scripts\World\DistrictGate.cs`, `Assets\Editor\MissionWorldBuilder.cs`).
  - Garage: 3 bikes, 4 upgrade tracks, 4 outfits, showroom display bikes (`Assets\Scripts\Garage\`).
  - Minimap with target pin, nav arrow and distance (`Assets\Scripts\UI\Minimap.cs`).
  - Mission HUD and completion screen (`Assets\Scripts\UI\MissionHUD.cs`, `UIFactory.cs`).
  - Device-tier performance scaling (`Assets\Scripts\Core\PerformanceManager.cs`).
  - New EditMode tests and full manual in `README.md`.
- Compile errors found during real Unity runs were fixed (bad `using` lines, wrong Unity API names, editor-script mistakes, garage display component order).

**What was done (tools on this PC):**
- Installed Unity Hub (winget), Unity CLI (official installer), Unity editor 6000.0.32f1 and the full Android module set (SDK, NDK, OpenJDK, build tools) to `C:\Users\Rock_Star\Unity\Editor`.
- You signed in to Unity and the free Personal license was activated.
- Batch runs of `FoodDelivery.Editor.ProjectSetup.RunSetup` passed (code compiles, scene builds).
- The first APK build attempts failed: once from low RAM at the C++ link step ("LLVM ERROR: out of memory") and once from a stalled run. A retry with a warm cache succeeded.

**Result:**
- `Builds\FoodDeliverySimulator.apk`, about 31 MB, built 2026-12-29 09:25. Package `com.shuugames.fooddeliverysim`, version 0.2.0, ARM64, IL2CPP.

**Status of testing:**
- Code compiles; scene builds; APK installs and launches on your Android phone (you confirmed it runs).
- The README "Play-mode acceptance checklist" has not been walked item by item yet — user-reported issues from real play will drive fixes from here.

**Known limits (also listed in README):**
- One authored district; gates open road stubs, not full new districts yet.
- Traffic does not obey the traffic signals.
- Audio is fully synthesized (engine, horn, chimes).
- Rider and pedestrian animation is procedural, not skinned-mesh clips.

---

## How a change request is handled from now on

1. You list the changes (one per line, plain words).
2. Each change is edited into the code in this folder.
3. The work log gets a dated entry: your request, what changed, files touched.
4. The change is checked in Unity Play mode (seconds). The APK is rebuilt only when you ask to test on the phone.
