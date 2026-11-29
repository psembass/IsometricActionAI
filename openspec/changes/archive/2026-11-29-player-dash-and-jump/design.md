# Design

## Context

What already exists (checked in code, not assumed):

- **Frame order.** `PlayerCombat.Update` (execution order -50) ticks `ComboStateMachine` and forwards `Player/Attack` presses. `PlayerMovement.Update` (0) moves the player through the `CharacterController`, with the attack lunge from `combat.LungeDistanceThisTick`, and applies gravity (`gravity = -25`, `groundedVerticalSpeed = -2`, both serialized). `PlayerHitDetector.LateUpdate` and `PlayerAnimation.LateUpdate` run after it, then `EnemyAttack.LateUpdate` (100) applies enemy damage.
- **Combo.** `ComboStateMachine` has phases Idle, Attack and Recovery and steps 1 to 3 (`ComboTimings.StepCount = 3`). `Cancel()` goes to Idle, drops the buffer and raises `StateChanged`. `GetStep(step)` throws outside 1 to 3. `PressDuringRecovery` treats `step >= StepCount` as "last recovery, any press restarts". `PlayerHitDetector` reads `Timings.GetStep(HitStepThisTick).hit`. `PlayerMovement` snaps facing on `AttackStarted`.
- **Health.** `Health.IsInvulnerable` exists (a plain flag, no timer), and `HealthComponent.IsInvulnerable` forwards it. Nothing sets it today.
- **Animation.** `PlayerAnimation` crossfades with `CrossFadeInFixedTime` on combo `StateChanged`. `Player.controller` states have no transitions and are driven from code. Attack3's recovery keeps `Sword_Regular_C` playing.
- **Death.** `PlayerDeath` cancels the combo and disables `PlayerCombat`, `PlayerHitDetector` and `PlayerMovement`. Disabling `PlayerMovement` also disables the `Player` action map. `docs/architecture.md` lists the resulting mid-air float as a known limit.
- **Clips.** In `retargeted_animations.fbx`, which is sampled at 24 fps (`Sword_Regular_A_Rec`, 22 frames, is 0.917 s): `Dodge_back`, `Dodge_left` and `Dodge_right` (24 frames, 1.0 s), `Sword_Dash_RM` (38 frames, 1.58 s), `Jump_Start` (40 frames, 1.67 s), `Jump_air` (74 frames, 3.08 s) and `Jump_Land` (38 frames, 1.58 s). All are non-looping, with `keepOriginalPositionY: 1` and `keepOriginalPositionXZ: 0`. `Shield_dash.fbx` is a separate, untracked file imported as Generic (`animationType: 2`) with default clip settings. Its rig compatibility and length are not known yet.
- **Input.** `Player/Jump` exists on Space and gamepad South and is unused. `Sprint` (Left Shift) and `Crouch` (C, gamepad East) exist and are unused. There is no Dash action.

The clip lengths are much longer than the gameplay timings that keep the game snappy (0.3 s dash, about 0.31 s rise). This drives D6.

## Goals / Non-Goals

**Goals:**
- All dash and jump rules live in plain C# (`Game.Movement`) that EditMode tests drive frame by frame, the same way `ComboStateMachine` is tested.
- The dash attack reuses the combo's existing lunge, hit window, swing id, facing snap, cancel and death handling, rather than copying them.
- The dependency direction stays as it is: Movement depends on Combat, and Combat knows nothing about Movement.

**Non-Goals:**
- A general player action or ability framework.
- Root-motion-driven movement. Code drives all motion, as it does for the lunge.
- Slopes, ledges and falling without a jump. The arena is flat.

## Decisions

