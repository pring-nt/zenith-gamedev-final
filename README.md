# Zenith

A fast-paced first-person 3D parkour and sword platformer built in **Unity 6 (`6000.6.0f1`, URP)**. Climb from the foothills to the summit using momentum-based movement and a versatile blade discovered mid-ascent—capable of pogo-bouncing off hazards, boomerang throws at distant switches, and multi-laser parries.

---

## Gameplay Features

### Momentum Parkour (`Player/`)
* **Fluid First-Person Movement:** Walking, sprinting, crouching (shrinking the collider from the top while keeping feet planted), and ground/mid-air sliding (`PlayerMovement`, `Sliding`, `PlayerStance`).
* **Slope & Air Momentum:** Downhill slope acceleration, uphill damping, and temporary air boost caps that preserve wall-jump and pogo momentum.
* **Wall-Running:** Horizontal wall-runs with vertical climbing (`Shift`), descending (`Ctrl`), wall-jumping (`Space`), and per-wall reuse cooldowns (`WallRunning`).
* **Camera Feel:** Dynamic FOV scaling, wall-run camera tilt, damage roll kicks, directional swing view-bobbing, and hit/parry camera punches (`PlayerCamera`).

### Sword Combat & Traversal (`Sword/`)
* **Melee & Pogo (`LMB`):** Sphere-cast/overlap melee strikes with randomized swing animations; looking downward mid-air triggers an overhead pogo strike off `PogoTarget` hazards that launches the player upward and resets wall-run lockouts (`SwordController`).
* **Boomerang Throw (`Q`):** Launches `ThrownSword` forward with anti-tunneling sweep detection, hitting enemies and remote levers outbound and on return before catching back into the hand.
* **Multi-Laser Parry (`RMB`):** Timed parry window capable of deflecting multiple incoming `TurretLaser` bolts back at their firing turrets, with instant parry cooldown recovery on success.
* **Feedback & Narrative Touch:** Hit-stop (`HitStop`), trail/particle VFX (`SwordVFX`, impact sparks, parry burst), dual-source pitched audio (`SwordAudio`, `PlayerAudio`), and an altitude-driven blade glow/hum (`SwordAltitudeGlow`).

### Enemies, Hazards & Progression (`Enemies/`, `Environment/`)
* **Laser Turrets:** Line-of-sight targeting with randomized per-turret wake delays (`minStartDelay`/`maxStartDelay`), `LineRenderer` tracking-to-lock telegraphs, audio cues, and homing reflected-bolt destruction (`Turret`, `TurretLaser`).
* **Interactive Environment:** `IHittable` melee/thrown `Lever` switches driving `MovableObject` gates/bridges, `SpikeHazard` pogo pits, `CheckpointManager`/`CheckpointZone` progression, `KillPlane` fall recovery, and the `SummitPedestal` finale.

### UI & Persisted Settings (`UI/`)
* **Menus:** Main Menu, `Esc` Pause Menu, Death Screen (`R` quick-respawn), Summit Ending Title Card, and Exit Confirmation modals (`MainMenuUI`, `PauseMenuUI`, `DeathScreenUI`, `EndingCardUI`, `ExitConfirmModal`).
* **Persisted Settings (`PlayerPrefs`):** Mouse Sensitivity, Base FOV, Master / SFX / Music `AudioMixer` volumes, Fullscreen toggle, and Resolution selector (`GameSettings`, `SettingsMenuUI`, `SettingsApplier`).
* **HUD:** Smoothed health bar, crosshair, damage vignette flash, mid-flight sword indicator, and dynamic screen-space interaction prompts (`PlayerHUD`, `InteractPromptUI`).

---

## Controls

| Action | Key / Input |
| :--- | :--- |
| Move | `W` `A` `S` `D` |
| Jump / Wall-Jump | `Space` |
| Sprint / Wall-Climb Up | `Left Shift` |
| Crouch / Slide / Wall-Climb Down | `Left Ctrl` |
| Melee Attack / Downward Pogo | `Left Mouse Button` |
| Parry Lasers | `Right Mouse Button` |
| Throw Sword | `Q` |
| Interact (Pick Up / Place Sword) | `E` |
| Pause / Back | `Esc` |
| Quick Respawn (Death Screen) | `R` |

---

## Project Structure

```text
Assets/Scripts/
├── Enemies/
│   ├── Turret.cs
│   └── TurretLaser.cs
├── Environment/
│   ├── CheckpointManager.cs
│   ├── CheckpointZone.cs
│   ├── KillPlane.cs
│   ├── Lever.cs
│   ├── MoveableObject.cs
│   ├── PogoTarget.cs
│   ├── SpikeHazard.cs
│   └── SummitPedestal.cs
├── Player/
│   ├── MoveCamera.cs
│   ├── PlayerAudio.cs
│   ├── PlayerCamera.cs
│   ├── PlayerData.cs
│   ├── PlayerInput.cs
│   ├── PlayerMovement.cs
│   ├── PlayerStance.cs
│   ├── PlayerStats.cs
│   ├── Sliding.cs
│   └── WallRunning.cs
├── Sword/
│   ├── SwordAltitudeGlow.cs
│   ├── SwordAnimationEvents.cs
│   ├── SwordAudio.cs
│   ├── SwordController.cs
│   ├── SwordPickup.cs
│   ├── SwordVFX.cs
│   └── ThrownSword.cs
├── UI/
│   ├── DeathScreenUI.cs
│   ├── EndingCardUI.cs
│   ├── ExitConfirmModal.cs
│   ├── GameSettings.cs
│   ├── InteractPromptUI.cs
│   ├── MainMenuUI.cs
│   ├── PauseMenuUI.cs
│   ├── PlayerHUD.cs
│   ├── SettingsApplier.cs
│   └── SettingsMenuUI.cs
├── HitStop.cs
├── IDamageable.cs
└── IHittable.cs
```

---

## Tech Stack & Credits
* **Engine:** Unity 6 (`6000.6.0f1`), Universal Render Pipeline (URP)
* **Unity Registry Packages:** `com.unity.inputsystem`, `com.unity.textmeshpro` / `com.unity.ugui`, `com.unity.probuilder`, `com.unity.render-pipelines.universal`
* **Third-Party Visual / Audio Assets:**
  * *Snow Mountain* environment/material assets
  * *Brackeys VFX Bundle* (particle textures/materials)
  * *AmbientCG* (textures/materials)
  * *And other assets I found on the internet (mostly SFX)*

---

## Building & Running
1. Open the project in **Unity `6000.6.0f1`**.
2. Open **File → Build Profiles** and verify the Scene List order:
   * `0`: `MainMenu`
   * `1`: Level scene
3. Launch from the `MainMenu` scene in the Editor or build a **Windows x64** standalone executable.
