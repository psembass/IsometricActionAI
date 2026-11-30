# Tasks

Rules: before apply starts, list the files to create or change and get approval (AGENTS.md). Scene edits go through the Unity MCP tools only (never YAML), each followed by a console check. Code in `game/Assets/Scripts/Cameras/`, namespace `Game.Cameras`; tests in `game/Assets/Tests/EditMode/Cameras/`.

## 1. Solver (plain C#, EditMode tests)

- [x] 1.1 `CameraFollowSettings` struct with the config values and a validation function that returns the first invalid field name (spec: invalid tuning). Verify: EditMode tests for each rejection case (zero damping, zero smoothing, negative look-ahead, negative dead zone, hard limit not greater than dead zone, hard limit at 0.5, empty bounds) and one valid case pass.
- [x] 1.2 Screen-plane conversion (ground offset to screen metres and back, view half-extents from orthographic size and aspect) as in design decision 2. Verify: tests that a point on screen-right / screen-up maps to the expected screen offset for yaw 45, pitch 45, and that converting back returns the same ground point.
- [x] 1.3 `CameraFollowSolver` with snap, dead zone and damped catch-up (design steps 1, 3, 4). Verify: tests for the dead-zone scenarios (lunge, short step, dodge back and forth), catch-up (starts at the dead zone edge, no single-update jump on a dash, settles within 0.05 m in 1.5 s, never overshoots), jump ignored (Y changes do not move the centre), and `dt = 0` holding still.
- [x] 1.4 Look-ahead (design step 2). Verify: tests for steady run (centre ahead of the player), gradual reversal, return to zero within 2 s after stopping, lead clamped during a dash, and look-ahead 0 matching the no-look-ahead result.
- [x] 1.5 Hard limit and level bounds (design steps 5, 6). Verify: tests that a 4 m dash from the dead zone edge and a 5 s diagonal run keep the player's screen offset within 0.35, that the centre never leaves the bounds, that bounds win over the hard limit near a wall, and that a steady run gives a frame-to-frame screen position change under 0.005 of the view width.

## 2. Unity wiring

- [x] 2.1 `CameraFollowConfig` `ScriptableObject` and thin `CameraFollow` `MonoBehaviour` (cached references, `LateUpdate`, snap in `Start`, bounds fields with a Scene-view gizmo, errors naming the camera object for missing config, missing player, invalid config or non-orthographic camera). Verify: compiles with no console errors; EditMode tests from group 1 still pass.
- [x] 2.2 Create `Assets/Data/Camera/CameraFollowConfig.asset` with the starting values from design decision 5. Verify: the asset shows those values in the Inspector.

## 3. FortArena setup

- [x] 3.1 Through the Unity MCP: add `CameraFollow` to `Main Camera` in `FortArena`, assign the config and the Player, set bounds around the courtyard. Verify: console check shows no errors; the bounds gizmo outlines the courtyard.
- [x] 3.2 Tune the bounds by Play-mode screenshots at each wall (walls fully visible, little water) and record the final values in design.md. Verify: screenshots at the north, east, south and west walls.
- [x] 3.3 Play-mode check of the spec scenarios that need the scene: starts framed on the player, lunges and short steps leave the camera still, running leads ahead, dashes glide, jumps do not bob, pause holds, death keeps framing, missing config logs an error and the player still works. Write the exact editor steps for the user. Verify: user confirms in the editor, or the steps I could not run are listed as unverified.

## 4. Docs

- [x] 4.1 Append the `docs/ai-log.md` entry (what was done, corrections, open doubts). No new assets, so `docs/assets.md` is unchanged. Verify: entry present.
