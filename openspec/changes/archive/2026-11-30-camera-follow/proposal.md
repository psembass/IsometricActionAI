# Proposal

## Why

The `FortArena` camera is static: an orthographic isometric view (pitch 45, yaw 45, orthographic size 6.95) parked at one spot. It covers about 25 x 20 m of ground, so the 24 x 24 m courtyard and its walls do not fit, and the player walks off screen. A naive fix (camera locked to the player) keeps the player pinned to the exact centre, so every step, dash and attack lunge slides the whole world under them; that reads as jittery and hides the character's own motion.

Isometric action games (twin-stick and hack-and-slash brawlers) usually combine four ideas instead:

| Technique | What it does | Why it fits here |
|---|---|---|
| Dead zone | The player moves freely inside a central box; the camera only moves when the player leaves it | Short moves, attack lunges (0.3 m) and dodges back and forth do not move the camera at all |
| Damped follow | Outside the dead zone the camera catches up smoothly, not instantly | A 4 m dash in 0.3 s becomes a short glide instead of a jump |
| Look-ahead | The camera leads in the direction the player runs | More space is visible where enemies are about to come from |
| Arena bounds | The camera stops at the edge of the level | Near a wall the player moves off-centre instead of the camera showing empty water |

A hard limit keeps the player on screen whatever the damping is doing, and jumps do not bob the camera. This change adopts that combination.

## What Changes

- A new follow camera for the isometric view: dead zone, damped catch-up, look-ahead in the movement direction, a hard on-screen limit, and clamping to the level's bounds.
- The camera keeps its fixed isometric rotation and orthographic size. It only translates, so camera-relative movement and dash directions are unchanged.
- Jumping and falling do not move the camera vertically; it follows the player's ground position.
- The camera starts already framed on the player (no glide in from the old position) and pauses when game time is paused.
- All tuning (dead zone size, damping, look-ahead distance and its smoothing, hard limit, level bounds) comes from a designer-editable configuration, with validation.
- `FortArena` gets the follow camera with bounds that match the courtyard. `SampleScene` is left as it is.

Out of scope: camera shake and hit-stop effects, zooming, rotating the camera, framing enemies or a lock-on target, hiding walls that block the view, and Cinemachine (no new package).

## Capabilities

### New Capabilities
- `camera-follow`: how the gameplay camera tracks the player in the isometric view: dead zone, damping, look-ahead, hard limit, level bounds, start-up framing, time scale, and its configuration.

### Modified Capabilities
None. `player-movement` and `player-dash` already read the camera's yaw; this change keeps the yaw fixed, so their requirements still hold.

## Impact

- New code in `game/Assets/Scripts/Cameras/` (namespace `Game.Cameras`): a plain C# follow solver, a thin `MonoBehaviour` that runs it in `LateUpdate`, a `ScriptableObject` config asset in `game/Assets/Data/Camera/`. New EditMode tests in `game/Assets/Tests/EditMode/Cameras/`.
- `FortArena.unity`: the follow component and a config asset on `Main Camera`, set up through the Unity MCP tools.
- No package changes, no changes to player scripts.
