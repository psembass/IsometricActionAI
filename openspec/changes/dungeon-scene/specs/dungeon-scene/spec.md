# Spec Delta

## Purpose

Defines the dungeon level: its rooms, raised areas, staircases and passages, how big they are, how characters are kept inside and on their level, how enemies can move through it, how it reads from the isometric camera, how it is lit, and how it is played and restarted.

Scenarios below use the area names and sizes from this spec.
- Sizes are walkable floor, measured inside walls and railings on the ground plane.
- North is +Z and east is +X. The camera looks north-east, so an area's south and west sides are on the camera side.
- **Ground** is the floor at height 0. **Raised** is the floor 3 m above it.

## ADDED Requirements

### Requirement: The dungeon has six rooms
The scene `Dungeon` SHALL contain these rooms, each at least the given walkable size:

| Room | Ground | Raised area |
|---|---|---|
| Entry | 12 x 12 m | — |
| Guard hall | 18 x 12 m | rampart, 6 x 12 m |
| Great hall | 24 x 24 m | gallery, 24 x 6 m |
| Crypt | 15 x 15 m | — |
| Prison | 9 x 15 m | walkway, 6 x 15 m |
| Sanctum | — | 18 x 15 m, all raised |

#### Scenario: Great hall size
- **WHEN** the scene is opened
- **THEN** the Great hall's ground floor spans at least 24 m in both horizontal directions, with its staircases inside that area, and its gallery is at least 24 m by 6 m

### Requirement: Rooms are joined only by the planned passages
Passages at least 6 m wide SHALL join:
- Entry to Guard hall;
- Guard hall to Great hall;
- Great hall to Crypt and to Prison, at ground level;
- the Great hall's gallery to the Sanctum, at raised level.

No other connection between rooms SHALL exist.

#### Scenario: Only the planned connections
- **WHEN** the player walks from Entry
- **THEN** the player can reach every room, the only way into the Crypt or Prison is through the Great hall, and the only way into the Sanctum is through the Great hall's gallery

### Requirement: Raised areas are reached only by staircases
Each raised area SHALL be joined to the ground of its room by at least one staircase, at least 3 m wide, climbing 3 m over at least 6 m of run.
- Guard hall rampart: one staircase.
- Great hall gallery: two staircases, one in each north corner.
- Prison walkway: one staircase.
- Sanctum: none of its own; it is reached through the gallery.

Staircases SHALL climb toward the north or east, so their steps face the camera.

#### Scenario: Walk up and down
- **WHEN** the player runs up a staircase onto a raised area and back down
- **THEN** the player moves at normal running speed on the stairs without sliding back, and is grounded on the raised floor at 3 m

#### Scenario: Stairs face the camera
- **WHEN** a staircase is viewed from the game camera
- **THEN** its steps are visible and not hidden behind its own side or a wall

### Requirement: Nobody leaves a raised area except by its stairs
Every open edge of a raised area or staircase that is not where a staircase meets it SHALL have a railing. A railing SHALL stop characters walking, dashing or jumping over it. A character on the ground SHALL NOT be able to jump or dash onto a raised area.

#### Scenario: Dash at the railing
- **WHEN** the player dashes or jumps into the gallery's railing
- **THEN** the player is stopped and stays on the gallery

#### Scenario: Jump from below
- **WHEN** the player stands on the ground at the foot of the gallery and jumps toward it
- **THEN** the player lands back on the ground

#### Scenario: Stair side
- **WHEN** the player dashes sideways off the middle of a staircase
- **THEN** the player is stopped and stays on the staircase

### Requirement: The player starts in the Entry
When the scene starts, the player SHALL stand on the Entry's floor at full HP.

#### Scenario: Start position
- **WHEN** Play mode starts in `Dungeon`
- **THEN** the player stands in the Entry and the camera shows the player in its first rendered frame

### Requirement: Characters cannot leave the dungeon
Walls, pillars, railings and the dungeon's edge SHALL stop characters walking, dashing or jumping out of the rooms, passages, staircases and raised areas. That includes walls lower than the player.

#### Scenario: Wall
- **WHEN** the player walks, dashes or jumps into a wall
- **THEN** the player is stopped and stays inside the room

#### Scenario: Faded wall
- **WHEN** the player dashes into a camera-side wall that is faded out around them
- **THEN** the player is stopped and stays inside the room

