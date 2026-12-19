# Proposal

## Why

The slice has one level, the `FortArena` courtyard. It proves that combat works, but it has no exploration and no varied fights. The project owner wants a dungeon in the Diablo / Path of Exile style: several rooms, each built for a fight against a group of enemies, with some height to it. That means balconies and galleries that are fight spaces of their own, reached by staircases. The look is dark and torch-lit (reference image `docs/art/dungeon_ref.webp`). This first change builds only the space, so its size, flow and readability from the isometric camera can be judged before any encounter logic is written.

The dungeon is planned as these changes:
1. `camera-floor-height` (before this one): the camera follows the height of the floor the player stands on, still ignoring jumps. Today it keeps the height it started at, so a player on a 3 m balcony would drift toward the top of the screen and could leave it.
2. `dungeon-scene` (this change): the walkable level, with its two heights and no enemies.
3. `enemy-ai-levels`: enemies chase over stairs to the player's real height, and do not count a player one level above or below as in range. Today the AI ignores height, and it sends an orc to the spot under the balcony instead of up the stairs.
4. `room-encounters`: a room's fight starts when the player walks in. A pre-placed pack plus optional summoned waves; the gates lock until the room is cleared.
5. `dungeon-progression`: the sanctum gate opens once the crypt and prison are cleared, and clearing the sanctum is the victory.

New props (up to 5 Hunyuan 3D models, plus some modelled in Blender) wait until after a playtest of the blockout, as the owner decided.

## What Changes

- **New scene `Dungeon`** (`Assets/Scenes/Dungeon.unity`) with six rooms joined by passages, on two heights: the ground and a raised level 3 m up.
  - **Entry** (ground): the start, with no fight.
  - **Guard hall** (ground) with a raised **rampart** along its east side.
  - **Great hall** (ground, 24 x 24 m, with pillars) with a raised **gallery** along its north side, 24 x 6 m. A staircase in each north corner leads up to it.
  - **Crypt** (ground, west wing). It stays flat and low on purpose, for contrast.
  - **Prison** (ground, east wing) with a raised **walkway** along its east side.
  - **Sanctum** (raised, north, the final room). It is reached only through the Great hall's gallery.
  
  The whole dungeon is about 72 x 75 m on the kit's 3 m grid.
- **Raised areas and stairs:**
  - Raised areas are solid platforms with stone railings on their open edges. Players and enemies reach them only by staircases.
  - Nobody can fall, drop or jump off a raised area, and nobody can jump up onto one.
  - Each staircase is 3 m wide and climbs 3 m over two cells (6 m). That is about 27°, gentle enough for the player and for enemy navigation.
- **Built from the Kenney Retro Fantasy Kit at scale 3**, like `FortArena`, with its existing toon materials, **plus the free VagrantFree pack** (by Sherbakov, https://x.com/sherbakov_art, free for commercial use) where it reads better: stone flagstone floor tiles (scale 1.5), and the props and floor rubble of the dressing (scale 1). Its texture atlas gets two new toon materials: `Vagrant_Atlas`, and `Vagrant_Wall` for the generated walls.
  - One exception: stair pieces are flattened to half height, scale (3, 1.5, 3). The kit's stair is 45° at uniform scale, which is too steep to walk.
  - Walls are 0.5 m thick closed boxes that the builder generates and textures with stone from the VagrantFree atlas, set against the floor they face, with 0.5 m posts at room corners. The pack has no closed thin wall piece of its own. No wall fills its whole cell: between rooms, the space behind the slabs is dark.
  - Pillars are slender kit `column` pieces (0.6 m wide), not wall blocks.
  - Railings are the kit's wrought-iron `fence` (1.5 m), drawn with its see-through gaps, not castle battlements.
  - Every wall stands 3 m above the floor next to it, so wall tops step only where the floor does (6 m beside raised areas). The back walls carry the torches.
  - Where a wall stands between the camera and the player, it fades out around the player with a dither pattern (a new, optional feature of the `Game/ToonLit` shader, on only in the new `Vagrant_Wall` material). A small camera component tells the shader where the player is.
- **The layout is a text grid**, `Assets/Data/Levels/Dungeon_Layout.txt`, with characters for ground floor, raised floor and stairs. An editor command builds the floors, foundations, walls, stairs, railings, pillars, colliders and torches from it, so a layout change is a small text diff and a rebuild. Hand-placed dressing lives under a separate root that the rebuild never touches.
- **Gate markers.** Four named markers sit where the Great hall's passages meet it: `Hall_South`, `Hall_West`, `Hall_East`, and `Sanctum` on the gallery. In this change the passages stay open. The later changes turn the markers into gates.
- **Playable like the arena:**
  - Player, isometric follow camera (level bounds covering the dungeon), HUD, death end screen with Play again, EventSystem.
  - Dark, menacing lighting: a near-black clear colour outside the walls, a much dimmer moonlight and ambient light than the arena's, and warm torch pools that carry most of the light. The dungeon has its own post-processing profile (a darker copy of the arena's), so `FortArena` keeps its look.
  - Because there are no enemies, victory is off in this scene.
