# Proposal

## Why

The slice has no player character yet: `game/Assets` holds only Unity's tutorial scripts, so nothing in scope item M2 (free 3D movement in a greybox arena) exists. Combat, dodge and enemy pressure all assume a character that can be driven around the arena, which makes camera-relative movement the first gameplay capability worth pinning down in a spec.

## What Changes

- Add a player character controller that translates on the XZ plane. Move input is rotated by the isometric camera's yaw, so "forward" always means "toward the top of the screen".
- Read movement from the existing `Player/Move` action in `game/Assets/InputSystem_Actions.inputactions` (WASD, arrow keys, gamepad left stick, XR/joystick sticks). No new input asset.
- Cap horizontal speed at a serialized max speed, default 6 units per second, and clamp diagonal input so it never exceeds that cap.
- Turn the character to face its movement direction at a bounded rate: 1800 degrees per second, so the worst case (a 180 degree reversal) completes in 0.1 seconds and smaller turns finish sooner.
- Stop instantly when input reaches zero. No acceleration ramp, no inertia, no momentum.
- Keep the movement math in plain C# under `Game.Movement` so it is covered by EditMode tests, with a thin `MonoBehaviour` adapter that only reads input and applies the result.

## Capabilities

### New Capabilities
- `player-movement`: how the player character translates and turns on the ground plane - camera-relative direction, speed limits, instant stop, and facing.

### Modified Capabilities
None. This is the project's first capability.

## Impact

- **New code**: `game/Assets/Scripts/Movement/` in namespace `Game.Movement` - the movement solver, its EditMode tests, and a thin `PlayerMovement` component.
- **Scene wiring**: a player object in `game/Assets/Scenes/SampleScene.unity` gets the component. Done by hand in the editor; scene YAML is not edited directly (see `AGENTS.md`).
- **Existing assets reused**: `com.unity.inputsystem` 1.14.2 and `com.unity.test-framework` 1.6.0, both already listed in `game/Packages/manifest.json`. No new packages.
- **Camera**: not built here. The solver needs a yaw value, so the component takes a camera `Transform` reference plus a serialized fallback yaw, letting movement land before the isometric camera does.
- **Not affected**: combat, enemies, HUD, save data, build pipeline. WebGL-safe by construction - no threads, no per-frame allocation in the solver.