### D1: `MobilityStateMachine`, one plain C# machine for dash and jump
The machine has the phases `None`, `Dash`, `DashRecovery`, `Rising`, `Falling` and `Landing`. One machine makes the mutual-exclusion rules (no jump mid-dash, no dash airborne) local and testable.
- API: `Tick(float dt, bool grounded, float verticalVelocity)`, `TryDash(Vector2 input, float cameraYaw, float facingYaw)`, `TryJump(bool grounded)`, `EndForAction()` (cuts a recovery or landing), `EndForDashAttack()`, and `Stop()` (death).
- Outputs: `Phase`, `DashKind`, `DashDisplacementThisTick` (a world vector), `LaunchSpeedThisTick` (vertical m/s on the takeoff tick, 0 otherwise), `IsInvulnerable`, `CooldownRemaining`, and a `PhaseChanged(from, to)` event.
- The dash displacement is computed per tick as `distance × (min(t1, dur) − min(t0, dur)) / dur`. This is the same exact-sum approach as the combo lunge, so the total is exact for any frame rate.
- `Rising` changes to `Falling` when the reported vertical velocity is 0 or below. `Falling` changes to `Landing` when it is grounded. The machine never checks grounded while `Rising`. Takeoff is when `CharacterController.isGrounded` can still read true from the last frame.
- The launch speed is `sqrt(2 × |gravity| × height)`. Gravity is passed into the settings from `PlayerMovement`, so there is a single source of truth.
- The cooldown starts when the `Dash` phase ends, by timeout, `EndForDashAttack()` or `Stop()`.

*Alternatives:* separate dash and jump machines, which need a third object to coordinate them. Extending `MovementSolver`, which would mix the stateful timeline into a stateless solver.

### D2: `DashDirection.Classify`, a pure function for the dash kind
`Classify(Vector3 dashDir, float facingYaw)` uses the signed angle on the XZ plane. Below 45° is Forward, above 135° is Back, otherwise Left or Right by the sign, with 45° and 135° counting as sides. No input gives `−forward` and Back. This function holds the boundary rule, so it gets its own tests.

### D3: The dash attack is combo step 4, entered from outside
`ComboTimings` gains `DashAttack` (an `AttackStepConfig`) and `const int DashAttackStep = 4`. `GetStep(4)` returns it. `StepCount` stays 3, so the chain and restart logic does not change. A new `ComboStateMachine.StartDashAttack()` enters Attack step 4 from any phase in the same update and raises `AttackStarted(4)`.

`PressAttack` and `PressDuringRecovery` handle step 4 explicitly, before the `step >= StepCount` restart branch (user decision, after play-testing: the recovery is long, so it can be cut). A press during the attack phase is ignored and not remembered (user decision: only the recovery may be cut). A press during the recovery starts Attack1 at once. Neither can chain to Attack2 or Attack3 from the dash attack itself. `Validate()` checks step 4 with every rule except the chain-window ones. `ComboConfig` gets a serialized `dashAttack` with defaults: 0.3 s duration, 0.8 s recovery, 1.5 m lunge over 0.2 s (only used without a dash), hit window 0.15 s to 0.30 s, 20 damage, and a hitbox to be tuned.

**The dash attack continues the dash (user decision).** When a Forward dash becomes the dash attack, the machine reports the dash's remaining distance and remaining time (`DashRemainingDistance`, `DashRemainingSeconds`, set by `EndForDashAttack()`), and `StartDashAttack(distance, seconds)` uses them as the lunge in place of the configured one. The player therefore covers the full dash distance from the dash start, at the dash's speed, whenever the press comes. The configured lunge applies only when the dash attack is started without a dash (tests). The carried lunge only runs during the attack phase, so the dash attack's duration must be at least the dash duration for the distance to be exact: the defaults are now duration 0.3 s (the hit window 0.15 to 0.30 s still fits) and recovery 0.8 s, which keeps duration plus recovery at 1.1 s for the clip fit.

This reuses the lunge, hit window, `SwingId`, `PlayerHitDetector`, facing snap, `Cancel()` and the death path without new code. `PlayerHitDetector`'s gizmo loop is extended to step 4.

*Alternative:* a separate dash-attack timeline in the mobility machine. That duplicates the hit-window and lunge logic and needs a second path into `PlayerHitDetector`.

