# Design

## Context

See `proposal.md` - Why. Current state that shapes this design:

- No gameplay code exists. `game/Assets` contains Unity's tutorial scripts only, so there is no `Game.*` assembly, folder convention, or test project in use yet.
- `game/Assets/InputSystem_Actions.inputactions` already defines a `Player` action map with `Move` (`Vector2`) bound to gamepad left stick, WASD/arrow `Dpad` composite, and XR/joystick sticks. Nothing needs to be authored there.
- The isometric camera does not exist yet (M2 covers it, `docs/design-doc.md` section 12 leaves the angle open). Movement therefore cannot depend on a camera component being present.
- Constraints from `AGENTS.md` and `docs/design-doc.md` section 9: gameplay logic in plain C# with no `MonoBehaviour` dependency and EditMode coverage, tunables in serialized fields or ScriptableObjects, Input System only, WebGL-safe, no new packages.

## Goals / Non-Goals

**Goals**

- Movement behavior testable without a scene, a camera, or a device.
- Same result from keyboard and stick, so the later gamepad pass (Should item) needs no gameplay changes.
- A single tuning surface for speed and turn rate that survives the camera and arena arriving later.

**Non-Goals**

- The isometric camera itself, arena geometry, and any collision design beyond what already ships in `CharacterController`.
- Locomotion state switching (attack-locked, dodge-dash, stagger). Combat and dodge will own that; this design only guarantees the solver is callable per frame with an explicit input vector.
- Root-motion animation, footstep/IK, or slope handling.

## Decisions

### D1: Plain-C# solver, thin `MonoBehaviour` adapter

A plain class `Game.Movement.MovementSolver` turns `(input Vector2, cameraYawRadians, deltaTime)` into a `MovementState { Vector3 velocity; float yawDegrees; }`. A `PlayerMovement : MonoBehaviour` reads the `Move` action, resolves the camera yaw, calls the solver once per `Update`, and applies the result. All clamping, stop, and turn-rate arithmetic lives in the solver.

- **Alternative: logic in the MonoBehaviour.** Fewer files, but untestable without play mode, and it contradicts the `AGENTS.md` rule that stateful gameplay logic stays outside `MonoBehaviour`.
- **Alternative: a movement `ScriptableObject` with an `Evaluate()`.** Serializing logic in an asset makes diffs and tests awkward; keep data in fields, logic in a class.

### D2: Apply motion through `CharacterController`

`PlayerMovement` calls `CharacterController.Move(velocity * deltaTime)`. The solver still decides the velocity, so "stop immediately" and the speed cap are unaffected by collision resolution.

- **Alternative: `transform.position += ...`.** Simplest and fully deterministic, but walks through greybox walls the moment the arena exists, and has to be rewritten then.
- **Alternative: `Rigidbody.MovePosition` / forces.** Forces cannot stop in one update without damping hacks, which contradicts the instant-stop requirement; `MovePosition` on a dynamic body also fights physics contacts.
- Trade-off accepted: `CharacterController` wants gravity handled explicitly. A single constant downward term keeps the character grounded; it is not a movement requirement and stays out of the solver.

### D3: Camera yaw is injected, with a fallback

`PlayerMovement` caches a serialized `Transform cameraTransform` in `Awake` (no `Find`/`GetComponent` in `Update`) and passes `cameraTransform.eulerAngles.y` to the solver each frame. If the reference is unset, it uses a serialized `fallbackYawDegrees` (default 0).

- **Alternative: block this change until the camera exists.** Rejected: it makes M2 serial for no gain, and the spec's "rotated by the camera yaw" needs only a number.
- **Alternative: `Camera.main`.** Implicit dependency, and a `Find`-style lookup on every access.

### D4: Input comes from the existing `Player/Move` action, clamped in the solver

`PlayerMovement` enables the `Player` map in `OnEnable`, disables it in `OnDisable`, and reads `ReadValue<Vector2>()` once per update. Magnitude clamping to 1 happens in the solver, not through the action's composite processing mode, so a keyboard diagonal and a stick pushed into a corner are clamped identically.

- **Alternative: rely on Input System normalization on the composite.** It applies to the keyboard composite only; the stick needs separate handling, which splits the rule across two places and makes the diagonal scenario harder to test.
- Dead zones and smoothing filters stay at the action asset's defaults. The spec's "stops immediately" is about input reaching zero, not about processing filters.

### D5: Turn rate is a constant angular velocity, not a fixed duration

The solver rotates toward `atan2(inputWorldX, inputWorldZ)` using shortest-arc, constant-rate movement at `turnDegreesPerSecond` (default 1800). A 180 degree reversal is the worst case and lands exactly at 0.1 s; a 90 degree turn at 0.05 s.

- **Alternative: fixed 0.1 s slerp for every turn.** Every correction feels equally slow, and small stick adjustments look mushy. Rejected by the spec.
- **Alternative: `Mathf.SmoothDampAngle`.** Exponential ease means the 0.1 s bound is only approached asymptotically and cannot be asserted in a test.

### D6: Facing is held while idle

When input magnitude is at or below `1e-4`, the solver returns the previous yaw unchanged and a zero velocity. This keeps the "no input" and "opposite keys" scenarios from snapping the character to a default orientation.

### D7: Tunables are serialized fields on `PlayerMovement`

`maxSpeed` (6), `turnDegreesPerSecond` (1800), `fallbackYawDegrees` (0), and `gravity` are serialized fields, passed into the solver as a settings struct. A `MovementConfig` ScriptableObject is the natural upgrade once a second character (or per-weapon speeds) needs the same values; it is not needed yet.

## Risks / Trade-offs

- **[Frame-rate sensitivity]** "Stops in the same update" and "within 0.1 s" are simulator-time claims; at 20 FPS the stop is a 50 ms step. → Tests drive the solver with a fixed step (1/60 s) and assert against simulated time, not wall clock. The component does no per-frame smoothing that could mask drift.
- **[`CharacterController` step offsets]** Sliding along walls can push the character sideways at a speed the solver never produced. → Documented as collision response, not movement; the speed-cap scenarios are verified on unobstructed ground, and a separate arena change owns wall tuning.
- **[Silent no-input bug]** If the action map is not enabled, everything passes except the character never moves and no error appears. → `OnEnable`/`OnDisable` pair plus an explicit editor verification step.
- **[Camera-less fallback]** With no camera wired, the requirement holds only for the fallback yaw, so "forward = top of screen" is unproven until the camera exists. → The manual check runs once at yaw 0 and once at yaw 90 to prove the mapping, then again when the real camera lands.

## Migration Plan

Nothing is deployed or persisted, and no existing code depends on this.

1. Add `game/Assets/Scripts/Movement/` (solver + component) and the EditMode tests.
2. Add the component to a player object in `SampleScene` by hand in the editor.
3. Rollback is deleting the folder and the component; there is no data migration.

## Open Questions

- Does the player need to collide with arena walls in this change, or is unobstructed movement acceptable until the arena lands? D2 assumes collision matters soon and uses `CharacterController`, so the answer does not change the code, only when it is exercised.
- Attack-locked and dodge-locked movement: the combat and dodge changes will suppress input rather than change the solver, so the solver API here should stay input-vector-in, state-out.
