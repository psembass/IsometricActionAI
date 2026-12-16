# Tasks

Rules:
- Scene edits go through the Unity MCP tools only (never YAML), and each is followed by a console check.
- Before apply starts, list the files and get approval (AGENTS.md).
- `FortArena.unity` is opened read-only and never saved.
- Task 3.8 needs `camera-floor-height` applied first.

## 1. Layout rules in plain C#

- [x] 1.1 Add `Game.Levels` grid parsing in `Assets/Scripts/Levels/`.
  - It reads every cell type from decision 2 in `design.md` and gives each cell its floor height (ground 0, raised 3 m, stairs as flights).
  - It reports errors by row and column: unknown character, missing or duplicate `S`, gate cells not in one straight run, a stair flight that is not 2 cells long or does not run from ground to raised floor, a `t` with no floor to its south or west.
  - Verify: EditMode tests for each cell type and each error pass.
- [x] 1.2 Add the wall-height rule (decision 3).
  - Verify: EditMode tests check 1.5 m and 3 m around a ground room (four sides, four corners), 6 m behind and 4.5 m in front of a raised area, a wall next to a stair flight, and a pillar.
- [x] 1.3 Add railing edges (decision 6), stair flights with their foot, top and direction, collider runs per height, and gate spans (centre, width, direction, floor height).
  - Verify: EditMode tests on small grids check:
    - railings on a raised area's open edges, on both sides of a stair flight, and none where a flight meets its floor;
    - the box counts and sizes;
    - that each gate span is centred at its floor height.
- [x] 1.4 Add `Assets/Data/Levels/Dungeon_Layout.txt` with the planned layout from `design.md`.
  - Verify with an EditMode test:
    - It parses with no errors.
    - Every room and raised area has at least the size in the `dungeon-scene` spec.
    - A flood fill from `S` reaches every walkable cell, moving between ground and raised cells only along stair flights.
    - The Crypt and Prison are reachable only through the Great hall, and the Sanctum only through the gallery.

## 2. Gate marker and builder

- [x] 2.1 Add the data-only `GateMarker` (ID, width, a gizmo line and label drawn in `OnDrawGizmos`; no collider, no renderer).
  - Verify: it compiles, and a test object shows its label in the Scene view and nothing in the Game view.
- [x] 2.2 Add `DungeonBuildConfig` and the `Game > Level > Build Dungeon` editor command in `Assets/Editor/`.
  - It replaces `Dungeon/Generated`, with children `Floor`, `Foundations`, `Walls`, `Stairs`, `Railings`, `Pillars`, `Colliders`, `Torches`, `Gates` and `PlayerStart`, and never touches `Dungeon/Dressing`.
  - Kit pieces are Batching Static with no colliders on them: scale 3, and stairs (3, 1.5, 3).
  - It logs the number of pieces and colliders it made.
  - Verify: run it twice through MCP on a scratch scene. The second run gives the same counts, a `Dressing` child survives, and the console is clean.
- [x] 2.3 Make `Assets/Data/Levels/DungeonBuildConfig.asset` with the kit FBX prefabs (`floor`, `wall`, `wall-low`, `stairs-stone`, `battlement`), the layout, cell size 3, scale 3, stair scale (3, 1.5, 3) and a seed.
  - Verify: the config validates with no errors in the Inspector or log.

## 3. Scene

- [x] 3.1 Add the reference images `docs/art/Dungeon.webp` and `docs/art/Dungeon_2.webp` (put there by the owner) to `docs/assets.md`: AI-generated concepts from the project owner, made with Gemini.
  - Verify: both files open and the table rows are present.
- [x] 3.2 Copy `FortArena.unity` to `Assets/Scenes/Dungeon.unity` through `AssetDatabase.CopyAsset`, open it, and strip it:
  - Delete the arena geometry, water, props, spawn points, wave spawner and torches. Keep one torch for 3.3.
  - Remove `PlayerVictory` from the player.
  - Clear the NavMesh data reference.
  - Verify: Play mode in `Dungeon` logs no errors. The player stands, the HUD shows, and `FortArena.unity` has no unsaved change and is unchanged in `git status`.
- [x] 3.3 Make `Assets/Prefabs/Environment/WallTorch.prefab` from the kept torch, then delete the torch from the scene.
  - Verify: the prefab flickers in Play mode when dropped in, and the console is clean.