### D4: `PlayerMobility`, an adapter at execution order -60 that arbitrates presses
`PlayerMobility` (MonoBehaviour, `Game.Movement`) runs before `PlayerCombat`. It resolves `Player/Dash`, `Player/Jump`, `Player/Attack` and `Player/Move` once in `Awake`. Each frame it does the following:
1. It ticks the machine with `controller.isGrounded` and `movement.VerticalVelocity` from the last frame.
2. On a Dash press: if `TryDash` succeeds, it calls `combat.Cancel()` first and then starts the dash, so the dash's crossfade is the last one this frame.
3. On a Jump press: if `TryJump` succeeds, it calls `combat.Cancel()` the same way.
4. On an Attack press: during a Forward `Dash` it calls `EndForDashAttack()` and then `combat.StartDashAttack()`. During `DashRecovery` or `Landing` it calls `EndForAction()`, and `PlayerCombat` then sees the press as a normal Attack1 from Idle.
5. It sets `HealthComponent.IsInvulnerable` from the machine. It writes this only on change, and it clears the flag in `OnDisable`.

`PlayerCombat` gains one hook: `SetAttackGate(IAttackGate gate)`, where `IAttackGate` lives in `Game.Combat` and has the single member `bool BlocksAttackPress`. `PlayerMobility` registers itself in `Awake`. The gate blocks during any `Dash` movement (side and back dodges, and a forward dash that was not turned into a dash attack this frame) and while `Rising` or `Falling`. Combat still knows nothing about Movement.

Reading `Player/Attack` in two components is safe, because `WasPressedThisFrame` is a pure query. A missing or invalid `MobilityConfig` logs one error and disables `PlayerMobility`, and moving and attacking keep working (spec: missing configuration).

*Alternative:* letting `PlayerCombat` own dash and jump. That breaks the documented dependency direction and grows a class that is already 388 lines.

### D5: `PlayerMovement` integration and exact vertical integration
`PlayerMovement` gets an optional `PlayerMobility` reference and reads its phase:
- `Dash`: the displacement is `DashDisplacementThisTick`. There is no solver step and no turning.
- `DashRecovery` and `Landing`: no horizontal move and no turning.
- `Rising` and `Falling`: the normal solver step. On a tick with `LaunchSpeedThisTick > 0`, it sets `_verticalVelocity` to that speed before gravity.

The vertical step moves to a pure helper, `VerticalMotion.Step(v, g, dt)`. It returns the midpoint displacement `(v + (v + g·dt)) / 2 · dt` and the new velocity. The current code adds gravity first and then moves by the new velocity, which loses about `v0·dt/2`: roughly 6 cm at 60 fps for a 1.2 m jump. That breaks the spec's 0.05 m tolerance. The midpoint form is exact under constant gravity. Grounded behaviour does not change, because the grounded clamp to -2 is kept. `PlayerMovement` exposes `VerticalVelocity` and `Gravity` as read-only properties.

### D6: Animation, with states fitted to gameplay durations
New `Player.controller` states have no transitions and are entered by `CrossFadeInFixedTime`, as today: `Dash_Forward` (`Shield_dash`), `Dodge_Back`, `Dodge_Left`, `Dodge_Right`, `DashAttack` (`Sword_Dash_RM`, covering both the attack and its recovery, like Attack3), `Jump_Rising`, `Jump_Falling` and `Jump_Landing`.

A float parameter `ActionSpeed` drives each new state's speed multiplier. `PlayerAnimation` sets it on entry:
- dash states: clip length / (dash duration + recovery);
- `DashAttack`: clip length / (duration + recovery);
- `Jump_Rising`: clip length / the computed rise time;
- `Jump_Falling`: 1. The clip is longer than any fall and does not loop, so a long fall holds its last frame;
- `Jump_Landing`: clip length / landing duration.

Clip lengths come from serialized `AnimationClip` references on `PlayerAnimation`, read once in `Awake`. If fitting gives an unreadable speed, for example `Jump_Land` squeezed into 0.1 s, the clip's import range is trimmed (`firstFrame`/`lastFrame`) through the MCP or ModelImporter tools. This is a tuning step in the tasks and does not change the rules.

`PlayerAnimation` subscribes to `mobility.PhaseChanged`. Entering `None` crossfades to Locomotion with the exit crossfade. Since `PlayerMobility` always ends its own phase before it calls into combat (D4), the Animator's "last crossfade in a frame wins" gives the right clip when an action cuts a recovery.

Root motion stays off on the Animator. If `Sword_Dash_RM` or `Shield_dash` visibly moves the hips away from the object, the clip's root XZ is baked into the pose in its import settings.

