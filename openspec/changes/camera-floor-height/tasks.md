# Tasks

Rules:
- Scene edits go through the Unity MCP tools only (never YAML), and each is followed by a console check.
- Before apply starts, list the files and get approval (AGENTS.md).
- No saved scene changes in this change.

## 1. Floor height tracker

- [x] 1.1 Add `FloorHeightTracker` (plain C#, `Game.Cameras`, `Assets/Scripts/Cameras/`): `Reset(height)`, `Step(height, grounded, dt)`, and a `ViewHeight` property. Grounded updates the target; airborne holds it. A critically damped follow never passes the target. A non-positive `dt` holds still.
  - Verify with EditMode tests:
    - a jump arc at a constant floor never changes the view height;
    - a ramp from 0 to 3 m keeps the lag under 0.6 m at 3 m/s with a smoothing of 0.2 s;
    - a 0 to 3 m step does not arrive in one update, arrives within 0.05 m within 1 s, and never passes;
    - grounded flicker on a descending ramp never moves the view height upward;
    - `dt` = 0 holds.

## 2. Tuning

- [x] 2.1 Add `floorHeightSmoothing` (default 0.2 s, with a tooltip) to `CameraFollowConfig`, carry it in `CameraFollowSettings`, and reject it in `FirstInvalidField` as "Floor height smoothing" when it is not above 0.
  - Verify: `CameraFollowSettingsTests` cover 0, negative and NaN, and the existing tests still pass after updating the constructor calls.
- [x] 2.2 Set `floorHeightSmoothing: 0.2` on `Assets/Data/Camera/CameraFollowConfig.asset` through MCP.
  - Verify: the asset shows the value in the Inspector, and the console is clean.

## 3. Camera driver

- [x] 3.1 In `CameraFollow`, cache the player's `CharacterController` in `Start` (one error naming the camera when there is none) and reset the tracker to the player's start height. Step it in `LateUpdate` with `Time.deltaTime`, and use its view height in `Apply` in place of the fixed start height.
  - Verify: EditMode tests still pass, and `FortArena` Play mode shows the same framing as before (run, dash, jump, plunge) with a clean console.
- [ ] 3.2 Check heights in an unsaved scratch scene through MCP. Build a 3 m platform with a 27° ramp from box colliders, add the Player and camera from `SampleScene` or `FortArena` by additive copy, and run Play mode.
  - Verify:
    - Running up and down the ramp keeps the player within the hard limit + 0.05.
    - The camera settles at 3 m on the platform.
    - A jump on the platform does not move the camera.
    - The scene is discarded without saving.
- [ ] 3.3 Check the missing grounded state: in the scratch scene, point the camera at a player stand-in without a `CharacterController`.
  - Verify: one error naming the camera is logged, and the camera follows on the ground plane at its starting height.

## 4. Docs

- [x] 4.1 Append an entry to `docs/ai-log.md`: what changed, the floor-height rule, and what is unsure (grounded flicker on stair descent, the lag on long stairs).
  - Verify: the entry is present.

## Workflow follow-up

- When archiving, update the `camera-follow` spec's Purpose terms: the view centre is at the player's floor height, not their ground height.
- Archive after review, then apply `dungeon-scene` (its task 3.8 depends on this change).