- [x] 3.4 Run Build Dungeon in `Dungeon`, and place the Player at `PlayerStart`.
  - Verify with game-camera screenshots of the Entry, Guard hall with rampart, Great hall with gallery, Prison and Sanctum:
    - Camera-side walls and railings are low, and back walls are tall.
    - The stairs read as stairs and their steps face the camera.
    - The player is fully visible against the Great hall's south wall.
    - There are no gaps between pieces.
    - The console is clean.
- [ ] 3.5 Check walking on the levels in Play mode.
  - Verify:
    - The player runs up and down each staircase without sliding or stalling.
    - The player is grounded at y = 3 on each raised area.
    - Dashes and jumps into every railing, stair side and low wall are stopped.
    - A jump from the ground at the foot of the gallery does not reach it.
- [x] 3.6 Add torches (`t`) to the layout: at least two per room and one per raised area, at least 3 cells apart along a wall. Rebuild.
  - Verify with a check script (MCP `script-execute`) that lists, for each floor renderer, the torch lights whose range touches its bounds. No tile has more than 4. Screenshots show every room and raised area lit.
- [x] 3.7 Bake the `NavMeshSurface` on the `Dungeon` root into `Assets/Scenes/Dungeon/`.
  - Verify with `NavMesh.CalculatePath` through MCP:
    - Entry to Sanctum is `PathComplete` and climbs a Great hall staircase.
    - A path across the Great hall goes around a pillar.
    - A path from the ground just below the gallery to the gallery just above goes by a staircase.
    - Each raised area connects to the ground only at its stairs.
- [x] 3.8 (needs `camera-floor-height`) Set the `CameraFollow` level bounds to cover the dungeon (from the grid extents).
  - Verify in Play mode: the player stays on screen in the corners of the Entry, Crypt, Prison walkway, gallery and Sanctum, and the view settles when the player climbs or descends stairs.
- [x] 3.9 Add the dressing under `Dungeon/Dressing` (decision 11 in `design.md`), against the walls, with no colliders.
  - Verify: screenshots of each room, the Great hall floor and the gallery free in the middle, and a clean console.

## 4. Build and docs

- [x] 4.1 Set the build list to `Dungeon`, `FortArena`, `SampleScene` through the Unity API.
  - Verify: `EditorBuildSettings.scenes` lists them in that order, all enabled.
- [x] 4.2 Update `docs/scope.md` and `docs/design-doc.md`:
  - Level design is now in scope, and the dungeon is the main level.
  - List the dungeon changes in order: `camera-floor-height`, `dungeon-scene`, `enemy-ai-levels`, `room-encounters`, `dungeon-progression`.
  - Remove "Linear level" from Won't, and note the dungeon is not linear.
  - Verify: both docs say the same thing as `proposal.md`.
- [ ] 4.3 Make a WebGL test build and play through every room and raised area.
  - Verify: it starts in the Entry, stairs work, no floor tile goes dark or blinks from the light limit, Play again after death reloads the dungeon, and the browser console shows no errors.
- [x] 4.4 Append the change's entry to `docs/ai-log.md`:
  - what was done;
  - what the owner corrected (balconies and staircases added after the first draft);
  - what is unsure: pillar occlusion, the flattened stairs, the 6 m back walls, the moonlight underground.
  - Verify: the entry is present.

## 5. Owner feedback on the first build

- [x] 5.1 Add the wall-piece rule (design.md decision 3a) in plain C#: half wall facing its one floor, corner piece, full block, and the sunk stacking of half walls.
  - Verify: EditMode tests on small grids:
    - a straight wall of a room is half walls facing the room;
    - each corner of a room is a corner piece, turned away from the camera where it can be;
    - a door jamb, a wall backed by a wall, and a wall with no floor near it are full blocks;
    - 1.5, 3, 4.5 and 6 m half walls stack to the right number of blocks and the right sink depth.
- [x] 5.2 Make pillars kit columns (decision 12a): a floor tile and a ground floor collider under the pillar cell, and a `PillarColliderWidth` box around the column.
  - Verify: EditMode tests check the pillar box's size and that the ground floor run covers the pillar cell.
- [x] 5.3 Make railings kit fences (decision 6), and turn on alpha clipping in `Kenney_fence.mat`.
  - Verify: the config validates, and no scene or prefab other than `Dungeon` uses a piece with `Kenney_fence.mat`.