### D7: Death keeps gravity
`PlayerDeath` no longer disables `PlayerMovement`. It calls a new `PlayerMovement.EnterDeadMode()`, which disables the `Player` action map (the same lock as before), zeroes the horizontal motion, and from then on applies only the vertical step. It also calls `PlayerMobility.Stop()` and disables `PlayerMobility`. This clears invulnerability and ends any dash or jump in that frame. A ground death behaves exactly as before, and an airborne death falls and rests (spec: Death in the air).

### D8: Configuration
`MobilityConfig` (ScriptableObject, `Game.Movement`) converts to an immutable `MobilityTimings` with `Validate()`, which returns an error naming the field, as `ComboTimings` does. Its asset is `Assets/Data/Movement/PlayerMobilityConfig.asset`.

The fields and their defaults:
- Dash: distance 4 m, duration 0.3 s, recovery 0.15 s, invulnerability 0 s to 0.25 s, cooldown 0.4 s, dash crossfade 0.05 s.
- Jump: height 1.2 m, landing 0.1 s, jump crossfade 0.05 s, land crossfade 0.05 s.

The defaults are starting points for play-testing, not fixed rules.

### D9: Input
In `InputSystem_Actions.inputactions`, add a `Player/Dash` Button action bound to `<Keyboard>/leftShift` (Keyboard&Mouse) and `<Gamepad>/buttonEast` (Gamepad), and remove the `<Gamepad>/buttonEast` binding from `Crouch`. `Sprint` keeps Left Shift. It is unused, and two actions on one key do not conflict in the Input System. As in the player-death change, the edit goes through the MCP tools and is followed by a console check.

### D10: Tests (EditMode)
- `DashDirectionTests`: forward, back, left and right; the 45° and 135° boundaries; no input; camera yaw.
- `MobilityStateMachineTests`: distance sums exactly over uneven ticks; the dash direction is fixed; recovery length; facing is not touched; the invulnerability window opens and closes on time and closes on `EndForDashAttack`/`Stop`; the cooldown blocks and then allows; holding does not repeat (by API: one call, one dash); dash is refused when airborne; jump is refused mid-dash; jump is refused when not grounded; the launch speed matches the height; Rising→Falling→Landing→None; zero landing; `EndForAction` cuts the recovery and the landing; pause (dt 0) changes nothing.
- `MobilityTimingsTests`: defaults are valid; each invalid field is named.
- `ComboStateMachineDashAttackTests`: `StartDashAttack` from Idle and from mid-attack; presses during step 4 and its recovery do nothing; it returns to Idle and the next press gives Attack1; its hit window and lunge follow its own timeline; `Cancel` ends it.
- `ComboTimingsTests` additions: dash attack validation, and the unused chain window is accepted.
- `VerticalMotionTests`: the apex height is within 0.05 m at 30, 60 and 144 fps; grounded velocity is unchanged.
- Existing tests are not expected to change. No test calls `GetStep(4)` or relies on the `PlayerMovement` integration order.

## Risks / Trade-offs

- [`Shield_dash.fbx` may not share the character's rig, or may contain a shield pose that does not fit a sword] → Import it as Generic with the avatar copied from `Character_retargeted_textured_sword`, and check it in Play mode. If it is not compatible, stop and ask the user rather than substitute a clip.
- [Fitting 1 to 1.7 s clips into 0.3 s windows can look rushed] → Trimming the import range is a planned tuning step (D6). The gameplay timings stay authoritative because they are the snappy-feel pillar.
- [One frame of latency in the grounded and vertical-velocity values `PlayerMobility` reads] → This delays the Landing start by at most one frame. It is acceptable and documented.
- [Left Shift on both Sprint and Dash] → Sprint has no reader. Remove it when sprint is designed.
- [Invulnerability set by one component only] → `PlayerMobility` writes the flag only on change and clears it on disable. A future second source, such as a hit-stun, would need a counter. This is noted in the architecture doc.
- [Timing changes to `PlayerMovement` and `PlayerDeath`] → The ground behaviour is unchanged, and the manual checks in tasks re-run the death and combo scenarios.

## Open Questions

- The source and license of `Shield_dash.fbx` for `docs/assets.md`. The user supplies these. They do not affect the design.
- The final dash attack hitbox and hit window. They are tuned against the blade in Play mode, as the hit-detection spec requires for the other attacks.
