# Tasks

Rules: scene edits go through the Unity MCP tools only (never YAML), each followed by a console check. Before apply starts, list files and get approval (AGENTS.md).

## 1. Scene
- [x] 1.1 Create `Assets/Scenes/FortArena.unity` with the Player, camera, light, HUD and EventSystem like `SampleScene`. Verify: opens, no console errors, Player visible.
- [x] 1.2 Courtyard floor 24 x 24 m with kit floor pieces and a floor collider. Verify: Player stands on it.
- [x] 1.3 Wall ring, towers, gate gap with colliders. Verify: Player cannot walk out of the courtyard.
- [x] 1.4 House block, scaffolds, stairs, props, trees, outer ground. Verify: screenshot resembles the concept images.
- [ ] 1.5 NavMesh bake (baked, path query passes; Play-mode check open). Verify: an orc dropped in the courtyard walks to the Player.
- [x] 1.6 One empty `EnemySpawns/SpawnPoint_01` marker on the NavMesh, to be copied and moved by hand. Verify: it shows in the Hierarchy and as a coloured label in the Scene view.

## 2. Docs
- [x] 2.1 `docs/assets.md` entry for the Kenney kit. `docs/ai-log.md` entry.
