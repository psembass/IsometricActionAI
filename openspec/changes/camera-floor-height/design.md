# Design

## Context

- `CameraFollow.Start` stores `_groundY = player.position.y` and the camera's distance along its forward axis. `Apply` then places the camera at `(centre.x, _groundY, centre.y) - forward * distance` every frame.
- `CameraFollowSolver` works purely on the ground plane (x, z), through `ScreenPlane`. It never sees a height.
- The player moves with a `CharacterController`. `PlayerMovement` presses it down at `groundedVerticalSpeed` (-2 m/s) while grounded. `PlayerMobility` already reads `isGrounded` for jumps.
- Running down a 27° staircase at 6 m/s needs about 3 m/s of descent, more than that press-down. So `isGrounded` can flicker on the way down. That is a movement concern, recorded for `dungeon-scene` task 3.5; the camera has to tolerate it.

## Goals / Non-Goals

**Goals:**
- The view height follows the floor the player stands on, smoothly, with jumps ignored.
- The rule is plain C# with EditMode tests. `CameraFollow` stays a thin driver.
- No behaviour change on flat levels.

**Non-Goals:**
- Changing the solver's dead zone, look-ahead or hard-limit maths, or making them height-aware.
- Raycasting for the floor under an airborne player.
- Changing player movement (stair descent, grounding).

## Decisions

### 1. Floor height comes from the grounded state, not a raycast
A new plain C# `FloorHeightTracker` takes the player's height and grounded flag each update:
- While grounded, the target is the player's height.
- While airborne, the target holds its last grounded value.

The view height follows the target with the same critically damped spring as the solver, using the floor height smoothing time, so it never passes the target.
- `Reset(height)` snaps both values for the scene start.
- A non-positive `dt` holds still, which covers the paused game.
- *Alternative:* raycast down from the player for the floor below. Rejected:
  - It needs a layer mask and a physics query per frame.
  - While jumping off a stair it would follow the slope under the player, which is a camera movement during a jump that the spec forbids.
  - The grounded flag already exists.

### 2. The grounded flag is read from the player's `CharacterController`
`CameraFollow` calls `TryGetComponent<CharacterController>` on the player transform in `Start` and caches it, so there is no lookup in `LateUpdate`.
- If there is none, it logs one error and leaves the tracker frozen at the starting height.
- *Alternative:* a serialized field on `CameraFollow`. Rejected: the player and its controller are already one object, and an extra field would have to be wired in both scenes.
- *Alternative:* an interface on `PlayerMovement`. Rejected for now: the `CharacterController` already is the grounded state, and an interface would add a type for one reader.

### 3. The solver stays on the ground plane
`CameraFollow.Apply` places the camera at `(centre.x, viewHeight, centre.y) - forward * distance`. The solver keeps working on x and z only.
- While the view height lags behind the floor height, the player shows up off by the lag on screen.
- At the default 0.2 s, running up 27° stairs at 6 m/s rises 3 m/s. The steady lag of a critically damped spring is about rate × smoothing time = 0.6 m, which is 0.42 m on screen at 45°, or 0.04 of an 11 m view. That is inside the spec's 0.05 allowance.
- *Alternative:* feed the height difference into the solver's screen offsets. Rejected: the dead zone and hard limit would then push the camera sideways on the ground to make up for a lag that resolves by itself a moment later, so the view would wobble on every staircase.

### 4. Tuning
- `floorHeightSmoothing` (seconds, default 0.2) is added to `CameraFollowConfig`, carried in `CameraFollowSettings` and checked in `FirstInvalidField` as "Floor height smoothing" (must be above 0, NaN invalid).
- The existing asset gets the value through MCP, so the diff shows it.

## Risks / Trade-offs

- [`isGrounded` flickers while running down stairs] → While airborne the target only holds. Each flicker delays the descent by a frame or two, and the spring smooths it out. Check this on the scratch staircase. If it shows, the fix belongs in player movement (stair snapping), not here.
- [A jump from one floor that lands on another floor] → The view height settles over the smoothing time after landing. That is intended, and covered by the "Landing on another floor" scenario.
- [The view height lags on long staircases] → The lag is bounded (decision 3) and tunable.
- [The player dies airborne over a lower floor] → It keeps following by the same rule once the body lands, as "keeps following after the player dies" requires.

## Migration Plan

- The new config field takes its default on the existing asset. `FortArena` behaves the same because its floor height never changes.
- Rollback: revert the change. No scene data depends on it.
