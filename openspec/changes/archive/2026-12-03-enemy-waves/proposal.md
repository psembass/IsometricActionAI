# Proposal

## Why

The arena currently has no enemies in it: Orc Assassin and Orc Destroyer exist only as prefabs. The game mode in `docs/design-doc.md` is "enemies arrive in waves", and milestone M8 needs a wave spawner. A designer must be able to author and retune the waves (which orcs, how many, from where) in the Unity editor without touching code.

## What Changes

- Add a designer-editable **wave set** asset: an ordered list of waves, each a list of entries "enemy prefab x count, from these spawn points".
- Add **spawn points** placed in the scene, each with a designer-chosen ID and an optional spread radius, drawn as gizmos with their ID in the Scene view.
- Add a **wave spawner** in the scene that:
  - starts wave 1 a designer-editable delay after Play mode starts,
  - spawns every enemy of the wave at once on its entry's spawn points (cycling through the listed points, spread around a point when several enemies share it, placed on the NavMesh),
  - treats a wave as cleared when every enemy spawned in it has died,
  - starts the next wave a designer-editable delay after a wave is cleared,
  - raises "wave started", "wave cleared" and "all waves cleared" notifications (C# events and Inspector UnityEvents) and logs them.
- Validate the wave set and the spawn setup, reporting errors that name the wave, entry and field, and keep running with what is valid.
- Set up `FortArena` with spawn points, a spawner and an example wave set: 3 Assassins; 5 Assassins; 3 Assassins + 1 Destroyer; 4 Assassins + 2 Destroyers.

Out of scope (later changes): win message and restart after the last wave, losing on player death, a wave counter in the HUD, per-enemy spawn timing, looping or endless waves, spawn VFX.

## Capabilities

### New Capabilities
- `enemy-waves`: how enemy waves are authored, where and when their enemies appear, when a wave counts as cleared, how the run moves from wave to wave, what it reports, and how invalid wave data is handled.

### Modified Capabilities
None. Spawned orcs follow `enemy-ai`, `enemy-death` and the other enemy specs unchanged; the AI already finds the player through its registry, so spawned enemies need no extra wiring.

## Impact

- New code in `game/Assets/Scripts/Enemies/Waves/` (namespace `Game.Enemies.Waves`): plain C# wave sequence and spawn placement logic, a `WaveSet` ScriptableObject, thin `SpawnPoint` and `WaveSpawner` MonoBehaviours.
- New EditMode tests in `game/Assets/Tests/EditMode/Enemies/Waves/`.
- New asset `game/Assets/Data/Waves/FortArenaWaves.asset`.
- Scene `FortArena`: new spawner and spawn point objects (added through MCP tools).
- `docs/architecture.md` gains a short section on waves; `docs/ai-log.md` gets an entry.
- No new packages.
