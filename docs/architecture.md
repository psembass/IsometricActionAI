# Architecture

A guided tour of how the code in this repository is organised and why.

For the game itself see [design-doc.md](design-doc.md) (vision, pillars, controls) and [scope.md](scope.md) (what is in and out of the slice).

## 1. Overview

An isometric action game vertical slice: one arena, a sword-wielding player, waves of enemies. It is built with **Unity 6, C# and the new Input System**, targeting **WebGL**. It is a portfolio project built by one developer working with an AI coding assistant, so the process (specs, tests, a decision log) is part of the deliverable as much as the game.

Two rules shape almost every file:

1. **Gameplay rules are plain C# classes with no `MonoBehaviour` dependency.** State machines, movement math and damage rules can be tested without starting Unity's runtime.
2. **`MonoBehaviour`s stay thin.** They only connect the engine (input, transforms, animator, physics) to the plain C# logic. They contain no gameplay decisions.

Everything tunable (speeds, timings, hit points) lives in `ScriptableObject`s or serialized fields, never as magic numbers in logic.

## 2. Architecture at a glance

```mermaid
flowchart TD
    Input["Input System actions<br/>Player/Move, Player/Attack"]

    subgraph Adapters["Thin MonoBehaviour adapters (scene layer)"]
        PC["PlayerCombat"]
        PM["PlayerMovement"]
        PA["PlayerAnimation"]
        HC["HealthComponent"]
    end

    subgraph Logic["Plain C# logic (no Unity objects, unit tested)"]
        CSM["ComboStateMachine"]
        MS["MovementSolver"]
        H["Health"]
    end

    subgraph Config["Tuning data (ScriptableObjects)"]
        CC["ComboConfig → ComboTimings"]
        HCfg["HealthConfig"]
        MSet["MovementSettings"]
    end

    Input --> PC --> CSM
    Input --> PM --> MS
    CC --> PC
    HCfg --> HC --> H
    MSet -.-> PM
    PC -- "AttackStarted / StateChanged / IsBusy / lunge" --> PM
    PC -- "StateChanged" --> PA
    PM -- "CharacterController velocity" --> PA
    PA --> Animator["Animator (Player.controller)"]
    PM --> CharCtrl["CharacterController"]
```

Read it top to bottom: input arrives at an adapter, the adapter feeds a plain C# object, and the result is applied back to the engine (move the character, play an animation). The tuning data flows in from the side.

## 3. The core pattern: logic, adapter, config

Every feature follows the same three-part split:

| Part | What it is | Example (combat) | Example (health) |
|---|---|---|---|
| **Logic** | Plain C# class, no `MonoBehaviour`. Advanced with explicit inputs such as a delta time. | `ComboStateMachine` | `Health` |
| **Adapter** | Thin `MonoBehaviour`. Reads input or scene state, calls the logic, applies the result. | `PlayerCombat` | `HealthComponent` |
| **Config** | `ScriptableObject` holding tunable values, converted to an immutable, engine-free snapshot for the logic. | `ComboConfig` → `ComboTimings` | `HealthConfig` |

Why this split:

- **Testability.** The logic takes a delta time instead of reading `Time.deltaTime`, so a test can run a three-hit combo at 30, 60 or 144 fps in milliseconds.
- **Reviewability.** A reader can judge the rules (the part that matters) without wading through Unity plumbing, and the adapters are short enough to read at a glance.
- **Designer-friendly tuning.** Timings are edited in the Inspector on an asset, so no recompile is needed to retune combat feel.
- **WebGL safety.** The logic uses no threads, files or blocking waits, so it cannot break the WebGL target.

## 4. Module tour

All gameplay code is in `game/Assets/Scripts/`, in one assembly (`Game.Runtime`), split by area into namespaces `Game.Movement` and `Game.Combat`.

### 4.1 Movement (`Game.Movement`)

