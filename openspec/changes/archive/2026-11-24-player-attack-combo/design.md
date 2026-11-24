# Design

## Context

See `proposal.md` for the motivation and `specs/` for the required behavior.

**Clips** (from `Assets/Art/Animations/retargeted_animations.fbx`, measured via MCP, all at 24 fps, none looping, no animation events):

| Clip | Length | Root/pelvis travel |
|---|---|---|
| `Sword_Regular_A` | 0.375 s (imported as 0.417 s, trimmed, see below) | none |
| `Sword_Regular_A_Rec` | 0.917 s | none |
| `Sword_Regular_B` | 0.458 s (imported as 0.542 s, trimmed, see below) | none |
| `Sword_Regular_B_Rec` | 0.958 s | none |
| `Sword_Regular_C` | 1.667 s | none (includes its own recovery, no `_Rec` clip) |
| `Sword_Regular_Combo` | 2.958 s | none (unused here) |

**Trimmed clips (found in Play mode).** The last frame of `Sword_Regular_A` and `Sword_Regular_B` is a loop-closing frame: the pose jumps back to the clip's start (steps of 0.36 and 0.87 against about 0.1 to 0.3 between normal frames, measured as RMS bone-position distance in model space). Playing it made the sword flick back at the end of Attack1, and made Attack2's recovery look like Attack2 starting again. `retargeted_animations.fbx` now sets `lastFrame` to 9 for `Sword_Regular_A` and 11 for `Sword_Regular_B`, which are the last frames that lead into their `_Rec` clips (pose distance 0.10 and 0.04). The other clips are unchanged. `Sword_Regular_C` was not checked.

Because every attack clip is in place, root motion would not move the player at all. All attack movement is code-driven.

**Animator.** `Player.controller` has one layer containing one state, `Locomotion`, a blend tree driven by the `Speed` float. The `Animator` sits on `CharacterModel/Null/Skinned_Mesh_0`, with root motion off.

**Code.**
- `PlayerMovement.Update` reads `Player/Move`, steps the plain C# `MovementSolver`, applies gravity, makes one `CharacterController.Move` call, and sets the rotation from the solver's yaw.
- `PlayerAnimation.LateUpdate` writes `Speed` from `CharacterController.velocity`.
- Input comes from `inputActions` or, when that is empty, the project-wide `InputSystem.actions`.

**Input.** `Player/Attack` (Button, no interactions) already exists, bound to `<Mouse>/leftButton` (Keyboard&Mouse) and `<Gamepad>/buttonWest` (Gamepad). It is also bound to touch, joystick and XR, which this change leaves alone.

**Decisions made with the user:**
- Movement is locked during attacks and recoveries, with a code-driven lunge per attack. No root motion.
- Facing snaps once at the start of each attack.
- The timeline is driven by state-machine timing, not animation events.
- Chaining skips recoveries, and a recovery plays only after the last attack performed.
- Dodge and jump may cancel at any time.

## Goals / Non-Goals

**Goals:**
- Every combo rule lives in one plain C# class that EditMode tests drive with an explicit delta time.
- Exactly one script writes to the Animator (`PlayerAnimation`), and one makes the single `CharacterController.Move` call per frame (`PlayerMovement`).
- Behavior is frame-rate independent: transitions happen at the configured times, not at the next frame after them.

**Non-Goals:**
- Hit timing and active frames, which come with the hitbox change.
- Implementing dodge or jump. Only `Cancel()` exists for them.
- Blocking attacks while the player is dead. Health does not touch movement yet either, so a later change handles both together.
- An upper-body Animator mask or attacking while moving.
- Using `Sword_Regular_Combo`.

## Decisions

### State model: `ComboPhase` plus step, not seven enum values
`ComboStateMachine` (namespace `Game.Combat`, no `UnityEngine` dependency beyond math types) holds:
- `ComboPhase { Idle, Attack, Recovery }`
- `Step` (1–3)
- `Elapsed`, the time spent in the current state

The user's list (Idle, Attack1, Recovery, Attack2, Recovery, Attack3, Recovery) maps onto `(phase, step)` pairs, so Recovery after step 2 is `(Recovery, 2)`. Per-step data is looked up by index, which avoids three copies of the same transition code.

Public surface:
- `Tick(float dt)`
- `PressAttack()`
- `Cancel()`
- `State` (a readonly struct holding phase and step)
- `IsBusy` (phase ≠ Idle)
- `LungeDistanceThisTick`
- `event StateChanged(ComboState from, ComboState to)`
- `event AttackStarted(int step)`

Rejected alternative: a class per state (the State pattern). That means more files for three nearly identical attack states, and it hides the timeline that the tests need to read.

### Timeline rules
These implement `specs/player-combat`:

