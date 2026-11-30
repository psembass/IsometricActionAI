# Design

## Grid and scale
Kit pieces are 1 x 1 m (walls 1 m high, battlement 0.4 m). Every piece is placed at uniform scale 3 (scale 1 looked too small next to the 2 m player; scale 4 stretched the 64 x 64 px textures too much). The courtyard is 8 x 8 floor pieces of 3 m (24 x 24 m, -12..12), all with the same orientation because the floor texture already looks like bricks. A one-cell-thick wall ring (centres at +-13.5 m) is 1 block (3 m) high plus a battlement; four towers (base, tower, edge) stand at the corners, a 2-cell-deep house with `roof-side` pieces runs along the west side, and a stone apron (`floor-flat`) plus a ring of `water` surround the fort. Inside the courtyard: two market stalls (`structure`), prop clusters, a pinwheel of four `wall-low` cover blocks, fences, columns, rubble, stairs and two scaffolds. The arena root sits at y = -0.15 so the 0.15 m floor top is at y = 0.

## Construction
Pieces are instantiated as prefab instances of the kit FBX files (no new prefabs, no kit file is modified), grouped under `Arena/Floor`, `Arena/Walls`, `Arena/Buildings`, `Arena/Props`, `Arena/Nature`. They are tiled by script-execute / RQL through the Unity MCP, one piece per cell with a Y rotation. A rotation convention is checked against a screenshot first, because the kit's pieces have a front side.

## Collision and navigation
- Walls get a few `BoxCollider`s on `Arena/Colliders` (one per wall side, not per piece), 9 m high. Solid props (crates, barrels, cover blocks, fences, columns) get box colliders from their bounds; rubble and decoration do not.
- The floor gets a single large collider (like the existing `Plane`), and `NavMeshSurface` is added to the `Arena` root with the floor as its source, then baked. The agent radius matches the orcs' `NavMeshAgent` setting.
- Props are decoration. Anything inside the courtyard is on its edge.

## Camera occlusion
The camera is orthographic and isometric at 45 degrees. The 4.2 m walls on the camera side did not hide the player in test renders. All pieces are marked Batching Static; further optimisation (mesh combining, culling inner wall blocks) is left for later.
