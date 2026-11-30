# Proposal

## Why

The game has only a bare test plane (`SampleScene`). The wave loop (M8) needs a real arena with a clear boundary, big enough for a fight with 10-15 enemies at once. The project owner supplied two concept images of a walled fortress courtyard (house block with green roofs, stone walls with battlements, corner towers, wooden scaffolds, crates and barrels on a stone-and-dirt floor) and the CC0 Kenney Retro Fantasy Kit to build it from.

## What Changes

- **New scene `FortArena`** (`Assets/Scenes/FortArena.unity`), built only from pieces of `Assets/Art/Thirdparty/kenney-retro-fantasy-kit`. `SampleScene` is not changed.
- **Scale.** The kit is modelled on a 1 m grid and its textures are only 64 x 64 px, so scaling pieces up softens them. At scale 1 everything looked too small next to the 2 m player, so every piece is placed at **uniform scale 3** (3 m cells, 3 m wall blocks).
- **Courtyard** of 6 x 6 cells = **24 x 24 m** of walkable stone/dirt floor, enclosed by a wall ring.
- **Fortress dressing** after the concept images: corner towers, a gate gap, a house block with roofs on one side, wooden scaffolds and stairs on the others, crates, barrels, rubble, trees and a stone apron and a ring of water outside the walls (the kit has no grass). Nothing outside the kit is used: no primitives, no custom materials, no decals.
- **Collision and navigation.** Invisible box colliders on the wall ring keep characters inside. The courtyard floor gets a `NavMeshSurface` so enemies can path on it. Props are kept near the walls and have no colliders (they are only 0.3-0.6 m), so they leave the middle free to fight in.
- **Player start and camera** set up like `SampleScene` (orthographic isometric camera, directional light). The Player prefab/object, HUD and EventSystem are copied from `SampleScene` so the scene is playable. No enemies are placed.
- **Docs.** The kit is added to `docs/assets.md` (CC0, source, tool).

Out of scope: spawning enemies, waves, level transitions, lighting bakes, post-processing, new scripts, making the dressing walkable (the wall walk and scaffolds are decoration only).

## Capabilities

### New Capabilities
- `arena-scene`: the fortress arena scene, its size, boundary, navigation, props and contents.