- **Presses.** `PressAttack()` records the press at the current time on the attack's own timeline, `T`. `T` is `Elapsed` in `(Attack, n)` and `duration + Elapsed` in `(Recovery, n)`, so the chain window (`[windowStart, windowEnd]`, up to `duration + recoveryDuration`) continues across the attack-to-recovery boundary.
  - In `(Attack|Recovery, 1|2)` with `T` inside the window: chain immediately to the next step. A running recovery is cut.
  - Before the window, if `windowStart − T ≤ buffer`: store it as a buffered press. Otherwise drop it (too early).
  - After the window closed, in `(Recovery, 1|2)` only: if `recoveryDuration − Elapsed ≤ buffer`, store it (restart at the recovery end). Otherwise drop it.
  - In `(Attack, 3)`: drop it.
  - In `(Recovery, 3)`: start `(Attack, 1)` at once.
  - In `Idle`: start `(Attack, 1)`.
  - There is one buffered press at most. A second press while one is stored is ignored.
- **`Tick(dt)`** advances `Elapsed` and resolves every boundary crossed in that `dt`, in order. The overshoot is carried into the new state, so a 0.1 s frame across a window opening at 0.20 s starts Attack2 with the leftover time already elapsed.
  - At a window start with a buffered press: chain. The window start may fall in the attack or, when it is later than the attack duration, in the recovery.
  - At the attack end: enter recovery. A buffered press that never reached a window cannot exist, because the buffer reaches no earlier than the window start.
  - At the recovery end: go to Idle. If a press is buffered (the restart case), start `(Attack, 1)` in the same tick.
- **`Cancel()`** sets Idle, clears the buffer, resets the step, and raises `StateChanged`. It does nothing in Idle.
- **`dt ≤ 0`** is a no-op, so a paused game freezes the combo (pause scenario).
- **Lunge.** `LungeDistanceThisTick` is the overlap of `[Elapsed_before, Elapsed_after]` with `[0, lungeDuration]` times `distance / duration`, summed across any transitions in the tick. The total distance is therefore exact at any frame rate, so the lunge scenario holds without frame-size tolerance.

Order within a frame: `Tick(dt)` first, then `PressAttack()` if the action was pressed this frame. A press is timed against the state as it stands at the end of the frame.

### Configuration: `ComboConfig` ScriptableObject → immutable `ComboTimings`
`ComboConfig : ScriptableObject` (`[CreateAssetMenu(menuName = "Game/Combo Config")]`, `Game.Combat`) serializes:
- `attack1`, `attack2` and `attack3`, each an `AttackStepConfig` struct with `duration`, `chainWindowStart`, `chainWindowEnd`, `recoveryDuration`, `lungeDistance` and `lungeDuration`. Attack3's window fields are unused, and their tooltips say so.
- `inputBufferSeconds`
- `attackCrossfadeSeconds`, `recoveryCrossfadeSeconds` and `exitCrossfadeSeconds`

`ToTimings()` builds a plain `ComboTimings`. `ComboTimings.Validate()` returns null or an error that names the field. The state machine only ever sees `ComboTimings`, so tests construct timings directly without assets. The asset is `Assets/Data/Combat/PlayerComboConfig.asset`.

Default values (placeholders, tuned in Play mode):

| | duration | window | recovery | lunge |
|---|---|---|---|---|
| Attack1 | 0.375 | 0.20–0.90 | 0.917 | 0.3 m / 0.10 s |
| Attack2 | 0.458 | 0.25–1.00 | 0.958 | 0.3 m / 0.10 s |

The window is measured from the start of the attack and may end up to `duration + recoveryDuration` (1.292 s and 1.416 s here), so a press in the first part of the recovery chains and cuts it. Validation rejects a window that ends later than that.
| Attack3 | 0.75 | — | 0.917 | 0.5 m / 0.15 s |

The other defaults are a buffer of 0.25 s and crossfades of 0.05 s (attack), 0.1 s (recovery) and 0.15 s (exit). Durations equal the clip lengths, except that Attack3 splits `Sword_Regular_C` at 0.75 s, so 0.75 + 0.917 = 1.667.

Rejected alternative: passing the SO straight to the machine. Tests would have to create assets and use reflection to set private fields.

### `PlayerCombat`: thin MonoBehaviour adapter
`[DefaultExecutionOrder(-50)]` makes it run before `PlayerMovement` and `PlayerAnimation` in the same frame. It:
- holds `[SerializeField] ComboConfig config` and an optional `InputActionAsset`;
- resolves `Player/Attack` once in `Awake`, using the same fallback to `InputSystem.actions` as `PlayerMovement`;
- validates the timings in `Awake`. A missing or invalid config logs an error with the object as context and disables the component;
- in `Update`, calls `Tick(Time.deltaTime)` and then `PressAttack()` if `WasPressedThisFrame()`. `WasPressedThisFrame` fires once per press, which satisfies "holding does not repeat";
- re-exposes `IsBusy`, `LungeDistanceThisTick`, `StateChanged`, `AttackStarted` and `Cancel()`;
- has a `[ContextMenu("Cancel Combo")]` so cancel can be checked in Play mode before dodge exists.

