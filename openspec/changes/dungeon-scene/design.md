# Design

## Context

- `FortArena` was built by tiling kit FBX pieces one by one through MCP `script-execute` (see the archived `fort-arena-scene` change). Its Player, camera, HUD, end screen, post volume, moonlight and torches are plain scene objects, not prefabs, and their references to each other are wired in the scene.
- Kit piece sizes, in kit units (× 3 in the scene):
  - `wall` is a 1 x 1 x 1 block and `wall-low` a 1 x 0.5 x 1 block.
  - `floor` is a 1 x 1 tile, 0.05 thick.
  - `stairs-stone` is 0.5 wide and rises 1 over a run of 1, so it is 45° at any uniform scale.
  - `battlement` is a 0.4-high parapet that sits on the outer edge of a cell. It is not used: battlements belong on castle walls, not in a dungeon (owner feedback).
  - `wall-half` is a 1 x 1 block cut to half thickness: 0.5 thick on its local -X side. There is no half-thickness `wall-low`.
  - `column` is a 0.2 x 1 x 0.2 post.
  - `fence` is a 1 x 0.5 iron-bar panel, modelled as a double-sided plane. Its texture has an alpha channel for the gaps between the bars.
- The VagrantFree pack (`Assets/Art/Thirdparty/VagrantFree`, by Sherbakov, free for commercial use) is a low-poly pack on a 2 m module, with one 1024 × 1024 texture atlas, `VagrantLikeAssetPAck.png`. Its pieces were split from one Blender file into FBX by `export_fbx.py`.
  - All of its models import with a plain URP Lit material that has no texture. Their UVs point into the atlas.
  - Pivots sit on a corner of each piece, not its centre.
  - `FloorTile_2x2_*` (18 variants) are 2 x 2 m flat tiles.
  - The `WallSeg_*` chunks are single-sided flat panels cut from the pack's `Location00` set piece, so they are not used: from the isometric camera they would show their backs or read paper-thin.
- The `Game/ToonLit` shader lights a surface as `albedo × (ambient + lerp(_ShadowColor, mainLight.color, lit))`, plus banded torch lights. `_ShadowColor` is a fixed colour on each material and does not scale with the main light. So dimming the moonlight below the shadow colour would make lit faces darker than shaded ones. The kit materials are shared with `FortArena`.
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
- A full look pass: new materials, fog, rock skirts under the outer walls. The dungeon only gets its own darker lighting (decision 13).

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
| `P` | pillar: a kit column in the middle of a ground-floor cell (decision 12a) |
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

### 3. Wall heights: one height above the floor
Every wall column rises `WallRise` (3 m) above the highest walkable cell among its 8 neighbours; stairs count as raised. A wall with no walkable neighbour is 3 m. Pillars are always 3 m.

| Wall | Height |
|---|---|
| Around a ground area | 3 m |
| Next to a raised area or stairs | 6 m |

- Wall tops therefore step only where the floor steps (owner feedback on the second build).
- *Superseded:* the first build lowered walls on the camera side (floor directly east, north or north-east of the wall) to 1.5 m, so they never hid the player. Rooms then showed a 3 m back wall dropping to 1.5 m at every corner, and the owner found the changing heights restless. Camera-side walls now keep the full height and fade out around the player instead (decision 15).

### 3a. Walls are generated thin boxes
Kit walls looked too thick: first 3 m blocks, then 1.5 m `wall-half` pieces (owner feedback, twice). Neither kit has a closed thin wall. VagrantFree's wall pieces are one-sided panels, and its `Wall_Thin_3x2` is an open, inside-out shell. So the builder generates the walls as closed boxes textured from the VagrantFree atlas.

A plain C# rule (`WallPieceRule`) lists each wall cell's pieces from its eight neighbours:
- **Slab:** one per direct neighbour that is walkable floor. A box `WallThickness` (0.5 m) deep, against that floor. North and south slabs span the cell; an east or west slab is shortened by the thickness at an end where the same cell has a north or south slab, so the two never overlap.
- **Post:** one per diagonal neighbour that is walkable when neither direct neighbour beside it is: a room's outer corner. A 0.5 x 0.5 m box in that corner of the cell, where the two slabs of the neighbouring cells meet.
- **Nothing** else. A wall cell with no floor next to it draws nothing, and two rooms side by side show their two slabs with darkness between them, like the outer walls over the void.
- *Superseded:* the first version kept full 3 m blocks for door jambs, walls backed by other walls and walls with no floor near them. The owner still found those thick (second feedback round).