Purpose: camera-relative ground movement that feels responsive and cannot be exploited (no faster diagonals).

| Script | Role |
|---|---|
| `MovementSolver` | **Logic.** Turns a move input plus the camera yaw into a horizontal velocity and a facing angle. Clamps the input vector (not each axis) so diagonals never exceed max speed, scales speed with partial stick deflection, and turns at a configurable rate. `SnapFacing` sets the facing instantly at the start of an attack. |
| `MovementState` | Small immutable result of one solver step: velocity and yaw. |
| `MovementSettings` | Tunables (max speed, turn rate) and their defaults, shared by the component and the tests. |
| `PlayerMovement` | **Adapter.** Reads `Player/Move`, resolves the camera yaw (with a serialized fallback so it works before a camera exists), calls the solver and applies the result through a `CharacterController` so walls stop the player. Adds gravity. While a combo is active it ignores move input and applies the attack lunge instead. |
| `PlayerAnimation` | **Adapter.** Drives the Animator. Locomotion is a blend tree fed by the real horizontal speed of the `CharacterController`, so pushing into a wall plays idle, not run. It also crossfades into the attack animations when the combo state changes. It contains no gameplay rules. |

### 4.2 Combat (`Game.Combat`): the attack combo

Purpose: a Devil May Cry style three-hit sword combo with chain windows, input buffering, recovery and a forward lunge.

| Script | Role |
|---|---|
| `ComboStateMachine` | **Logic.** The whole attack timeline: phases (Idle, Attack, Recovery) and step (1 to 3), the windows in which a press chains to the next attack (a chain can cut the recovery), a one-press input buffer, restart after the last recovery, `Cancel()` for a future dodge or jump, and an exact per-tick lunge distance. Raises `StateChanged` and `AttackStarted` events. Timing is driven by state-machine time, not animation events, so it is deterministic and testable. |
| `ComboTimings` | Immutable snapshot of every timing. Validates itself (for example, a chain window must fit inside the attack plus its recovery) and returns an error naming the bad field. |
| `AttackStepConfig` | Plain data for one attack: duration, recovery, chain window, lunge. |
| `ComboConfig` | **Config.** The `ScriptableObject` edited in the Inspector. Converts to `ComboTimings`. The asset is `Assets/Data/Combat/PlayerComboConfig.asset`. |
| `PlayerCombat` | **Adapter.** Ticks the state machine with game time, forwards one attack press per button press (holding does not repeat), validates the config and disables itself with a clear error if it is invalid. Runs first in the frame (execution order -50). |

### 4.3 Health and damage (`Game.Combat`)

Purpose: one hit-point model shared by the player, enemies and training dummies.

| Script | Role |
|---|---|
| `Health` | **Logic.** Integer HP, damage, healing, an invulnerability flag (timing is left to the future dodge feature), and `Damaged` and `Died` events. State is updated before events are raised and death is latched, so a listener that deals more damage cannot make `Died` fire twice. |
| `DamageInfo` | Immutable description of one hit: amount, source object and source team. New fields (knockback, direction) can be added as optional constructor parameters without breaking callers. |
| `DamageResult` | What actually happened: damage removed and HP left, raised with `Damaged`. |
| `Team` | `Neutral`, `Player`, `Enemy`. `Neutral` is the default so an unset value is never mistaken for a real side. |
| `HealthConfig` | **Config.** Max HP as a `ScriptableObject`. |
| `HealthComponent` | **Adapter.** Builds `Health` from the config, re-raises its events as C# events and as Inspector-wired `UnityEvent`s, and offers editor-only debug context menu items. |

Status: the health model is built and tested. Nothing deals damage yet; hitboxes arrive with the next combat work (see section 8).

## 5. How the pieces talk to each other

**Frame order.** `PlayerCombat` has execution order -50, so it ticks before everything else. In one frame:

