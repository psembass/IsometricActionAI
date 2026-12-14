# Proposal

## Why

The planned `Dungeon` level (change `dungeon-scene`) has raised areas 3 m up, reached by staircases. Today the follow camera reads the player's height once, when the scene starts, and keeps it. The dead zone, look-ahead and hard limit all work in a ground plane at that height. A player standing on a 3 m balcony therefore shows about 2.1 m higher on screen than the camera thinks, about 0.19 of the view height. With the 0.35 hard limit, the player can leave the top of the screen. The camera has to follow the height of the floor the player stands on, while still ignoring jumps, as the current spec requires.

## What Changes

- **The camera follows the player's floor height.**
  - The floor height is the player's height the last time they stood on the ground.
  - The camera eases to it over a short, designer-editable time (default 0.2 s). On stairs it rises and sinks with the player. After landing on a floor at another height, it settles there instead of snapping.
- **Jumps still never move the camera up or down.** While the player is in the air, the floor height holds the last grounded value. A jump or plunge that lands on the same floor leaves the camera where it was.
- **The hard limit allows for the brief lag** while the camera eases to a new floor height. That lag is at most 0.05 of the view height while running up a 27° staircase at full speed.
- **New tuning value**, floor height smoothing, in `CameraFollowConfig`. It is validated like the other times: it must be above 0.
- **Without the player's grounded state** (no `CharacterController` on the player), the camera logs one error and keeps its starting height, as it does today.
- On a flat level like `FortArena` nothing changes: the floor height never moves.

## Capabilities

### New Capabilities
None.

### Modified Capabilities
- `camera-follow`:
  - "The camera tracks the player's ground position, not its height" becomes "The camera follows the player's floor height, not jumps". Stairs and landings on another floor move the camera up or down; jumps still don't.
  - "The player never leaves the hard limit" gains the floor-height lag allowance.
  - "Camera tuning comes from a designer-editable configuration" and "Invalid camera tuning is rejected" gain the floor height smoothing time.
  - A new requirement covers the missing grounded-state case.

## Impact

- Code in `Assets/Scripts/Cameras/` (namespace `Game.Cameras`):
  - A new plain C# floor-height tracker with EditMode tests.
  - `CameraFollow` reads the player's `CharacterController`, cached in `Start`, and places the camera at the tracked floor height.
  - `CameraFollowSettings` and `CameraFollowConfig` gain one field each.
  - `CameraFollowSolver` is unchanged.
- Data: `Assets/Data/Camera/CameraFollowConfig.asset` gets the new value, set through MCP.
- Scenes: none. `FortArena` keeps working unchanged, and the player has no new component.
- Docs: `docs/ai-log.md`. The camera-follow spec's Purpose terms ("view centre ... at the player's ground height") are updated to "floor height" when the change is archived.
- No new packages. WebGL-safe: no physics queries, only a cached component read per frame.