Every box stands from just below the ground floor (`FoundationDrop`) to the wall's height (decision 3).
- **Mesh:** `AtlasBoxMesh` (plain C#, `Game.Levels`) builds a closed box of any size. Each face is split into tiles no larger than the texture's world size, and each tile maps a crop of one atlas rectangle, so the stone keeps the pack's scale on any wall height instead of stretching. The atlas cannot wrap, which is why faces are tiled in geometry.
- **Texture:** the config holds the atlas rectangle and world size for the side faces and for the top, picked from the pack's own wall and slab textures by screenshot.
- **Assets:** the builder writes one mesh per box size into `Assets/Scenes/Dungeon/DungeonWallMeshes.asset` and reuses it. The meshes use `Vagrant_Wall.mat` (decision 15).

Colliders do not change: they still fill the whole cell, including cells that draw nothing, so the thin visuals never let a character into the space behind them.
- *Alternative:* two `Wall_Panel_4x5` panels back to back with a cap. Rejected: the panels must be squeezed to 3 m, and corners and tops need extra pieces.
- *Alternative:* scale a Kenney wall to 0.5 m. Rejected: it squeezes the brick texture on the top face and keeps the Kenney style the owner wanted to move away from.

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
- **Visuals:** one kit `fence` per railing edge, 3 m wide and 1.5 m high, standing just inside the edge at the floor height of the raised or stair cell. On a stair's upper cell it stands at half the raised height, as before.
  - The first apply used `battlement` pieces. The owner rejected them: a castle parapet has no use in a dungeon.
  - The fence is a double-sided plane, so its turn only has to follow the edge.
  - Fences cast no shadow: the moonlight through their bars and rings drew a row of pale ovals on the floor below.
  - `Kenney_fence.mat` gets alpha clipping turned on (`_AlphaClip` on, cutoff 0.5). Before this, the fence texture's gaps drew as a solid colour. The ToonLit shadow and depth passes already respect the same keyword, so shadows and the ink outline follow the bars. `FortArena` uses no piece with this material.
- **Collider:** one 6 m-high thin `BoxCollider` per straight run of railing. Jumps and dashes cannot clear it, and the NavMesh bake treats it as a wall.

### 7. Colliders are separate from visuals
- Each merged run of floor cells at the same height gets one `BoxCollider` (0.3 m thick, top at the floor).
- Each merged run of wall cells gets one `BoxCollider` reaching 6 m above the highest floor next to it, whatever the visual height. A jump cannot clear a low wall.
- Each pillar gets its own square `BoxCollider`, `PillarColliderWidth` wide (0.9 m), 6 m above its floor. It is slightly wider than the 0.6 m kit column, so a character's edge does not clip into it.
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
A few props go under `Dungeon/Dressing` by hand through MCP, against the walls so the fighting floor stays clear:
- barrels and crates in the Guard hall and on its rampart;
- rubble and broken columns in the Crypt;
- fences as cell bars in the Prison.

They have no colliders, as in the arena.
- *As applied, after owner feedback:* the props come from VagrantFree (decision 14) where it has one: barrels, crates, sacks, candles, vases, a cabinet, and rubble decals and broken slabs on the floor. Kenney's broken columns and fences stay where the pack has nothing like them.
- The owner removed the Entry's stone stairs prop.
- New Hunyuan models still wait for the props pass.

### 12a. Pillars are kit columns
Pillars were 3 x 3 m wall blocks, which the owner found too big. Each `P` cell is now one kit `column` at scale 3: 0.6 m wide and 3 m tall, standing in the middle of its cell on the ground floor. The rest of the cell is open floor: it gets a floor tile, and its floor collider merges with the ground around it.

### 12. Build list
`EditorBuildSettings.scenes` is set through the Unity API to `Dungeon`, then `FortArena`, then `SampleScene` (unchanged order after the dungeon).

### 13. Dungeon lighting: dark, with torches as the main light
The first look was too light (owner feedback): it used the arena's moonlight, ambient light and post-processing.
- The dungeon gets its own volume profile, `Assets/Settings/DungeonVolumeProfile.asset`, copied from the arena's and darkened:
  - lower post exposure;
  - more contrast;
  - a little less saturation;
  - a stronger, near-black vignette.

  Lowering exposure darkens everything, including the toon shadow colour, which no light setting can reach (see Context).
- In the `Dungeon` scene only:
  - The moonlight stays a little brighter than the materials' shadow colour, so lit faces stay brighter than shaded ones.
  - Ambient light and the clear colour go close to black.
- The `WallTorch` prefab's light gets a higher intensity, so torch pools stay bright after the lower exposure. Its range stays 9 m, so the light-count check (decision 10) still holds. The prefab is used only by the dungeon.
- `FortArena` keeps its own profile, lights and settings.
- The values are tuned against game-camera screenshots, and the player is checked on unlit floor.
- *Alternative:* darker `_ShadowColor` on dungeon-only copies of the kit materials. Rejected for now: it doubles the materials, which goes against "no new materials", for something post-processing can do.

### 14. Mixing in the VagrantFree pack
The owner added the pack as a more stylized option, to be used where it makes the level look and feel better, not as a full replacement. Compared with the reference images (`docs/art/Dungeon.webp`, `Dungeon_2.webp`: grey block walls, worn flagstones, warm torch pools, clutter along the walls):
- **Floors:** one VagrantFree `FloorTile_2x2_*` per cell, at scale 1.5. The variant and a quarter turn come from the seed. Its worn flagstones are closer to the reference than Kenney's plain tiles.
  - The tile is a flat plane at the floor top. A raised cell's foundation block sits `FoundationDrop` (2 cm) lower, so the two top faces do not fight. The 15 cm drop of the Kenney tile would leave a visible gap at the platform's edge.
  - The builder places every piece by its mesh bounds, not its pivot, so the corner pivots do not matter.
- **Walls** are generated boxes with the pack's stone texture (decision 3a). **Foundations, pillars, railings and stairs stay Kenney** (decisions 4, 6, 12a).
- **Props:** from the pack (decision 11), at scale 1. At 1.5 a barrel would stand 2.3 m, taller than the 2 m player; at 1 the pack's props are already at a believable size.
- **Material:** one new material, `Assets/Art/Materials/Toon/Vagrant_Atlas.mat`, using `Game/ToonLit` with the atlas as its base map and alpha clipping on for the rubble decals.
  - Floor tiles get `Vagrant_Floor.mat`, the same material with alpha clipping off, set by the builder (`floorMaterial` in the config). With clipping on, a tile drawn small samples a smaller mip, where the atlas's transparent areas lower the alpha, and whole tiles were cut out from far away. Floor tiles are opaque everywhere, so they lose nothing.
  - Every VagrantFree model's import settings remap its two embedded materials (`basecolor`, `basecolorProp`) to it. Hand-placed props then get it with nothing else to set.
  - This changes only the pack's `.meta` files.
- *Check:* game-camera screenshots compare Kenney walls on Vagrant floors. If the two styles clash, the floor goes back to Kenney: that is one field in the builder config.
- *Alternative:* `Block_1m` cubes at scale 1.5 for walls. Kept as a later option: it means about 2,500 small pieces, and the owner asked for a mix, not a swap.

### 15. Walls fade where they hide the player
With 3 m walls on every side (decision 3), a camera-side wall can hide the player. The part of the wall around the player fades out with an ordered dither, so the rest of the wall stays solid and nothing is sorted as transparent.
- **Shader:** `Game/ToonLit` gets an optional feature, `_OCCLUSION_FADE`, set by the material toggle `Occlusion Fade` and off by default. With it on, a fragment is discarded by a 4 x 4 dither when it is:
  - on the camera side of the fade centre, by more than `FadeMargin` along the view direction, and
  - within `FadeRadius` of the line from the camera through the fade centre. The edge softens over `FadeSoftness`.
- **Passes:** the forward, depth and depth-normals passes apply it, so the ink outline (which reads depth and normals) leaves no line around the hole. The shadow caster does not, so the wall's shadow stays whole.
- **Centre:** `OcclusionFadeCenter`, a thin `MonoBehaviour` on the main camera, sets global shader values each frame: the target's position plus an offset (the player's chest), and the radius, softness and margin from serialized fields. When it is disabled, the radius is 0 and nothing fades. The maths is in a plain C# class, `OcclusionFade`, with EditMode tests; the shader mirrors it.
- **Material:** only `Vagrant_Wall.mat`, a copy of `Vagrant_Atlas` with the fade on and alpha clipping off, turns it on. Floors, props, railings, foundations, and every `FortArena` material are never cut.
- *Alternative:* fade whole wall renderers to transparent. Rejected: a wall run is long, so the whole run would vanish, and transparent walls sort badly against the outline pass.
- *Alternative:* keep camera-side walls at 1.5 m (the first build). Rejected by the owner (decision 3).

