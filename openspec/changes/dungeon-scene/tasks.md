# Tasks

Rules:
- Scene edits go through the Unity MCP tools only (never YAML), and each is followed by a console check.
- Before apply starts, list the files and get approval (AGENTS.md).
- `FortArena.unity` is opened read-only and never saved.
- Task 3.8 needs `camera-floor-height` applied first.

## 1. Layout rules in plain C#

- [ ] 1.1 Add `Game.Levels` grid parsing in `Assets/Scripts/Levels/`.
  - It reads every cell type from decision 2 in `design.md` and gives each cell its floor height (ground 0, raised 3 m, stairs as flights).
  - It reports errors by row and column: unknown character, missing or duplicate `S`, gate cells not in one straight run, a stair flight that is not 2 cells long or does not run from ground to raised floor, a `t` with no floor to its south or west.
  - Verify: EditMode tests for each cell type and each error pass.
- [ ] 1.2 Add the wall-height rule (decision 3).
  - Verify: EditMode tests check 1.5 m and 3 m around a ground room (four sides, four corners), 6 m behind and 4.5 m in front of a raised area, a wall next to a stair flight, and a pillar.
- [ ] 1.3 Add railing edges (decision 6), stair flights with their foot, top and direction, collider runs per height, and gate spans (centre, width, direction, floor height).
  - Verify: EditMode tests on small grids check:
    - railings on a raised area's open edges, on both sides of a stair flight, and none where a flight meets its floor;
    - the box counts and sizes;
    - that each gate span is centred at its floor height.
- [ ] 1.4 Add `Assets/Data/Levels/Dungeon_Layout.txt` with the planned layout from `design.md`.
  - Verify with an EditMode test:
    - It parses with no errors.
    - Every room and raised area has at least the size in the `dungeon-scene` spec.
    - A flood fill from `S` reaches every walkable cell, moving between ground and raised cells only along stair flights.
    - The Crypt and Prison are reachable only through the Great hall, and the Sanctum only through the gallery.

## 2. Gate marker and builder

- [ ] 2.1 Add the data-only `GateMarker` (ID, width, a gizmo line and label drawn in `OnDrawGizmos`; no collider, no renderer).
  - Verify: it compiles, and a test object shows its label in the Scene view and nothing in the Game view.
- [ ] 2.2 Add `DungeonBuildConfig` and the `Game > Level > Build Dungeon` editor command in `Assets/Editor/`.
  - It replaces `Dungeon/Generated`, with children `Floor`, `Foundations`, `Walls`, `Stairs`, `Railings`, `Pillars`, `Colliders`, `Torches`, `Gates` and `PlayerStart`, and never touches `Dungeon/Dressing`.
  - Kit pieces are Batching Static with no colliders on them: scale 3, and stairs (3, 1.5, 3).
  - It logs the number of pieces and colliders it made.
  - Verify: run it twice through MCP on a scratch scene. The second run gives the same counts, a `Dressing` child survives, and the console is clean.
- [ ] 2.3 Make `Assets/Data/Levels/DungeonBuildConfig.asset` with the kit FBX prefabs (`floor`, `wall`, `wall-low`, `stairs-stone`, `battlement`), the layout, cell size 3, scale 3, stair scale (3, 1.5, 3) and a seed.
  - Verify: the config validates with no errors in the Inspector or log.

## 3. Scene

- [ ] 3.1 Copy the reference image to `docs/art/dungeon_ref.webp` and add it to `docs/assets.md` (AI-generated concept from the project owner; generator **TO CONFIRM**).
  - Verify: the file opens and the table row is present.
- [ ] 3.2 Copy `FortArena.unity` to `Assets/Scenes/Dungeon.unity` through `AssetDatabase.CopyAsset`, open it, and strip it:
  - Delete the arena geometry, water, props, spawn points, wave spawner and torches. Keep one torch for 3.3.
  - Remove `PlayerVictory` from the player.
  - Clear the NavMesh data reference.
  - Verify: Play mode in `Dungeon` logs no errors. The player stands, the HUD shows, and `FortArena.unity` has no unsaved change and is unchanged in `git status`.
- [ ] 3.3 Make `Assets/Prefabs/Environment/WallTorch.prefab` from the kept torch, then delete the torch from the scene.
  - Verify: the prefab flickers in Play mode when dropped in, and the console is clean.
- [ ] 3.4 Run Build Dungeon in `Dungeon`, and place the Player at `PlayerStart`.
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
- [ ] 3.6 Add torches (`t`) to the layout: at least two per room and one per raised area, at least 3 cells apart along a wall. Rebuild.
  - Verify with a check script (MCP `script-execute`) that lists, for each floor renderer, the torch lights whose range touches its bounds. No tile has more than 4. Screenshots show every room and raised area lit.
- [ ] 3.7 Bake the `NavMeshSurface` on the `Dungeon` root into `Assets/Scenes/Dungeon/`.
  - Verify with `NavMesh.CalculatePath` through MCP:
    - Entry to Sanctum is `PathComplete` and climbs a Great hall staircase.
    - A path across the Great hall goes around a pillar.
    - A path from the ground just below the gallery to the gallery just above goes by a staircase.
    - Each raised area connects to the ground only at its stairs.
- [ ] 3.8 (needs `camera-floor-height`) Set the `CameraFollow` level bounds to cover the dungeon (from the grid extents).
  - Verify in Play mode: the player stays on screen in the corners of the Entry, Crypt, Prison walkway, gallery and Sanctum, and the view settles when the player climbs or descends stairs.
- [ ] 3.9 Add the dressing under `Dungeon/Dressing` (decision 11 in `design.md`), against the walls, with no colliders.
  - Verify: screenshots of each room, the Great hall floor and the gallery free in the middle, and a clean console.

## 4. Build and docs

- [ ] 4.1 Set the build list to `Dungeon`, `FortArena`, `SampleScene` through the Unity API.
  - Verify: `EditorBuildSettings.scenes` lists them in that order, all enabled.
- [ ] 4.2 Update `docs/scope.md` and `docs/design-doc.md`:
  - Level design is now in scope, and the dungeon is the main level.
  - List the dungeon changes in order: `camera-floor-height`, `dungeon-scene`, `enemy-ai-levels`, `room-encounters`, `dungeon-progression`.
  - Remove "Linear level" from Won't, and note the dungeon is not linear.
  - Verify: both docs say the same thing as `proposal.md`.
- [ ] 4.3 Make a WebGL test build and play through every room and raised area.
  - Verify: it starts in the Entry, stairs work, no floor tile goes dark or blinks from the light limit, Play again after death reloads the dungeon, and the browser console shows no errors.
- [ ] 4.4 Append the change's entry to `docs/ai-log.md`:
  - what was done;
  - what the owner corrected (balconies and staircases added after the first draft);
  - what is unsure: pillar occlusion, the flattened stairs, the 6 m back walls, the moonlight underground.
  - Verify: the entry is present.

## Workflow follow-up

- The owner playtests the blockout, then decides the props list (up to 5 Hunyuan 3D models) before `room-encounters`.
- Write the `camera-floor-height` and `enemy-ai-levels` proposals.
- Archive the change after review.
