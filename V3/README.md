# Shuu Delivery App — V3

- **Game Name:** Shuu Delivery App (Food Delivery Simulator)
- **Version:** V3
- **Engine:** Unity 6 LTS (`6000.0.32f1`) + Universal Render Pipeline (`17.0.3`)
- **Platform:** Android (API 24+, ARM64, IL2CPP, OpenGLES3)
- **Build Type:** APK (`V3/build/Shuu-Delivery-App-V3.apk`)
- **Android Package Identifier:** `com.shuugames.fooddeliverysim`

---

## Major Changes Included in V3

### 1. PBR Rendering, Lighting & Reflections
- **Procedural Normal Maps (`Assets/Editor/Palette.cs`):** Added tangent-space `_BumpMap` generation alongside albedo textures for asphalt, sidewalks, brick, wood, stucco, and grass.
- **City Reflection Probe & Post-Processing (`Assets/Editor/SceneBuilder.cs`):** Added a `CityReflectionProbe` for metallic/glass/wet-road reflections and subtle `Vignette` alongside `Bloom`, `ACES` Tonemapping, and `ColorAdjustments`.

### 2. Dynamic Weather & Day-Night System (`Assets/Scripts/World/WeatherManager.cs`)
- **Time of Day:** `Morning`, `Afternoon`, `Evening`, and `Night` lighting presets (solar angle, directional color/intensity, trilight ambient, skybox tint/exposure, and fog).
- **Weather:** `Sunny`, `Cloudy`, and `Rain` with camera-following rain `ParticleSystem`, wet-road specular/smoothness boost (`Asphalt` / `Sidewalk`), and automatic scooter `SpotLight` headlight activation during Evening, Night, and Rain.

### 3. City Environment & Audio (`Assets/Editor/PropFactory.cs`, `CityBuilder.cs`, `ProceduralAudio.cs`, `VehicleAudio.cs`, `PlayerController.cs`)
- Added electric utility poles (`UtilityPole`) along main avenues.
- Added procedural `RainLoop`, `CityAmbience`, `Footstep`, `JumpWhoosh`, and `BrakeScreech` audio clips wired to weather, on-foot movement/jumping, and hard scooter braking.

### 4. Performance & Settings (`Assets/Scripts/Core/PerformanceManager.cs`, `PauseMenu.cs`)
- Upgraded to **4-tier** graphics scaling (`Low`, `Medium`, `High`, `Ultra`) controlling target FPS (`30`/`60`), URP `renderScale`, `shadowDistance`, `msaaSampleCount`, `Bloom`, and `Vignette`.
- Added live **Weather** and **Time of Day** toggles inside the Pause → Settings menu.

### 5. Gameplay & Controls (Inherited from `main`)
- Right-side `LEFT` / `RIGHT` directional buttons, +20% larger directional buttons (`126x126`), ~2x bike steering responsiveness (`maxYawTorque = 540f`), 50% faster walking (`3.6 m/s`), running (`5.2 m/s`), and grounded jumping (`JUMP` button + `Space`).

---

## Testing & Build Status
- **Code Verification:** Compiled cleanly in **Unity `6000.0.32f1`**; all 34 EditMode tests pass.
- **APK Build Status:** Built and signature-verified on 2026-12-29 (`versionName` `3.0.0`, `versionCode` `5`).
- **APK Path:** `V3/build/Shuu-Delivery-App-V3.apk` (also `Builds/FoodDeliverySimulator_v3.apk` and `Builds/FoodDeliverySimulator.apk`, ~31.9 MB).
- **Local Fix Applied:** Assigned a URP transparent particle material to the rain `ParticleSystem` so rain streaks render in URP.

### How to Build the APK
1. Open the repository in **Unity `6000.0.32f1`** with **Android Build Support** installed.
2. Run **Food Delivery → Setup Project (All Milestones)**, then **Food Delivery → Rebuild Scene And APK**.
3. Move `Builds/FoodDeliverySimulator.apk` to `V3/build/Shuu-Delivery-App-V3.apk` and install via `adb install -r V3/build/Shuu-Delivery-App-V3.apk`.
