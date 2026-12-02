# Tasks

## 1. Wave data and validation (plain C#)

- [x] 1.1 Add `WavePlan` (delays + waves of entries with prefab key, point IDs, count) and its sanitizing step in `Scripts/Enemies/Waves/`; verify with EditMode tests that a missing prefab, count < 1 and negative delays produce errors naming wave number, entry number and field, and that invalid entries are dropped while valid ones stay
- [x] 1.2 Add `WaveSet` ScriptableObject (`CreateAssetMenu` "Game/Wave Set") with `Wave`/`WaveEntry` serializable types and `ToPlan`; verify with an EditMode test that builds a `WaveSet` in memory and checks the plan's prefab keys, counts and point IDs

## 2. Spawn placement (plain C#)

- [x] 2.1 Add `SpawnPlanner`: round-robin of each entry over its listed points, empty list = all points ordered by ID, unknown IDs ignored with an error, entry with no usable point skipped; verify with EditMode tests for the spec scenarios "Restricted entry", "Empty list uses every point", "Single point" and "Unknown spawn point"
- [x] 2.2 Add spreading of enemies that share a point in the same wave on a circle of the point's radius (k = 1 or radius 0 → on the point); verify with EditMode tests for "Two at one point", "Shared across entries", "Alone at a point" and "Zero radius" (distance from point and opposite sides)
- [x] 2.3 Detect duplicate spawn point IDs (first in order wins, error names the ID); verify with an EditMode test

## 3. Wave flow (plain C#)

- [x] 3.1 Add `WaveSequence` with first-wave delay, spawn callback, alive count, between-wave delay, `WaveStarted`/`WaveCleared`/`AllCleared` events and `CurrentWave`/`TotalWaves`; verify with EditMode tests: delayed start, zero delay starts on first tick, wave not cleared early, cleared on last death, next wave after the delay, all-cleared raised once and nothing spawned after, a wave that spawns 0 enemies clears immediately, report order for a 4-wave run, current wave 0 before start
- [x] 3.2 Add the disabled state for no plan / no waves / no points (no spawns, no events); verify with EditMode tests

## 4. Scene adapters

- [x] 4.1 Add `SpawnPoint` MonoBehaviour with `id`, `spreadRadius` and editor-only gizmo (wire disc + ID label); verify by placing one in a scratch scene that the disc and label show in the Scene view and nothing shows in the Game view
- [x] 4.2 Add `WaveSpawner` MonoBehaviour (wave set, spawn point array, NavMesh sample distance, optional parent, UnityEvents, logs) that builds the plan in `Awake`, ticks in `Update`, samples positions onto the NavMesh, instantiates prefabs and listens to `HealthComponent.Died`; verify it compiles with no console errors and that no `Find*`/`GetComponent` runs in `Update`
- [x] 4.3 Add the spawned-enemy tracker that reports an enemy destroyed without dying exactly once; verify with an EditMode test on the plain "gone once" logic and by reading the adapter
- [x] 4.4 Add a section on waves (data, logic, adapters, events) to `docs/architecture.md`; verify it names the new classes and links the spec

## 5. Arena setup (MCP tools only, console check after each change)

- [x] 5.1 Create `Assets/Data/Waves/FortArenaWaves.asset` with the example waves (first delay 2 s, between delay 3 s; wave 3 Destroyer from `North`, wave 4 Destroyers from `North`, `South`); verify in the Inspector
- [x] 5.2 Add spawn points `North`, `South`, `East`, `West` (radius 1 m) on the `FortArena` courtyard floor, each at least 10 m from the player start and on the NavMesh, and a `WaveSpawner` referencing them and the asset; verify with a console check and a Scene view screenshot

## 6. Integration check

- [x] 6.1 Run all EditMode tests and report the result
- [x] 6.2 Play `FortArena` through all four waves (or give the user exact steps): compositions, spawn points, delays and the "all waves cleared" log match the spec, with no errors or warnings in the console
- [x] 6.3 Append the task entry to `docs/ai-log.md` (what was done, what was corrected, what was uncertain)

## Workflow follow-up

- Archive the change once the user has reviewed and verified it in the editor.
