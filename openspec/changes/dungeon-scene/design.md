# Design

## Context

- `FortArena` was built by tiling kit FBX pieces one by one through MCP `script-execute` (see the archived `fort-arena-scene` change). Its Player, camera, HUD, end screen, post volume, moonlight and torches are plain scene objects, not prefabs, and their references to each other are wired in the scene.
- Kit piece sizes, in kit units (× 3 in the scene):
  - `wall` is a 1 x 1 x 1 block and `wall-low` a 1 x 0.5 x 1 block.
  - `floor` is a 1 x 1 tile, 0.05 thick.
  - `stairs-stone` is 0.5 wide and rises 1 over a run of 1, so it is 45° at any uniform scale.
  - `battlement` is a 0.4-high parapet that sits on the outer edge of a cell.
- The camera is orthographic, pitched 45° and turned 45°, looking north-east (+X+Z), at size 5.5 and 25 m back from the ground (ai-log "ai-lead 19").
  - `CameraFollow` reads the player's height once at start and keeps it. That is why `camera-floor-height` comes first; see proposal.md.
- The player is a `CharacterController`: slope limit 45°, step offset 0.4 m, radius 0.5 m, jump height 2 m.
- The NavMesh agent type allows a 45° slope and a 0.75 m climb.
- `EnemyAi` measures distance on the ground plane and sends `SetDestination` at the enemy's own height. That is why `enemy-ai-levels` exists; this change places no enemies.
- WebGL uses the `Mobile` renderer: Forward, with at most 4 additional lights per object. The PC renderer is Forward+.
- `PlayerVictory` on the player logs an error when it has no `WaveSpawner`.

## Goals / Non-Goals

**Goals:**
- A layout that can be changed by editing text and rebuilding, with the diff readable in review.
- Floor heights, wall heights, railings, colliders and gate spans derived from the same grid by tested rules, so they cannot disagree.
- Two height levels, ground and raised (3 m), with walkable stairs and no way off a raised area except the stairs.
- Keep every object the later changes need: gate markers, the NavMesh across both levels, and room extents readable from the grid.

**Non-Goals:**
- Dropping down from a raised area. It needs off-mesh links for enemies.
- More than two levels, or raised areas over open space (bridges, overhangs).
- Fading or cutting tall walls and pillars that come between the camera and the player.
- Mesh combining or occlusion culling; static batching is enough at this size.
- Dungeon-specific post-processing or a darker ambient. That is the later look pass.

## Decisions

### 1. Start from a copy of `FortArena`, then strip it
Create `Dungeon.unity` with `AssetDatabase.CopyAsset` from `FortArena.unity`, open it and delete the arena geometry, water, torches, spawn points and wave spawner. This keeps the existing wiring between Player, HUD, end screen, camera and volume, with no re-linking by hand.
- `PlayerVictory` is removed from the Dungeon's player, so no error is logged and no victory screen can show. `dungeon-progression` puts it back with a new victory source.
- The copied NavMesh reference is cleared before the first bake.
- `FortArena.unity` is only read, never saved.
- *Alternative:* a new empty scene, with the Player, UI and camera copied across through MCP. Rejected: `Object.Instantiate` across scenes loses the references between separately copied roots (for example HUD to player health, end screen to `PlayerDeath`), so every one would have to be re-linked by hand.
- *Alternative:* first turn the Player and UI into prefabs. Rejected for now: it changes `FortArena`, which this change leaves alone.

### 2. The layout is an ASCII grid, built by an editor command
`Assets/Data/Levels/Dungeon_Layout.txt` holds one character per 3 m cell. The top row is north (+Z) and the left column is west (-X). Cell (col, row) has its centre at world (3·col, 0, 3·row), counted from the bottom-left. Ground floor top is at y = 0 and raised floor top at y = 3.

| Char | Meaning |
|---|---|
| ` ` | void (nothing) |
| `.` | ground floor |
| `:` | raised floor |
| `#` | wall block column (height from decision 3) |
| `t` | wall column carrying a torch at the height of its floor |
| `P` | pillar: a full-height wall column standing on the ground floor |
| `S` | ground floor, player start |
| `s` `w` `e` | ground floor, part of gate `Hall_South` / `Hall_West` / `Hall_East` |
| `n` | raised floor, part of gate `Sanctum` |
| `^` `>` `v` `<` | stair cell climbing north / east / south / west |

The planned layout (torches `t` are added during apply, after screenshots):