- **NavMesh** over every room, passage, staircase and raised area, ready for enemies.
- **A reusable `WallTorch` prefab**, made from a copy of an arena torch. `FortArena` itself is not changed.
- **Build list:** `Dungeon` becomes the first scene, and `FortArena` stays in the list after it.
- **Docs:**
  - `docs/scope.md` and `docs/design-doc.md` stop calling level design out of scope / Won't and describe the dungeon plan.
  - `docs/assets.md` lists the reference image. No new third-party model or texture is added.

Out of scope:
- Enemies, spawn points, encounters, gates that open and close, and victory in the dungeon.
- Dropping down from a raised area. It would need off-mesh links for enemies; that can come later.
- The camera's height following (`camera-floor-height`) and height-aware enemy AI (`enemy-ai-levels`).
- New models, a look pass beyond the darker lighting above, and hiding pillars, props or raised platforms that block the view (only walls fade).

## Capabilities

### New Capabilities
- `dungeon-scene`: the dungeon level. Its rooms, raised areas, staircases and passages, size, boundary, navigation, wall heights, lighting, gate markers, what it is built from and how it is played and restarted.

### Modified Capabilities
None. `arena-scene` and the `FortArena` part of `enemy-waves` still describe `FortArena`, which this change leaves as it is. The camera and enemy-AI changes that height needs are their own changes (see Why).

## Impact

- New: `Assets/Scenes/Dungeon.unity` and its NavMesh data; `Assets/Data/Levels/Dungeon_Layout.txt`; `Assets/Prefabs/Environment/WallTorch.prefab`; `Assets/Settings/DungeonVolumeProfile.asset`.
- New: `Assets/Art/Materials/Toon/Vagrant_Atlas.mat`. The VagrantFree models' import settings are pointed at it, so every piece of the pack shows its texture.
- New: `Assets/Art/Materials/Toon/Vagrant_Floor.mat` (floor tiles, no alpha clipping), `Assets/Art/Materials/Toon/Vagrant_Wall.mat` and the generated wall meshes, `Assets/Scenes/Dungeon/DungeonWallMeshes.asset`.
- Changed: `Assets/Art/Shaders/ToonLit.shader` and its pass includes get an optional wall fade, off unless a material turns it on, so `FortArena` looks the same.
- Changed: `Assets/Art/Materials/Toon/Kenney_fence.mat` gets alpha clipping turned on, so fence gaps are see-through. `FortArena` uses no fence pieces.
- New code:
  - A plain C# layout parser and its height, wall and railing rules (`Assets/Scripts/Levels/`, namespace `Game.Levels`), with EditMode tests.
  - A data-only `GateMarker` component that draws a gizmo.
  - The wall fade: plain C# fade maths with EditMode tests, and a thin camera component, `OcclusionFadeCenter` (`Assets/Scripts/Visuals/`).
  - An editor builder command and its config asset (`Assets/Editor/`, namespace `Game.Editor`).
- The scene starts as a copy of `FortArena.unity`, made through the Unity API and then stripped. `FortArena.unity` itself is not saved.
- The reference image is copied into the repo as `docs/art/dungeon_ref.webp` and listed in `docs/assets.md`.
- Changed: `ProjectSettings/EditorBuildSettings.asset` (scene list, through the Unity API), `docs/scope.md`, `docs/design-doc.md`, `docs/ai-log.md`, `docs/assets.md`.
- Depends on `camera-floor-height` being applied first, for the scenario that keeps the player on screen on raised areas.
- No new packages, and no change to the player's controller or the NavMesh agent settings: 27° stairs are inside the current 45° limits.
- WebGL budget:
  - About 330 floor pieces, 300 wall and foundation pieces, 4 staircases (8 stair cells) and about 40 railing pieces, all Batching Static.
  - Torches are spaced so that no floor tile gets more than 4 torch lights. That is the WebGL limit of additional lights per object (`docs/art-direction.md`).