1. `PlayerCombat.Update` ticks the state machine and forwards the attack press.
2. `PlayerMovement.Update` reads `PlayerCombat.IsBusy`. If an attack is active it skips the solver and moves the player only by the lunge distance; otherwise it runs `MovementSolver`. Either way a single `CharacterController.Move` call applies movement and gravity.
3. `PlayerAnimation.LateUpdate` reads the velocity that move produced and sets the animator `Speed` value.

**Events instead of polling.** `PlayerCombat` exposes `AttackStarted` and `StateChanged`. `PlayerMovement` listens to `AttackStarted` to snap the facing to the held direction. `PlayerAnimation` listens to `StateChanged` to crossfade animations. The animator states for attacks have no transitions; the code is the single place that decides what plays.

**Dependency direction.** Movement and animation depend on `PlayerCombat`. `PlayerCombat` knows nothing about them. Adding dodge later means calling `PlayerCombat.Cancel()`; the combo code does not change.

**Performance and WebGL rules** (from AGENTS.md, followed throughout): no `Find*` or `GetComponent` in `Update` (references are cached in `Awake`), the new Input System only, no threads or blocking waits.

## 6. Testing

Two assembly definitions keep tests separate from shipped code:

- `Game.Runtime` (`Assets/Scripts/`): all gameplay code, references the Input System.
- `Game.Tests.EditMode` (`Assets/Tests/EditMode/`): Editor-only, references `Game.Runtime` and the Unity test runners.

The suite has **92 EditMode tests** at the last recorded run (see `docs/ai-log.md`):

| Test file | Covers |
|---|---|
| `MovementSolverTests` | Speed cap, diagonals, stop on release, turn rate, facing snap |
| `ComboStateMachineTests` | Chaining, windows, input buffer, recovery cuts, cancel, lunge |
| `ComboTimingsTests` | Every invalid-configuration rule |
| `ComboConfigTests` | The default `ScriptableObject` values convert to valid timings |
| `HealthTests` | One test per scenario in the health spec |

The `MonoBehaviour` adapters are deliberately not unit tested. They hold no rules, so they are checked by hand in Play mode, with steps recorded for each change.

## 7. Process: how the project is built

- **Spec-first with OpenSpec.** Every feature starts as a change in `openspec/changes/` (proposal, requirements with scenarios, design with decisions, tasks). When a change is done it is archived to `openspec/changes/archive/` and its requirements are merged into the living specs in `openspec/specs/`: `player-movement`, `player-visual`, `player-combat`, `health`.
- **Small, reviewable changes.** One feature or fix per change; the AI proposes the list of files before editing and waits for approval.
- **Decision log.** `docs/ai-log.md` records what the AI did, what had to be corrected and what is still uncertain, for every task.
- **Asset provenance.** Every third-party or AI-generated asset is listed in `docs/assets.md` with source, licence and tool.
- **Scene edits** go through Unity MCP tools rather than hand-edited scene files, each followed by a console check.

## 8. Repository map and what is not built yet

```
docs/              design doc, scope, this file, AI log, asset list
openspec/          specs (current behaviour) and changes (history, archived)
game/Assets/
  Scripts/           Game.Runtime: Movement/, Combat/
  Tests/EditMode/    Game.Tests.EditMode: Movement/, Combat/
  Data/              ScriptableObject tuning assets (Combat/PlayerComboConfig)
  Art/               models, animations, animators, materials, textures
  Prefabs/ Audio/ UI/ Scenes/ Settings/
```

Built so far: camera-relative movement, the textured sword character with animation, the three-hit combo with lunge and buffering, and the health model.

Planned in the scope (not implemented): hitboxes, knockback and hit-stop, a heavy attack, dodge with an invulnerability window, Grunt and Ranged enemies with AI state machines, an Elite enemy, waves and win/lose flow, the HUD, hit VFX and SFX, and the WebGL build. Enemy AI and wave logic are expected to follow the same logic / adapter / config pattern described above.