### `PlayerMovement` integration: yield to combat, keep the single `Move`
`PlayerMovement` gets an optional `[SerializeField] PlayerCombat combat`, cached from `GetComponent` in `Awake` when the field is empty. With no combat component, movement behaves exactly as before.
- **`OnEnable` / `OnDisable`:** subscribe to `combat.AttackStarted` (and unsubscribe). The handler reads the move input, calls the new `MovementSolver.SnapFacing(input, cameraYaw)` (sets yaw to the input direction when input exceeds `InputEpsilon`, otherwise keeps it), and applies the rotation at once.
- **`Update` while `combat.IsBusy`:** skip `solver.Step`. Horizontal displacement is `transform.forward * combat.LungeDistanceThisTick`, plus gravity as usual, in the one `Move` call. Facing is untouched, so it stays at the snapped yaw.
- **When not busy:** the existing path runs unchanged. Because the solver's yaw was updated by the snap, turning after the combo starts from the last attack's facing (spec scenario "Facing after the combo").

Rejected alternatives:
- `PlayerCombat` calling `CharacterController.Move` itself: two writers per frame and order-dependent grounding.
- Disabling `PlayerMovement` during attacks: that loses gravity, and `OnDisable` turns off the whole `Player` action map, which would also kill the Attack action.

### `PlayerAnimation` drives the Animator from `StateChanged`
`PlayerAnimation` gets an optional `[SerializeField] PlayerCombat combat` (cached in `Awake` when empty) and subscribes to `StateChanged`. On each change it calls `animator.CrossFadeInFixedTime(stateHash, fade, 0, 0f)`, using a cached hash for the target state:

| Combo state | Animator state | Fade |
|---|---|---|
| (Attack, 1) | `Attack1` (`Sword_Regular_A`) | attack |
| (Recovery, 1) | `Attack1_Recovery` (`Sword_Regular_A_Rec`) | recovery |
| (Attack, 2) | `Attack2` (`Sword_Regular_B`) | attack |
| (Recovery, 2) | `Attack2_Recovery` (`Sword_Regular_B_Rec`) | recovery |
| (Attack, 3) | `Attack3` (`Sword_Regular_C`) | attack |
| (Recovery, 3) | *no call*, so C keeps playing | — |
| Idle | `Locomotion` | exit |

The time offset of 0 restarts a state even when it is re-entered, as with Attack1 right after a buffered restart. The `Speed` write in `LateUpdate` is unchanged and harmless while attacking.

The new Animator states have no transitions and no new parameters, so code is the single source of truth. The states are added with the `AnimatorController` API through MCP `script-execute`, never by editing YAML, and each edit is followed by a console check.

Rejected alternatives:
- Trigger parameters plus Animator transitions: the timeline would be duplicated in two places and could drift.
- Animation events: rejected by the user, the clips have none, and they are untestable in EditMode.

### Cancel is a hook only
Nothing in this change calls `Cancel()` except tests and the context menu. Dodge and jump will call `PlayerCombat.Cancel()` before starting their own state. This follows the user's rule that dodge and jump can cancel an attack animation at any time. Move input never cancels.

## Risks / Trade-offs

- **[Config duration ≠ clip length]** If a designer shortens Attack1's duration, the clip is cut off by the crossfade. If they lengthen it, the clip freezes on its last frame. → Defaults equal the clip lengths. `ComboConfig.OnValidate` stays simple. Note it in tooltips.
- **[Attack3 split at 0.75 s is a guess]** The swing may visibly end earlier or later. → Scrub `Sword_Regular_C` in the Animation preview and tune `attack3.duration` and `recoveryDuration` together so their sum stays 1.667.
- **[Foot slide during the lunge]** The clips are in place, so a 0.3 m lunge slides the feet. → Keep lunges short. The distance is tunable and can be 0.
- **[Input action map shared with movement]** `PlayerMovement.OnDisable` disables the whole `Player` map. → `PlayerCombat` enables the map in its own `OnEnable` too, so the map stays enabled while either component is active.
- **[Execution order coupling]** Correctness depends on `PlayerCombat` running before `PlayerMovement`. → Make it explicit with `DefaultExecutionOrder`, and document it on both classes.
- **[Mouse click also bound to UI `Click`]** Attacks may fire through future UI. → Not relevant until there is UI. Note it for the HUD change.

## Migration Plan

The change is additive. With no `PlayerCombat` component on the player, `PlayerMovement` and `PlayerAnimation` behave exactly as now. To roll back, remove the component, or revert the commit and the controller asset with git.

## Open Questions

- Final values for the chain windows, the buffer, the lunges and the Attack3 split. These are tuning only, so the defaults above unblock implementation.
