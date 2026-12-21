# Player Mechanics Engineering Log — Arena of Iron

**Owner:** Svay Monirath (Leader / Player Mechanics)
**Branch:** `monirath/player-movement`
**Unity:** `6000.3.8f1` | URP `17.3.0` | Input System `1.18.0` | Cinemachine `3.1.8`
**Course Deadline:** December 23, 2026

---

## 1. Initial Audit & Core Fixes (`d31bfc7`)
- Audited `monirath/player-movement` against `GDD-Proposal.md` and `Final Project Introduction.pdf`.
- **Fixed:**
  - Gated `PlayerCombat.OnGUI()` behind `#if UNITY_EDITOR` so debug HUD does not conflict with final UI.
  - Added `attackCooldown` and `public event Action OnParrySuccess` to `PlayerCombat.cs`.
  - Disabled `PlayerMovement` and `PlayerCombat` when `PlayerHealth.IsDead` becomes true.
  - Tagged `Player` GameObject as `Player` in `PlayerTest.unity`.
  - Intentionally deferred `Enemy` layer in `ProjectSettings/TagManager.asset` to avoid YAML merge conflicts with Chen Sovanpanha.
- **Verified:** All 16 Unity Play Mode checks in `MonirathPlayerSetup.Run` passed (`0` regression failures).

---

## 2. Cinemachine Third-Person Camera (`80d0d4f` + UX tuning)
- Installed `com.unity.cinemachine 3.1.8` via `Packages/manifest.json`.
- Created `Assets/Editor/SetupCinemachineCamera.cs` (one-click menu: `Tools -> Arena of Iron -> Setup Third-Person Camera`).
- **Root cause of initial bad camera feel:** `PlayerTest.unity` still had default `Gain: 1`, `AccelTime: 0.2`, and `PositionDamping: (1, 1, 1)` (a full 1-second lag behind the player).
- **Fixed values:** `Gain: 0.2 / -0.12`, `AccelTime: 0`, `DecelTime: 0`, `PositionDamping: (0.08, 0.12, 0.08)`, `RotationComposer.Damping: (0.06, 0.06)`, `Radius: 4.5`, over-the-shoulder offset `X = 0.45`, vertical clamp `-10..45` degrees.
- Added cursor lock on Play, unlock on `Esc` (and on disable/death), UI click guard (`EventSystem.IsPointerOverGameObject()`), and disabling `CinemachineInputAxisController` while cursor is unlocked.
- Added dynamic FOV shift (`60` walk/idle -> `65` running) in `PlayerMovement.cs`.

---

## 3. Player Model & Pro Sword and Shield Pack
- Imported `Knight D Pelegrini.fbx` (T-pose, With Skin) + 16 selected clips from `Pro Sword and Shield Pack/` into `Assets/Models/Player/ProPack/`.
- **Character color fix:** Mixamo embeds textures inside the FBX using the Built-in shader. `SetupPlayerModel.cs` creates `Textures/` and `Materials/` folders, extracts embedded textures, converts materials to `Universal Render Pipeline/Lit`, and remaps them automatically.
- **Sandbox environment:** Generated matte 512x512 procedural grass (`GrassTestTexture.png` + `GrassTest.mat`) for `Floor Mesh` in `PlayerTest.unity` and hid the `Placeholder` capsule.
- **Placeholder gear:** Attached `TempSword` (`RightHand`) and `TempShield` (`LeftHand`, angled forward for block readability).

---

## 4. Animator Controller & Movement Feel
- **Base Layer (`Locomotion` 2D Freeform Directional Blend Tree):**
  - Camera-facing combat strafe mode (`W` forward, `S` walk back, `A`/`D` strafe left/right).
  - Default = **Walk** (`walkSpeed = 2.2`), hold **`Left Shift`** to **Run** (`moveSpeed = 3.8`), blocking slows to `65%`.
  - Measured `averageSpeed` from Unity `Editor.log`:
    - Walk clips: `+1.34 m/s` forward, `-1.02 m/s` back.
    - Run clips: `+3.79 m/s` forward, `-3.54 m/s` back.
    - Strafe clips were diagonal (`(-0.40, -0.91)`, `(0.45, 1.03)`, `(0.49, 3.07)`, `(-1.66, -2.72)`), so `SetupPlayerModel.cs` plots each clip at its real normalized direction vector instead of `(±1, 0)`.
- **Upper Body Layer (`UpperBodyBlock` with `UpperBodyMask.mask`):**
  - Masks `LeftArm`, `RightArm`, `LeftFingers`, `RightFingers`, `Head`, `LeftHandIK`, `RightHandIK`.
  - Keeps legs walking/strafing smoothly while holding looping `BlockIdle`, and flashes `BlockImpact` on parry or blocked hit.