- [x] 5.4 Update the builder and config (`wall-half`, `column`, `fence`), rebuild `Dungeon`, re-bake the NavMesh, and re-run the torch light check.
  - Verify:
    - The build log counts are stable over two runs, and the console is clean.
    - Game-camera screenshots of the Entry, Guard hall, Great hall, Prison and Sanctum show thin walls with no gaps along walls or at corners, slender pillars, see-through fences, and the player visible against the Great hall's south wall.
    - The NavMesh paths from 3.7 still hold, and a path passes between two pillars.
    - No floor tile is lit by more than 4 torches.
- [x] 5.5 Darken the dungeon (decision 13): `DungeonVolumeProfile.asset`, moonlight, ambient light, clear colour and torch intensity.
  - Verify:
    - Screenshots show dark floor between torches, warm pools near them, and the player readable on unlit floor.
    - `FortArena.unity` and `FortArenaVolumeProfile.asset` are unchanged in `git status`.
    - Play mode in `Dungeon` logs nothing.
- [x] 5.6 Mix in VagrantFree (decision 14): the `Vagrant_Atlas` material and the pack's material remap, VagrantFree floor tiles in the builder, and VagrantFree props in the dressing. Add the pack to `docs/assets.md`.
  - Verify:
    - Screenshots show textured floors and props, not flat grey, and Kenney walls that do not clash with the floor.
    - Every renderer under `Dungeon` uses a `Game/ToonLit` material.
    - The `docs/assets.md` row is present.
- [x] 5.7 Append the feedback round to `docs/ai-log.md`.
  - Verify: the entry is present.

## 6. Owner feedback on the second build: thin generated walls, one height, fade

- [x] 6.1 Make every wall `WallRise` (3 m) above its highest walkable neighbour (decision 3).
  - Verify: EditMode tests: walls on all four sides of a ground room are 3 m, walls next to a raised area or stairs are 6 m, a wall with no floor near it is 3 m, pillars are 3 m.
- [x] 6.2 Add `AtlasBoxMesh` and the slab and post placement in `WallPieceRule` (decision 3a).
  - Verify: EditMode tests: the box is closed with outward normals and the requested bounds; every UV lies inside its atlas rectangle; a face longer than the texture's world size is split into tiles; a slab and a post sit against the right edge and corner of their cell.
- [x] 6.3 Add the wall fade (decision 15): `OcclusionFade`, `OcclusionFadeCenter`, the `_OCCLUSION_FADE` feature of `Game/ToonLit`, and `Vagrant_Wall.mat`.
  - Verify: EditMode tests of `OcclusionFade`: a point between the camera and the centre within the radius fades, one behind the centre or outside the radius does not, and radius 0 fades nothing. The shader compiles with no errors.
- [x] 6.4 Update the builder and config, rebuild `Dungeon`, add `OcclusionFadeCenter` to the main camera aimed at the player, and re-bake the NavMesh.
  - Verify:
    - The build log counts are stable over two runs, and the console is clean.
    - Game-camera screenshots show 0.5 m walls with no gaps along walls or at corners, one wall height per floor level, the player visible through a faded patch against the Great hall's south wall, and no faded patch with the player mid-room.
    - The NavMesh paths from 3.7 and 5.4 still hold, and no floor tile is lit by more than 4 torches.
    - Play mode in `Dungeon` logs nothing, and `FortArena` materials are unchanged in `git status`.
- [x] 6.5 List the generated wall meshes in `docs/assets.md` and append the round to `docs/ai-log.md`.
  - Verify: the row and the entry are present.

- [x] 6.6 Thin the remaining full blocks (decision 3a, as revised): slabs on every side that faces floor, posts at outer corners, nothing elsewhere.
  - Verify: EditMode tests for a wall between two rooms, a wall with floor on three sides, a wall backed by a wall, and a wall with no floor near it. After a rebuild, every wall box is 0.5 m thick in one direction at least, screenshots show no thick wall masses and no gaps at corners, and the NavMesh, torch and Play mode checks from 6.4 still hold.

- [x] 6.7 Give floor tiles `Vagrant_Floor.mat` (no alpha clipping) through the builder config (decision 14).
  - Verify: a far overview render shows no holes in the floor, every floor tile uses `Vagrant_Floor`, and props and rubble still use `Vagrant_Atlas`.

## Workflow follow-up

- The owner playtests the blockout, then decides the props list (up to 5 Hunyuan 3D models) before `room-encounters`.
- Write the `camera-floor-height` and `enemy-ai-levels` proposals.
- Archive the change after review.