### Requirement: Walls are one height and fade where they hide the player
Every wall SHALL rise 3 m above the highest walkable floor next to it, so wall tops step only where the floor itself changes height. Pillars are not covered by this rule.
- Where a wall stands between the camera and the player, the part of it around the player SHALL fade out, so the player stays visible. Floors, props and railings SHALL NOT fade.
- Railings SHALL be no higher than 1.5 m above their floor, and SHALL be open bars that the floor and characters behind them show through.

#### Scenario: Against the south wall
- **WHEN** the player stands against the south wall of the Great hall
- **THEN** the wall fades out around the player, the player's full body is visible in the game view, and the rest of the wall stays solid

#### Scenario: On the gallery
- **WHEN** the player stands against the gallery's railing
- **THEN** the player's full body is visible in the game view

#### Scenario: Through the railing
- **WHEN** a railing is viewed from the game camera
- **THEN** the floor, walls and characters behind it show through the gaps between its bars, and no solid colour fills the gaps

#### Scenario: One wall height
- **WHEN** the scene is viewed from the game camera
- **THEN** every wall stands 3 m above the floor next to it, on every side of every area, and railings stand 1.5 m or less

#### Scenario: No fade away from the player
- **WHEN** the player stands in the middle of a room
- **THEN** no wall shows a faded part

### Requirement: Enemies can navigate the whole dungeon
The floor of every room, passage, staircase and raised area SHALL be baked into one connected NavMesh, so that a `NavMeshAgent` placed anywhere on it can reach any other point on it. The only connections between ground and raised NavMesh SHALL be the staircases. Pillars, walls and railings SHALL be cut out of the NavMesh.

#### Scenario: Path across the dungeon
- **WHEN** an orc enemy is placed in the Entry and the target point is in the Sanctum
- **THEN** a complete path exists, and it climbs one of the Great hall's staircases

#### Scenario: Pillars block paths
- **WHEN** a path is queried through a Great hall pillar
- **THEN** the path goes around the pillar

#### Scenario: No shortcut over a railing
- **WHEN** a path is queried from the ground just below the gallery to the gallery just above it
- **THEN** the path goes by a staircase

### Requirement: Gate positions are marked
The scene SHALL contain four gate markers. `Hall_South`, `Hall_West` and `Hall_East` SHALL sit on the ground where their passages meet the Great hall. `Sanctum` SHALL sit on the raised level where the Sanctum passage meets the gallery.
- Each marker SHALL span its passage's width and be drawn with its name in the Scene view.
- It SHALL NOT be visible in the game view.
- It SHALL NOT block movement or navigation.

#### Scenario: Visible while editing
- **WHEN** the `Dungeon` scene is open in the editor with gizmos on
- **THEN** each gate marker shows its width and its name, at the height of its floor

#### Scenario: Open in play
- **WHEN** the player walks through the Sanctum passage in Play mode
- **THEN** nothing is drawn at the marker and nothing stops the player

### Requirement: The dungeon is lit by torches in the dark
Everything outside the dungeon's walls SHALL show a near-black clear colour. Every room SHALL have at least two torches with flickering warm light on its full-height walls, and every raised area SHALL be lit by at least one. Torches SHALL be spaced so that no floor tile is lit by more than four torches.

#### Scenario: Torch-lit rooms
- **WHEN** the camera frames any room or raised area
- **THEN** lit torches are on its walls

#### Scenario: WebGL light limit
- **WHEN** the WebGL build is played through every room
- **THEN** no floor tile goes dark or flickers on and off because it is touched by too many lights

### Requirement: Torches are the main light
The moonlight and ambient light SHALL be dim, and the dungeon SHALL use its own darker post-processing profile, so that floor between torches reads as dark and floor near a torch as a warm pool of light. The player SHALL stay readable on unlit floor. The lighting and post-processing of `FortArena` SHALL NOT change.

#### Scenario: Pools of light
- **WHEN** the camera frames the Great hall
- **THEN** the floor next to its torches is clearly brighter and warmer than the floor between them, and the player can be told apart from the floor anywhere in the hall

#### Scenario: The arena keeps its look
- **WHEN** `FortArena` is opened after the dungeon's lighting is set
- **THEN** its moonlight, ambient light, clear colour and post-processing profile are the same as before