## Risks / Trade-offs

- [Until `camera-floor-height` is applied, the player on a raised area sits about 2 m higher on screen than the camera expects, and can leave the screen near the top] → `camera-floor-height` is ordered before this change. The camera task here is blocked until it is applied.
- [Until `enemy-ai-levels` is applied, an enemy chasing a player on a raised area walks to the spot below instead of the stairs, and attacks through the floor] → No enemies are placed in this change. `room-encounters` must not put enemies near raised areas before `enemy-ai-levels`.
- [Running down the stairs, the player may hop. Descending 27° at 6 m/s needs about 3 m/s downward, but `PlayerMovement` presses down at only 2 m/s while grounded] → Task 3.5 checks it. If the player hops, fix it in a small player-movement change (stair snapping), not in the level.
- [Flattened stairs look squashed, or step heights are uneven] → Check in screenshots during 3.4. If they look wrong, use the kit `stairs-corner`/`stairs-wood` pieces at the same scale, or a 3-cell flight. Only the builder config changes.
- [The fade cuts a hole in a wall that does not actually hide the player, such as a low part of a wall beside them] → The cut is only on the camera side of the player and within the fade radius of their line of sight, so it appears only where the wall would cover them. Check in screenshots.
- [A Kenney foundation block or a pillar hides the player, and it does not fade] → Raised areas sit north of the ground they face, so their foundations are not between the camera and that ground. Pillars are 0.6 m wide. Check in screenshots.
- [Turning on alpha clipping for the shared `Kenney_fence.mat` changes every kit piece that uses it] → Checked: no scene or prefab outside the dungeon uses a piece with this material.
- [Too dark to read the fight] → The player's rim light and ink outline mark their edges. The screenshots check the player on unlit floor. Exposure is one value in the profile.
- [6 m walls next to raised areas fill more of the screen] → On the camera side they fade around the player. The look pass can lower `WallRise` if the dungeon looks heavy.
- [The outer faces of walls and foundations float over the void] → It matches the reference's cut-away look. The look pass can add cliff or rock skirts.
- [The moonlight makes no sense underground] → It is kept because the toon light/shade split needs a main light. Decision 13 dims it as far as the shadow colour allows.
- [Rebuilding deletes hand edits made inside `Dungeon/Generated`] → The builder logs what it replaced. The design and the ai-log say that hand edits belong in `Dungeon/Dressing`.
- [Too many torch lights on WebGL] → The check script in decision 10, plus a WebGL test build in the tasks.
- [Copying `FortArena` carries over objects the dungeon does not need] → The strip step lists what it deletes, and the console check plus the clean-console scenario catch leftovers that log.
- [Small for a Diablo-style level: about 15 s to walk from Entry to Sanctum] → Matches the slice's scope. The grid makes it cheap to grow later.

## Migration Plan

- The new scene sits beside the old one. `FortArena` is unchanged and stays in the build.
- Rollback: put `FortArena` first in the build list again.