- **Combo system:**
  - Hits 1 & 2: Upright standing swings (`slash (3).fbx`, `slash (4).fbx`).
  - Hit 3 (finisher): Randomly picks jump attack (`attack.fbx`) or spin slash (`slash (2).fbx`) via `FinisherVariant` (`0` or `1`).
  - Combo input buffering (`queuedAttack`) + `attackCooldown = 0.85s` prevents spam-restarting swings.
  - Attack start snaps facing toward `Camera.main.forward`.
- **Death safety:** Added `IsDead` bool guard on all non-death `AnyState` transitions, resets `IsBlocking` in `OnDisable()`, and drops `UpperBodyBlock` layer weight to `0` on death.

---

## 5. Code Review Fixes (`/gstack-review`)
1. Reset `IsBlocking` Animator bool in `PlayerCombat.OnDisable()`.
2. Clear `parryTimer` when block exhausts stamina in `UpdateBlock()`.
3. Prevent same-frame Block + Attack desync and ignore attacks when dead.
4. Guard `PlayerHealth.TakeDamage()` against `float.NaN` and `float.IsInfinity`.
5. Refresh `Camera.main` lazily and reset velocities/Animator floats in `PlayerMovement.OnDisable()`.
6. Gate cursor re-lock on `!EventSystem.IsPointerOverGameObject()` and toggle `CinemachineInputAxisController` with lock state.
7. Ensure `Textures`/`Materials` folders exist before `ExtractTextures()`.
8. Erase `SessionState` in `MonirathPlayerSetup` `catch` block and reset static fields / deduplicate `OnPlayMode`.
9. Fixed `AvatarMaskBodyPart.LeftArmIK/RightArmIK` -> `LeftHandIK/RightHandIK` compile error.

---

## 6. Real Blade Hitbox, Multi-Hit & Training Dummy
- Created `Assets/Scripts/Combat/TrainingDummy.cs` (`IDamageable`, white hit-flash, knock-tilt, world-space HP bar, auto-respawn in `2s`, cyan/green hitbox Gizmo).
- Created `Assets/Scripts/Combat/SwordHitbox.cs`:
  - Trigger collider directly on `TempSword/Blade` with kinematic `Rigidbody` (`ContinuousSpeculative`) so Unity fires triggers reliably against static colliders.
  - Draws yellow (idle) / red (active) wireframe Gizmo.
  - Switched from single `HashSet` to **per-target re-hit cooldown (`Dictionary<IDamageable, float>`, `rehitCooldown = 0.30s`)** so multi-hit/spin swings can hit the same enemy twice when the blade passes through twice.
  - Fires `OnHitLanded` -> triggers **hitstop (`0.045s` Animator freeze)** in `PlayerCombat.cs` for impact weight.
- Hitbox active window is now driven by **`animator.GetCurrentAnimatorStateInfo(0).normalizedTime`** (`0.18..0.78`) across `Slash1`, `Slash2`, `FinisherJump`, and `FinisherSpin` instead of a fixed click timer.

---

## 7. Third-Person Melee Research Takeaways (Dark Souls / God of War)
1. **Hitstop (3-frame freeze on impact):** Added (`0.045s` attacker Animator pause).
2. **Dynamic FOV shifting:** Added (`60` walk -> `65` run).
3. **Dual-camera + Midpoint lock-on:** Future upgrade — blend between free orbit and a lock-on camera tracking `(Player + Enemy) / 2`.
4. **Cinemachine Impulse (directional camera shake):** Recommended next juice upgrade on sword hit / parry.
5. **Cinemachine Deoccluder:** Add when integrating into `ColosseumArena` so stone walls/pillars never block the camera.

---

## 8. Remaining Work Before Final Merge
- [ ] Run `Tools -> Arena of Iron -> Setup Player Model & Animator` in Unity and test feel with **Gizmos** ON.
- [ ] Re-run `MonirathPlayerSetup.Run` once Unity Editor is closed (automated verification).
- [ ] Delete unused old FBX files from `Assets/Models/Player/` and keep `Pro Sword and Shield Pack/` + `My project (2)/` + `My project (3)/` out of git.
- [ ] Agree on `Enemy` layer in `TagManager.asset` with Chen Sovanpanha.
- [ ] Wire `Player` and `ThirdPersonCamera` into `ColosseumArena` once built; add `CinemachineDeoccluder`.
- [ ] Add `README.md` at repo root (course submission requirement).

---

## 9. Combo Lock, Walk Speed & Aim Offset Tuning
- **No early cancel on `Slash2` -> `Slash3`:** Added `CanStartNextAttack()` + `IsAttackState()` in `PlayerCombat.cs`. Buffered clicks wait until the active attack animation reaches `normalizedTime >= 0.85f` instead of firing off a fixed `0.85s` timer.
- **Faster walk (using run `3.8` as ceiling):** Raised `walkSpeed` from `2.2` to `2.8` in `PlayerMovement.cs` and `SetupPlayerModel.cs`.
- **Forward slash aim correction:** Added tunable `attackYawOffset = 15f` in `PlayerCombat.cs` to counteract Mixamo's left-angled sword stance so swings aim straight ahead.
