# Player Mechanics Fix Plan (Ponytail)

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Finish the remaining player-mechanics requirements for Svay Monirath's branch (`monirath/player-movement`) with the smallest possible diff: repo cleanup, death lock + `Player` tag, minimal parry/attack hooks, and a Cinemachine third-person mouse camera.

**Architecture:** Reuse existing scripts (`PlayerMovement.cs`, `PlayerCombat.cs`, `PlayerHealth.cs`) and the existing Play Mode check harness (`MonirathPlayerSetup.cs`). Add no new wrapper scripts or `IDamageable` breaking changes — use a single `event Action OnParrySuccess` on `PlayerCombat` and Unity's built-in Cinemachine components instead of custom camera code.

**Tech Stack:** Unity `6000.3.8f1`, Input System `1.18.0`, URP `17.3.0`, Cinemachine `3.x` (to be added via Package Manager).

**Spec:** `GDD-Proposal.md` (Section 3 Core Gameplay, Section 7 Technical Requirements, Section 8 Team Roles).

## Global Constraints
- Do not modify `ProjectSettings/TagManager.asset` (deferred to avoid YAML merge conflicts with Chen Sovanpanha's enemy branch).
- Do not modify `Assets/Scripts/Combat/IDamageable.cs` signature (Chen's enemies depend on `TakeDamage(float amount)`).
- Keep `PlayerTest.unity` working with `MonirathPlayerSetup.Run`.
- Zero emojis in code, logs, or commits.
- Conventional Commits on branch `monirath/player-movement`.

## Review Focus
- **Dead player input:** Pressing WASD, Left-Click, or Right-Click after `IsDead == true` must do nothing (no movement, no attacks, no blocking).
- **Attack spam:** Rapidly clicking Left-Click faster than `attackCooldown` must not drain stamina or advance `comboStep` on every click.
- **Uncommitted `OnGUI()`:** Must not render raw debug boxes over Phally's final UI in builds (`#if UNITY_EDITOR` or removed).
- **Cinemachine camera reference:** `PlayerMovement` reads `Camera.main.transform`; `Main Camera` must stay tagged `MainCamera` with a `CinemachineBrain`.
- **Untracked nested projects:** `My project (2)/` and `My project (3)/` must never be staged in git.

---

### Task 1: Clean up untracked clutter and gate debug HUD

**Files:**
- Modify: `Assets/Scripts/Player/PlayerCombat.cs:93-106`
- Delete or keep untracked: `My project (2)/`, `My project (3)/` (ask user before deleting from disk; never `git add` them)
- Decide: `Assets/GroundColor.mat` and `Assets/PlayerColor.mat` (keep only if referenced by `PlayerTest.unity`, otherwise remove)

- [ ] **Step 1: Check whether `GroundColor.mat` and `PlayerColor.mat` are referenced by `PlayerTest.unity`**

Run: `grep -E "GroundColor|PlayerColor" Assets/Scenes/PlayerTest.unity Assets/*.mat.meta`
Expected: Confirm GUID match before deciding to commit or leave out.

- [ ] **Step 2: Gate `OnGUI()` in `PlayerCombat.cs` behind `#if UNITY_EDITOR`**

Wrap `OnGUI()` in `#if UNITY_EDITOR` ... `#endif` so editor testing still shows `PARRY!` / `STAMINA`, while player builds show zero debug boxes over the real HUD.

- [ ] **Step 3: Check `git status`**

Run: `git status -sb`
Expected: Only intentional files changed; `My project (2)/` and `My project (3)/` are not staged.

---

### Task 2: Lock controls on death and tag Player

**Files:**
- Modify: `Assets/Scripts/Player/PlayerHealth.cs`
- Modify: `Assets/Scenes/PlayerTest.unity:440-441`
- Test: `Assets/Editor/MonirathPlayerSetup.cs` (case 7)

**Interfaces:**
- Consumes: `PlayerMovement` and `PlayerCombat` components on the same GameObject.
- Produces: On `IsDead == true`, `PlayerMovement.enabled = false` and `PlayerCombat.enabled = false`. `Player` GameObject uses `m_TagString: Player`.

- [ ] **Step 1: Extend the death check in `MonirathPlayerSetup.cs` (case 7)**

Assert after `health.TakeDamage(100f)`:
`Require(!player.GetComponent<PlayerMovement>().enabled && !combat.enabled, "Death disables movement and combat");`

- [ ] **Step 2: Run the check to confirm it fails (optional if running Unity headless)**

Expected: `Death disables movement and combat` fails because neither component is disabled yet.

- [ ] **Step 3: Disable `PlayerMovement` and `PlayerCombat` inside `PlayerHealth.TakeDamage` when `IsDead` becomes true**

In `PlayerHealth.Awake()` cache `private PlayerMovement movement;` (alongside `combat`), and inside `if (IsDead)`: set `if (movement != null) movement.enabled = false;` and `if (combat != null) combat.enabled = false;`.

- [ ] **Step 4: Set `Player` tag in `Assets/Scenes/PlayerTest.unity`**

Change `m_TagString: Untagged` on the `Player` GameObject to `m_TagString: Player`.

- [ ] **Step 5: Commit**

```bash
git add Assets/Scripts/Player/PlayerHealth.cs Assets/Scripts/Player/PlayerCombat.cs Assets/Scenes/PlayerTest.unity Assets/Editor/MonirathPlayerSetup.cs
git commit -m "fix: disable player controls on death, tag Player, gate debug GUI"
```

---

### Task 3: Add attack cooldown and `OnParrySuccess` event

**Files:**
- Modify: `Assets/Scripts/Player/PlayerCombat.cs`
- Test: `Assets/Editor/MonirathPlayerSetup.cs`

**Interfaces:**
- Produces on `PlayerCombat`:
  - `public event Action OnParrySuccess;` (invoked inside `TryParry()` on success — enemies/VFX/audio can subscribe without modifying `IDamageable.cs`).
  - `[SerializeField] private float attackCooldown = 0.35f;` (blocks instant 3-hit combo spam).

- [ ] **Step 1: Extend `MonirathPlayerSetup.cs` to assert parry event and cooldown**

- Subscribe `bool parried = false; combat.OnParrySuccess += () => parried = true;` before the parry check in case 2 and require `parried`.
- Fire two Left-Clicks on consecutive frames and require stamina only dropped by `attackStaminaCost` (15), not `30`.

- [ ] **Step 2: Implement `OnParrySuccess` and `attackCooldown` in `PlayerCombat.cs`**

- Add `public event Action OnParrySuccess;` and invoke `OnParrySuccess?.Invoke();` inside `TryParry()` after setting `parrySuccessTimer`.
- Add `[SerializeField] private float attackCooldown = 0.35f;` and initialize `lastAttackTime = -999f;` so the very first attack always fires immediately.
- At the top of `OnAttackPerformed`: `if (Time.time - lastAttackTime < attackCooldown) return;`.

- [ ] **Step 3: Commit**

```bash
git add Assets/Scripts/Player/PlayerCombat.cs Assets/Editor/MonirathPlayerSetup.cs
git commit -m "feat: add parry success event and attack cooldown"
```

---

### Task 4: Add Cinemachine third-person mouse camera

**Files:**
- Modify: `Packages/manifest.json` (add `com.unity.cinemachine` via Unity Package Manager)
- Modify: `Packages/packages-lock.json` (updated automatically by Unity)
- Modify: `Assets/Scenes/PlayerTest.unity`

**Interfaces:**
- No custom camera script required — Cinemachine drives `Main Camera` via `CinemachineBrain`, and `PlayerMovement` already derives movement from `Camera.main.transform`.

- [ ] **Step 1: Install Cinemachine in Unity**

In Unity Editor: `Window -> Package Manager -> Unity Registry -> Cinemachine -> Install`.
(Shortcut note: `// shortcut: uses Cinemachine's built-in Orbital Follow + Input Axis Controller instead of a custom camera script`)

- [ ] **Step 2: Configure the third-person rig in `Assets/Scenes/PlayerTest.unity`**

- Keep `Main Camera` tagged `MainCamera` and add component `CinemachineBrain`.
- Create `ThirdPersonCamera` with `CinemachineCamera`, `Tracking Target = Player`.
- Set Body to `CinemachineOrbitalFollow` (distance ~`5`, Y offset ~`1.8`) and Aim to `CinemachineRotationComposer`.
- Add `CinemachineInputAxisController` bound to the existing `Look` action in `InputSystem_Actions.inputactions`.

- [ ] **Step 3: Run `MonirathPlayerSetup.Run` and manually verify mouse orbit in Play Mode**

Run (if Unity CLI is installed):
`Unity -batchmode -projectPath . -executeMethod MonirathPlayerSetup.Run -quit -logFile -`
Expected: Exit code `0`, `PLAYER PLAY MODE REGRESSION FAILURES: 0`. Manually verify mouse moves camera and WASD follows camera direction.

- [ ] **Step 4: Commit**

```bash
git add Packages/manifest.json Packages/packages-lock.json Assets/Scenes/PlayerTest.unity
git commit -m "feat: add Cinemachine third-person mouse camera"
```
