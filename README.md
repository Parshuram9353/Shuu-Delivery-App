# Food Delivery Simulator — Unity Android Game

A stylized **low-poly 3D food-delivery driving game** set in a fictional Indian city
(inspired by Bengaluru), built with **Unity 6 LTS + URP + the new Input System**.

You play a delivery rider on a scooter: take orders, ride to the restaurant, pick up
the food, deliver it to the customer before the timer runs out, earn money and XP, buy
faster bikes and upgrades in the garage, and unlock new district roads as you level up.
Single-player and fully **offline**.

> **Status — read this first**
> All six milestones are implemented in this repository: project configuration, the
> procedural low-poly city, scooter + rider, camera, mobile controls, the full delivery
> mission loop, minimap + navigation, economy/XP/levels, traffic + pedestrians, garage
> shop with bikes/upgrades/outfits, district gates, device-tier performance scaling,
> offline JSON save system, EditMode tests and Android build scripts.
> **It has not been run in Unity on this authoring machine** (Unity Editor is not
> installed there). Everything is written to compile and run, but per the project rule
> *"do not claim something works without testing it"*, treat the game as
> **implemented, pending your first Play-mode verification**. The checklists in
> [Testing](#testing) are the acceptance gate. Report any failing item with the
> Console error text and it gets fixed before anything else.

---

## 1. Requirements

| Tool | Version |
|---|---|
| Unity Editor | **Unity 6 LTS — 6000.0.x** (project targets `6000.0.32f1`; any 6000.0 patch opens it) |
| Unity Hub | Latest (for install + free Personal license sign-in) |
| Android Build Support module | Unity Hub → Installs → Add Modules → **Android Build Support** (bundles OpenJDK, Android SDK, NDK) |
| Android device (optional) | Android 7.0+ (API 24), ARM64, USB debugging enabled |

Packages are pinned in `Packages/manifest.json` (URP 17.0.3, Input System 1.11.2,
uGUI 2.0.0, Test Framework 1.4.5, AI Navigation 2.0.5). Unity resolves them on first
open — no manual package installation needed.

## 2. Quick start (5 steps)

1. **Unity Hub → Add → select this folder** (`Shuu Delivery App`).
2. Open it with your installed **Unity 6 LTS (6000.0.x)**.
3. Wait for package resolution + script compilation. **Setup runs automatically** on
   first open (menu: `Food Delivery → Setup Project (All Milestones)` re-runs it).
   Setup creates the URP mobile pipeline, Android player settings, all materials, the
   scooter/rider prefabs and rebuilds `Assets/Scenes/Game.unity` with every manager wired.
4. **Restart Unity once** if prompted / if controls don't respond on the very first
   Play (the Active Input Handling switch to the new Input System needs one restart).
5. Open `Assets/Scenes/Game.unity` and press **Play**. You spawn on the scooter in front
   of Shuu Garage; the first order arrives within a few seconds.

If setup ever fails, the Console prints the exact step; re-run
`Food Delivery → Setup Project (All Milestones)`. To regenerate the world from scratch:
`Food Delivery → Rebuild City and Scene`.

## 3. Controls

### Keyboard / gamepad (editor testing)
| Action | Keyboard | Gamepad |
|---|---|---|
| Accelerate | `W` / `↑` | Right trigger |
| Brake / reverse | `S` / `↓` | Left trigger |
| Steer | `A` `D` / `←` `→` | Left stick X |
| Interact (pickup / deliver / ride / get off / garage) | `E` | X (west) |
| Horn | `H` | B (east) |
| Pause | `Esc` | Start |

### Android touch (landscape)
- **Bottom-left:** `<` `>` steering (hold), `HORN` above.
- **Bottom-right:** `GAS`, `BRAKE`, and the dynamic action button — its label switches
  between `GET OFF` / `RIDE` / **`PICK UP`** / **`DELIVER`** depending on context.
- **Top-right:** pause (`II`) → Resume / **Garage** / Respawn / Quit.
- **Top-left:** minimap with player arrow and mission target pin; below it the
  navigation arrow with distance and current step.
- Multi-touch works: steer + gas with two fingers simultaneously.
- UI respects `Screen.safeArea` (notches / rounded corners).

### On foot
After getting off: `<` `>` turn the rider, `GAS` walks forward, `BRAKE` steps back.
Walk to the scooter and press the action button to mount again.

## 4. What you can do in the game

- **Ride** a physically-simulated scooter (raycast suspension, lean, grip, wheel spin,
  fork steering, engine/brake/reverse, speed-sensitive steering).
- **Delivery missions (the core loop):** orders arrive automatically — restaurant name,
  dish, reward and countdown appear in the mission panel; an orange beacon marks the
  restaurant; stop nearby and press the action button to **collect the food** (a package
  appears on the rider's backpack); a green beacon and a waiting customer mark the
  destination; stop and press the action button to **hand over the food** (arc
  handover animation); the completion screen shows time left, reward (with early-bonus
  or late-penalty math), star rating, XP and balance. 12 sample orders cycle with varied
  restaurants, dishes and customer homes.
- **Economy:** earn rupees and XP, level up, build an average delivery rating.
- **Garage:** three bikes (Shuu Zip / Sport / Cruiser) with real stat changes, four
  upgrade tracks (engine, brakes, handling, fuel tank — 3 levels each), four rider
  outfits that recolour the rider, and three showroom display scooters in the garage
  bay. Open it parked at the garage or from the pause menu.
- **Districts:** three level-gated boom barriers (levels 2 / 4 / 8) across the boundary
  road openings; each unlocks real rideable road stubs beyond the old edge.
- **Traffic & pedestrians:** AI cars, autos, a bus and scooters drive lane circuits
  around every block, slowing for obstacles ahead (including you); pedestrians walk the
  sidewalk rings with animated legs.
- **Fuel & damage:** fuel burns while riding (refill at the Fuel Point canopy); hard
  crashes damage the scooter and derate the engine (repair in the garage bay).
- **HUD:** speedometer, fuel gauge, damage bar, mission panel + timer, money/level/rating
  bar, minimap + navigation arrow, pause menu.
- **Offline save:** money, XP, level, owned bikes, equipped bike, upgrade levels,
  outfit, unlocked districts, delivery stats and settings persist to
  `persistentDataPath/food_delivery_save.json` automatically.
- **Performance scaling:** startup device-tier estimation adjusts frame rate target,
  URP render scale and shadow distance.

## 5. Architecture — where everything lives

### Runtime scripts (`Assets/Scripts/`, assembly `FoodDelivery.Runtime`)
| File | Responsibility |
|---|---|
| `Core/GameManager.cs` | Game flow: mount/dismount, pause, respawn, hints, interact routing (mission → garage → mount) |
| `Core/GameInput.cs` | Shared input state (keyboard + touch combined), edge actions |
| `Core/InputReader.cs` | Unity Input System actions built in code (keyboard + gamepad) |
| `Core/GameState.cs` | Serializable save data (money, XP, bikes, upgrades, districts) |
| `Core/SaveManager.cs` | Offline JSON save/load/delete in persistentDataPath |
| `Core/EconomyManager.cs` | Money, XP, levels, ratings, district unlocks + pure reward math |
| `Core/PerformanceManager.cs` | Device-tier frame-rate / render-scale / shadow tuning |
| `Core/RuntimeKit.cs` | Runtime low-poly meshes: traffic vehicles, pedestrians, beacons, food package |
| `Vehicle/MotorcycleController.cs` | Raycast-suspension bike physics, fuel, damage, visuals |
| `Vehicle/BikeMath.cs` | Pure tuning math (unit-tested) |
| `Player/PlayerController.cs` | On-foot CharacterController movement |
| `Player/RiderAnimator.cs` | Procedural idle/walk/ride poses & blending (no clip assets) |
| `Camera/CameraController.cs` | Third-person follow, wall avoidance, speed FOV |
| `Missions/MissionCatalog.cs` | Pure order menu + limits/XP math (unit-tested) |
| `Missions/MissionManager.cs` | Order lifecycle, timers, pickup/deliver interaction, beacons, handover animation |
| `World/CityLayout.cs` | Deterministic district data (shared with editor + tests) |
| `World/CityRegistry.cs` | Live POI references: restaurants, houses, gates, garage, fuel |
| `World/ServiceZone.cs` | Drive-in refuel / repair triggers |
| `World/DistrictGate.cs` | Level-locked barriers; unlock animation + gate/level mapping |
| `World/TrafficManager.cs` + `TrafficAI` | Pooled kinematic traffic on lane circuits, obstacle slowdown |
| `World/PedestrianManager.cs` | Sidewalk walkers with leg animation |
| `World/TrafficLightController.cs` | Signal cycling |
| `Garage/GarageManager.cs` | Bike/upgrade/outfit catalogue, purchases, live stat application |
| `Garage/GarageUI.cs` | Runtime-built garage screen (buy/equip buttons all wired) |
| `UI/UIFactory.cs` | Runtime uGUI construction helpers |
| `UI/HUD.cs` | Speed, fuel, damage, hints, dynamic action-button label |
| `UI/MissionHUD.cs` | Money/level/rating bar, mission panel + timer, completion screen |
| `UI/Minimap.cs` | Overhead RenderTexture minimap, blips, navigation arrow + distance |
| `UI/PauseMenu.cs` | Pause / Resume / Garage / Respawn / Quit |
| `UI/PressableButton.cs` | Multi-touch control buttons |
| `UI/SafeAreaFitter.cs` | Android notch-safe UI |
| `Audio/ProceduralAudio.cs` | Synthesized engine, horn, clicks, order/success/pickup/fail chimes |
| `Audio/VehicleAudio.cs` | Engine pitch/volume by speed & throttle, one-shots |
| `Audio/GameAudio.cs` | 2D event one-shots honouring the sound setting |

### Editor generators (`Assets/Editor/`, assembly `FoodDelivery.Editor`)
| File | Responsibility |
|---|---|
| `ProjectSetup.cs` | Auto-bootstrap: folders, layers, URP mobile asset, Android settings, menus |
| `Palette.cs` | ~90 shared URP/Lit materials (the city colour palette) |
| `MeshBuilder.cs` | Flat-shaded low-poly mesh construction, submesh per material |
| `ModelFactory.cs` | Scooter + rider models → prefabs |
| `PropFactory.cs` | Houses, apartments, shops, temple, petrol station, garage, props |
| `CityBuilder.cs` | District assembly: roads, blocks, furniture, signals, boundary |
| `MissionWorldBuilder.cs` | District gates + signage, segmented boundary walls, district road stubs |
| `UIBuilder.cs` | Canvas, HUD, touch controls, pause menu (all wired) |
| `SceneBuilder.cs` | Builds `Game.unity` with every manager + garage showroom wired |
| `BuildScript.cs` | Android APK / AAB build entry points (menu + batchmode) |

### Generated assets (created by setup, safe to regenerate)
- `Assets/Generated/Materials/` — palette materials
- `Assets/Generated/Meshes/` — every low-poly mesh (original, code-generated)
- `Assets/Generated/Prefabs/` — `Scooter.prefab`, `Rider.prefab`
- `Assets/Generated/Settings/` — `URP-Mobile.asset` (+ renderer)
- `Assets/Scenes/Game.unity` — the playable scene

### Tests (`Assets\Tests\EditMode\`)
`CityLayoutTests`, `BikeMathTests`, `GameInputTests`,
`EconomyProgressionTests` (reward bonus/penalty, ratings, level costs, save round-trip,
gate mapping), `MissionCatalogTests` (12 orders, valid anchors, time limits, traffic
circuit coverage).

## 6. Testing

### A. EditMode tests (no Play needed)
- In Unity: **Window → General → Test Runner → EditMode → Run All**.
- Or CLI (replace the Unity path with yours):
```bat
"C:\Program Files\Unity\Hub\Editor\6000.0.32f1\Editor\Unity.exe" -batchmode -quit ^
  -projectPath "C:\Users\Rock_Star\Desktop\ckp\Shuu Delivery App" ^
  -runTests -testPlatform EditMode ^
  -testResults "%TEMP%\fd-tests.xml" -logFile "%TEMP%\fd-tests.log"
```
Exit code 0 = all passed; results in `fd-tests.xml`.

### B. Play-mode acceptance checklist
Open `Game.unity`, press Play, and verify each item:

1. Scene renders in colour (URP active, no magenta materials), soft shadows, fog.
2. Rider is seated on the scooter at spawn; camera sits behind/above.
3. `W` accelerates smoothly toward ~60 km/h; wheels spin; fork steers; body leans.
4. `S` brakes to a stop, then reverses (max ~9 km/h). `H` honks.
5. **Within a few seconds an order chime plays** and the mission panel shows the
   restaurant, dish, reward and countdown; an orange beacon stands at the restaurant.
6. Ride there (follow the red minimap pin / nav arrow + distance). Stop within ~8 m;
   the action button reads **`PICK UP`**; press `E` → package appears on the backpack,
   beacon moves to the customer (green) with a waiting figure beside it.
7. Ride to the customer; press the action button when it reads **`DELIVER`** → the
   package arcs into the customer's hands, success chime plays, completion screen shows
   time left, reward, stars, XP, balance; **CONTINUE** closes it and the next order
   arrives after a short beat.
8. Let a timer expire once on purpose: a fail blip plays, the panel resets, a new order
   arrives — confirm the late-delivery path halves the reward instead (deliver one
   order late-but-in-time is fine; expiring fully abandons it).
9. Fuel gauge drops while riding; stop inside the Fuel Point canopy → refills.
10. Crash hard → damage rises and the engine feels weaker; stop in the garage bay →
    damage repairs; **while stopped there, `E` opens the GARAGE screen** (also reachable
    from pause → Garage). Buy nothing yet — check every row renders with prices/levels.
11. Garage: pick *Shuu Sport* (needs Rs 2500 — deliver orders or temporarily raise money
    in the save file to test), press BUY / EQUIP, CLOSE → the scooter body recolours red
    and accelerates harder; buy one upgrade level and confirm the pips update.
12. Outfits: choose one → the rider's jacket/backpack recolour immediately.
13. Traffic vehicles drive lane circuits and brake behind you when you block them;
    pedestrians walk sidewalk rings with moving legs.
14. `E` at low speed dismounts; walk; `E` near the bike mounts again.
15. Pause → Resume / Respawn / Quit all work; Garage button opens the shop.
16. Ride to a district gate: the boom blocks the road and the sign names the level;
    level up to 2 (or edit the save file) → chime plays, barrier sinks below the road,
    and the road stub beyond it is rideable.
17. Money/level/rating in the HUD change after a delivery; **stop Play, press Play
    again** → money, level, bike, upgrades and unlocked gates are restored from the save.
18. Traffic lights cycle; no console errors during 5 minutes of play.

**Report any failing item with the Console error text — that drives the fix.**

### C. On-device test
Build the APK (below), then:
```bat
"%LOCALAPPDATA%\Android\Sdk\platform-tools\adb.exe" install -r "Builds\FoodDeliverySimulator.apk"
```
Check: landscape lock, multi-touch steering + gas, safe area, minimap and garage screens
on small displays, 30–60 FPS (`adb shell dumpsys gfxinfo com.shuugames.fooddeliverysim`),
backgrounding the app then returning keeps the save, no crashes.

## 7. Building for Android

One-time: Unity Hub → your Editor → **Add Modules → Android Build Support**
(includes OpenJDK + SDK + NDK), and activate the free **Personal license**
(Hub sign-in).

- **Menu:** `Food Delivery → Build Android APK` (or `... App Bundle (AAB)`).
  Output: `Builds/FoodDeliverySimulator.apk` / `.aab`.
- **CLI:**
```bat
"C:\Program Files\Unity\Hub\Editor\6000.0.32f1\Editor\Unity.exe" -batchmode -quit ^
  -projectPath "C:\Users\Rock_Star\Desktop\ckp\Shuu Delivery App" ^
  -executeMethod FoodDelivery.Editor.BuildScript.BuildAPK -logFile "%TEMP%\fd-build.log"
```

Player settings already configured: ARM64 + IL2CPP, OpenGLES3, landscape,
minSdk 24, targetSdk auto, package `com.shuugames.fooddeliverysim`, v0.2.0 (code 2).

## 8. Performance design (mobile)

- Original **low-poly flat-shaded meshes** for the whole city; runtime-spawned traffic,
  pedestrians and beacons are primitives with shared cached materials and shadows off.
- ~90 shared materials + static batching for the city; runtime props batch by shared material.
- One realtime directional light, 1024 shadow map (device tier scales distance 35–70 m).
- Minimap camera renders on demand (≈8 fps) into a 512² RenderTexture.
- Traffic is kinematic (no physics solve), pooled once at startup, fixed-step movement.
- URP mobile tune: MSAA 2×, LDR, tiered render scale 0.8–1.0, SRP batcher on.
- `Application.targetFrameRate` 30–60 by tier, vSync off; bike physics at 50 Hz.

## 9. Troubleshooting

| Symptom | Fix |
|---|---|
| Controls dead on first Play | Restart Unity once (Input System backend switch). |
| Magenta materials | Re-run `Food Delivery → Setup Project (All Milestones)`; see its Console message for the manual URP asset step. |
| Orders never arrive | Console error near `MissionManager` — the registry anchors are missing; re-run setup (it rebuilds the scene). |
| Action button does nothing at a restaurant/customer | You must be within the beacon radius and nearly stopped (bike < 8 km/h) or on foot. |
| Garage screen won't open from the world | Stand/park within ~16 m of the Shuu Garage building; pause → Garage always works. |
| Save not restoring | File lives at `persistentDataPath/food_delivery_save.json` (Windows editor: `%LOCALAPPDATA%\..\Low\...\`); delete it to reset progress. |
| Bike too twitchy / slow | Tune `MotorcycleController` fields; garage upgrades modify engine/brakes/handling/fuel multiplicatively. |
| Traffic drives through me slowly | Traffic is kinematic; it brakes for obstacles ahead and never rams — collisions push the player bike realistically. |
| Minimap arrow spins the wrong way | `Minimap.cs` applies yaw directly; flip the sign on `playerBlipDir.localRotation` if your build mirrors it (report it and it gets fixed in code). |
| Android build error about SDK/NDK | Install the Android Build Support module via Hub; let Unity use its embedded SDK/NDK/JDK. |
| Stuck inside geometry | Pause → Respawn. |

## 10. Milestone roadmap

| Milestone | Scope | Status |
|---|---|---|
| M1 | Project, city, rider, scooter, camera, mobile controls, fuel/damage/service zones | Implemented — awaiting Play-mode verification |
| M2 | Restaurants, pickup, customers, delivery, handover animation, completion screen | Implemented — awaiting verification |
| M3 | Minimap, navigation, money/rewards, timer, HUD, completion rewards | Implemented — awaiting verification |
| M4 | AI traffic (cars, autos, bus, scooters), pedestrians, 12 sample missions | Implemented — awaiting verification |
| M5 | Garage shop, bikes, upgrades, outfits, XP/levels, district gate unlocks | Implemented — awaiting verification |
| M6 | Device-tier optimization, save system, multi-resolution UI, APK + AAB scripts | Implemented — awaiting verification |

## 11. Known limitations

- One authored district; the three unlocked gates open real road stubs rather than full
  second districts — more districts are additive work in the same generators.
- Traffic follows lane circuits; it does not obey the traffic signals (visual only).
- Audio is fully synthesized (engine, horn, chimes); sample-based packs can replace
  `ProceduralAudio` without API changes.
- Rider animations are procedural; skinned meshes + clips can swap in via
  `RiderAnimator`'s joint contract.
- No object permanence for traffic/pedestrians across saves (they repopulate at start).

---
*Built as a code-first Unity project: every model, material, the whole city, traffic,
UI and audio are generated originally from C# — no third-party assets, fully offline.*
