# Tasks

## 1. Summon timing (plain C#)

- [x] 1.1 Add `SummonQueue` in `Scripts/Enemies/Waves/`. Verify with EditMode tests:
  - a batch releases exactly when its summon time has passed, not before
  - a delta time of 0 (paused) does not advance it
  - a zero summon time releases on the next tick
  - two batches queued at different times release independently
  - `Clear()` drops pending items
- [x] 1.2 Add the `SummonConfig` ScriptableObject (`CreateAssetMenu` "Game/Summon Config") with a `Sanitize` step that produces `SummonTimings`. Verify with EditMode tests that:
  - negative times are reported, naming the field, and clamped to 0
  - a missing prefab or a radius ≤ 0 is reported and turns summoning off

## 2. Visuals

- [x] 2.1 Add the `Game/SummonCircle` shader: ring, inner ring, hexagram, rune dots, fire flicker, `_Progress`, `_Flash`, `_Alpha` and HDR `_Color`. Verify it compiles with no console errors.
- [x] 2.2 Add the `SummonCircle` MonoBehaviour (summoning → released → done; caches references; no collider). Verify it compiles and that no `Find*`/`GetComponent` runs in `Update`.
- [x] 2.3 Through MCP:
  - create `Art/Materials/VFX/SummonCircle.mat`
  - create `Art/VFX/SummonCircle.prefab` (quad, `SummonCircle`, ember `ParticleSystem` using the `SoftAdditive` material, `Ignore Raycast` layer)
  - create `Data/Waves/SummonConfig.asset` (0.8 s, 0.4 s, 1.0 m, the prefab)

  Verify with a console check and an isolated screenshot of the prefab at `_Progress` 0.5 and 1.

## 3. Spawner

- [x] 3.1 Change `WaveSpawner`:
  - place circles and queue spawns when a wave starts, then instantiate when the queue releases
  - fall back to immediate spawning, with one error, when the config is missing or invalid
  - release at once when the summon time is 0
  - clear pending spawns and circles in `OnDestroy`

  Verify that the existing `WaveSequence`/`SpawnPlanner` tests still pass.
- [x] 3.2 Add one paragraph on the summon to the waves section of `docs/architecture.md`.

## 4. Arena (MCP tools only, console check after the change)

- [x] 4.1 Assign `SummonConfig.asset` to the `FortArena` `WaveSpawner`. Verify with a console check.

## 5. Integration check

- [x] 5.1 Run all EditMode tests and report the result.
- [x] 5.2 Play `FortArena` (or give the user exact steps). Check:
  - circles appear 2 s in, and the enemies 0.8 s later, each on its circle
  - the circles flash and fade, and pause with the game
  - the player can walk over a circle
  - all four waves run with no errors or warnings
- [x] 5.3 Append the task entry to `docs/ai-log.md`.

## Workflow follow-up

- Archive the change once the user has reviewed and verified it in the editor.