### Requirement: The dungeon is built from the two kits and project assets
All visible geometry SHALL come from the Kenney Retro Fantasy Kit or the VagrantFree pack (both under `Assets/Art/Thirdparty/`), plus the walls the builder generates with the VagrantFree texture and the project's torch flame and lights.
- Scale: Kenney pieces 3, except stairs (3, 1.5, 3). VagrantFree floor tiles 1.5, so its 2 m module fills a 3 m cell; its props 1, their own size.
- No primitives SHALL be visible.

#### Scenario: Only kit pieces
- **WHEN** the visible renderers in the scene are listed
- **THEN** every one is a Kenney piece at scale 3, a stair piece at scale (3, 1.5, 3), a VagrantFree floor tile at scale 1.5 or prop at scale 1, a generated wall, or a part of a torch, and every material uses `Game/ToonLit`

#### Scenario: Textured VagrantFree pieces
- **WHEN** a VagrantFree floor tile or prop is viewed from the game camera
- **THEN** it shows its stone, wood or metal texture from the atlas, not a flat grey

### Requirement: Every piece uses a toon material
Every piece SHALL use a `Game/ToonLit` material. The only new materials SHALL be `Vagrant_Atlas`, for the VagrantFree atlas, `Vagrant_Floor`, the same atlas without alpha clipping for floor tiles, and `Vagrant_Wall`, the same atlas with the wall fade on.

#### Scenario: Toon materials only
- **WHEN** the materials of every renderer under `Dungeon` are listed
- **THEN** each uses `Game/ToonLit`, and only the walls use `Vagrant_Wall`

#### Scenario: Whole floors from far away
- **WHEN** the dungeon is viewed from much farther away than the game camera, or in a small window
- **THEN** every floor tile is drawn, with no holes where the background shows through

### Requirement: Walls, pillars and railings are slim
- Every side of a wall cell that faces walkable floor SHALL be a 0.5 m thick slab set against that floor, and every corner where floor touches the cell only diagonally SHALL be a 0.5 m post. No wall SHALL fill its whole 3 m cell; between rooms, the space behind the slabs is left dark.
- Pillars SHALL be the kit's `column` piece, no more than 1 m wide.
- Railings SHALL be the kit's `fence` piece. The dungeon SHALL have no castle battlements.

#### Scenario: Thin outer walls
- **WHEN** the Entry is viewed from the game camera
- **THEN** its outer walls are 0.5 m thick, the floor runs right up to each wall's face, and no gap shows between wall pieces along a wall or at a corner

#### Scenario: Slender pillars
- **WHEN** the Great hall is viewed from the game camera
- **THEN** each pillar is a kit column no more than 1 m wide, and characters can walk around it within its 3 m cell

### Requirement: Walls are generated with the pack's stone
Walls SHALL be closed boxes the builder generates, textured with stone from the VagrantFree atlas at the pack's own texture scale, not stretched, on walls of any height.

#### Scenario: Stone on a tall wall
- **WHEN** a 6 m wall next to a raised area is viewed from the game camera
- **THEN** its stone blocks are the same size as on a 3 m wall, and no face shows through to the inside of the box

### Requirement: The dungeon plays like the arena
The scene SHALL have the player HUD, the follow camera with level bounds that cover the whole dungeon, and the death end screen.
- Play again SHALL reload `Dungeon`.
- With no enemies in this scene, it SHALL show no victory screen.
- It SHALL log no errors or warnings in Play mode.

#### Scenario: Restart after death
- **WHEN** the player dies in the dungeon and Play again is chosen
- **THEN** `Dungeon` reloads with the player in the Entry at full HP

#### Scenario: Clean console
- **WHEN** Play mode starts in `Dungeon` and the player walks through every room and raised area
- **THEN** no error or warning is logged and no victory screen appears

#### Scenario: Camera reaches every area
- **WHEN** the player stands in any corner of any room or raised area
- **THEN** the player is on screen

### Requirement: The dungeon is the first scene of the build
`Dungeon` SHALL be the first scene in the build settings, so that the build starts in it. `FortArena` SHALL stay in the build list after it.

#### Scenario: Build starts in the dungeon
- **WHEN** the WebGL build is opened
- **THEN** the player starts in the dungeon's Entry