```
        ########
        #::::::#
        #::::::#
        #::::::#        Sanctum (raised) 18 x 15
        #::::::#
        #::::::#
        ###::###
       ####nn####
       #::::::::#       Great hall gallery (raised) 24 x 6
       #::::::::#
       #^......^#
########^......^########
#.....##..P..P..##.>>::#
#......w........e....::#   Crypt 15 x 15 | Great hall 24 x 24 | Prison 9 x 15 + walkway 6 x 15
#......w........e....::#
#.....##..P..P..##...::#
#.....##........##...::#
########........########
       ####ss####
######  ###..#####
#....####......::#
#..............::#      Entry 12 x 12 | Guard hall 18 x 12 + rampart 6 x 12
#.S............::#
#....####....>>::#
######  ##########
```

- **Parsing and rules** live in plain C# in `Game.Levels`, with no `MonoBehaviour`:
  - Parse the grid.
  - Give each cell its floor height.
  - Classify wall heights (decision 3) and find railing edges (decision 5).
  - Group gate cells into one span per letter and stair cells into flights.
  - Merge runs of cells for colliders.
  - Validate the grid: unknown characters, missing or duplicate `S`, a gate letter whose cells are not in one straight run, a stair flight that is not exactly 2 cells in its climb direction or does not run from ground to raised floor, and a `t` with no floor to its south or west.

  All of this has EditMode tests.
- **The editor command** `Game > Level > Build Dungeon` (`Game.Editor`) reads a `DungeonBuildConfig` asset: the layout text, the kit prefabs per piece type, cell size, scale, stair scale, collider height, railing piece, the torch prefab and a random seed. It replaces everything under `Dungeon/Generated` in the open scene and never touches `Dungeon/Dressing`. It is run through MCP and followed by a console check.
- *Alternative:* place pieces with one-off `script-execute` snippets, as for `FortArena`. Rejected: hundreds of pieces on two levels cannot be reviewed that way, and moving one room would mean redoing the snippets.
- *Alternative:* a second grid per level. Rejected: one character per cell already carries the height, and a raised area never lies over open ground in this design.

### 3. Wall heights are derived from position, not placed by hand
For each wall column, look at the walkable cells next to it (8 neighbours). Stairs count as raised.
- If a neighbour lies directly east, north or north-east of the wall, the wall is in front of that floor as seen by the camera, and needs height = floor + 1.5 m.
- For any other neighbour, the wall is behind that floor and needs height = floor + 3 m.

The column takes the highest of these. It is stacked from `wall` blocks (3 m) with a `wall-low` block (1.5 m) on top when the height ends in a half block. Pillars are always 3 m.

Typical results:

| Wall | Height |
|---|---|
| Ground, camera side | 1.5 m |
| Ground, back | 3 m |
| Behind a raised area | 6 m |
| Camera side of a raised area | 4.5 m |

- Corners take the height of the taller wall they end.
- A wall that is the back of one space and the front of the next takes the taller height. It can then hide part of the next space; there is no such wall in the planned layout. The rule test covers the case, and the screenshots check it.

### 4. Raised floors are solid platforms
- Every raised cell stands on a 3 m `wall` block (the foundation) with a `floor` tile on top.
- Raised areas never overhang open ground, so nothing can hide under them.
- The foundation faces that look onto lower ground read as the platform's front wall, the same cut-away look as the reference.

### 5. Stairs: two cells, flattened kit stairs
A flight is 2 cells in its climb direction and 1 cell (3 m) wide, made of two `stairs-stone` pieces side by side per cell, at scale (3, 1.5, 3).
- **Lower cell:** the stairs rise from 0 to 1.5 m.
- **Upper cell:** the stairs stand on a `wall-low` block (1.5 m) and rise to 3 m.
- That is a 27° slope over 6 m. The kit piece has 8 steps, so each step is 0.19 m high and 0.375 m deep, close to real stairs. That is under the player's 0.4 m step offset and well inside the 45° slope limits of the controller and the agent.
- **Collider:** one sloped `BoxCollider` per flight, from the foot to the raised floor.
- *Alternative:* uniform scale 3 at 45° over one cell. Rejected: 45° is exactly the controller's slope limit and the agent's, so the player would slide or stall and the bake would be unreliable. Raising both limits would change the player and every NavMesh.
- *Alternative:* `floor-stairs` tiles stacked on blocks (19°, 3 cells long). Rejected: they need odd 1.05 m foundations and leave visible gaps.

### 6. Railings
- A railing goes on every edge where a raised or stair cell meets a lower walkable cell, or void, other than the edge where a flight meets its raised floor or its foot.
- **Visuals:** kit `battlement` pieces, stone and 1.2 m high, set on the edge. They are checked in screenshots, with kit `fence` (1.5 m) as the fallback.
- **Collider:** one 6 m-high thin `BoxCollider` per straight run of railing. Jumps and dashes cannot clear it, and the NavMesh bake treats it as a wall.

### 7. Colliders are separate from visuals
- Each merged run of floor cells at the same height gets one `BoxCollider` (0.3 m thick, top at the floor).
- Each merged run of wall or pillar cells gets one `BoxCollider` reaching 6 m above the highest floor next to it, whatever the visual height. A jump cannot clear a low wall.
- Raised areas are walled off from the ground only by their foundations' colliders and the railings.
- Kit pieces themselves get no colliders. This follows `FortArena` and keeps the physics scene small: about 90 boxes instead of 700.

### 8. Navigation
- A `NavMeshSurface` on the `Dungeon` root collects physics colliders under `Dungeon/Generated/Colliders`, with the orcs' agent type.
- Foundations and railings rise more than the agent's 0.75 m climb, so the stairs are the only links between ground and raised NavMesh.
- The baked data is saved next to the scene (`Assets/Scenes/Dungeon/`).
- The agent settings are not changed.

### 9. Gate markers
`GateMarker` is a thin, data-only `MonoBehaviour` in `Game.Levels`: an ID and a width. It draws a line and its name with `OnDrawGizmos`, like `SpawnPoint`, and has no collider and no renderer.
- The builder places one per gate span, at the span's centre and at its floor height, facing along the passage.
- `room-encounters` will add gate behaviour on top of this.

### 10. Torches
- One `WallTorch` prefab is made from a copied arena torch (bracket, `TorchFlame`, point light with `LightFlicker`) and saved to `Assets/Prefabs/Environment/`.
- The builder puts it on the face of each `t` column that points to its floor neighbour (south first, then west), at that floor's torch height.
- Placement rule for the grid: at least 3 cells between torches along a wall, at least two per room and at least one per raised area, using the arena's light range.
- A check script lists, for every floor renderer, the torch lights whose range touches its bounds, and fails above 4. The same rule is checked by eye in the WebGL build.

### 11. Dressing
A few kit props go under `Dungeon/Dressing` by hand through MCP, against the walls so the fighting floor stays clear:
- stone stairs going up in the Entry (the way in);
- barrels and crates in the Guard hall and on its rampart;
- rubble and broken columns in the Crypt;
- fences as cell bars in the Prison.

They have no colliders, as in the arena. New props wait for the props pass.

### 12. Build list
`EditorBuildSettings.scenes` is set through the Unity API to `Dungeon`, then `FortArena`, then `SampleScene` (unchanged order after the dungeon).

## Risks / Trade-offs

- [Until `camera-floor-height` is applied, the player on a raised area sits about 2 m higher on screen than the camera expects, and can leave the screen near the top] → `camera-floor-height` is ordered before this change. The camera task here is blocked until it is applied.
- [Until `enemy-ai-levels` is applied, an enemy chasing a player on a raised area walks to the spot below instead of the stairs, and attacks through the floor] → No enemies are placed in this change. `room-encounters` must not put enemies near raised areas before `enemy-ai-levels`.
- [Running down the stairs, the player may hop. Descending 27° at 6 m/s needs about 3 m/s downward, but `PlayerMovement` presses down at only 2 m/s while grounded] → Task 3.5 checks it. If the player hops, fix it in a small player-movement change (stair snapping), not in the level.
- [Flattened stairs look squashed, or step heights are uneven] → Check in screenshots during 3.4. If they look wrong, use the kit `stairs-corner`/`stairs-wood` pieces at the same scale, or a 3-cell flight. Only the builder config changes.
- [The 3 x 3 m full-height pillars hide the player while they walk behind one (north-east of it)] → The ink outline and the hero's rim light still mark the edge. Check this in a screenshot. If it reads badly, change `P` to a low plinth (`wall-low`) with a kit `column` on top; that is a one-row change in the builder config.
- [6 m walls behind raised areas fill more of the screen at the top of the view] → It is the room's back wall, so it hides nothing walkable. The look pass can lower it to 4.5 m if it looks heavy.
- [The outer faces of low walls and foundations float over the void] → It matches the reference's cut-away look. The look pass can add cliff or rock skirts.
- [The moonlight makes no sense underground] → It is kept because the toon light/shade split needs a main light. The look pass decides its colour and strength.
- [Rebuilding deletes hand edits made inside `Dungeon/Generated`] → The builder logs what it replaced. The design and the ai-log say that hand edits belong in `Dungeon/Dressing`.
- [Too many torch lights on WebGL] → The check script in decision 10, plus a WebGL test build in the tasks.
- [Copying `FortArena` carries over objects the dungeon does not need] → The strip step lists what it deletes, and the console check plus the clean-console scenario catch leftovers that log.
- [Small for a Diablo-style level: about 15 s to walk from Entry to Sanctum] → Matches the slice's scope. The grid makes it cheap to grow later.

## Migration Plan

- The new scene sits beside the old one. `FortArena` is unchanged and stays in the build.
- Rollback: put `FortArena` first in the build list again.
