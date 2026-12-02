# Design

## Context

- See proposal.md - Why. Requirements are in `specs/enemy-waves/spec.md`.
- Every feature follows the logic / adapter / config split in `docs/architecture.md`: a plain C# class advanced with an explicit delta time, a thin `MonoBehaviour`, and a `ScriptableObject` that converts to an immutable snapshot with a `Sanitize(out string error)` step (see `EnemyDeathConfig` → `DeathTimings`).
- Orcs need no wiring to work after `Instantiate`: `EnemyAi` finds the player through the static `AiTargetRegistry`, health comes from each prefab's own config, and `EnemyDeath` removes the body itself. `HealthComponent.Died` is the death signal.
- `FortArena` has a baked NavMesh and no orcs in it today. Scene edits go through MCP tools only.
- Spawn points are scene objects, but the wave set is an asset; assets cannot reference scene objects. This drives the ID-based design below.

## Goals / Non-Goals

**Goals:**
- All wave rules (timing, clearing, ordering, point assignment, spreading, validation) in plain C#, covered by EditMode tests.
- One asset a designer edits to change the whole run.

**Non-Goals:**
- Object pooling. Instantiate/Destroy is fine for at most ~10 enemies per wave; pooling can come later behind the same adapter.
- Per-wave or per-enemy delays, spawn telegraphs or VFX, win/lose screens, HUD counter (they will consume the events added here).

## Decisions

### 1. Spawn points referenced by string ID, not by object reference
`WaveEntry.spawnPointIds : string[]` names points; `SpawnPoint` has `id` and `spreadRadius`. The spawner resolves IDs against its own list of points once at start (see 5).
- Alternative: put the waves on the scene spawner as serialized fields with direct references. Rejected: waves would not be a reusable, diff-friendly asset, and the AGENTS rule puts tunables in `ScriptableObject`s.
- Alternative: index-based points. Rejected: re-ordering points in the scene would silently change waves.
- Trade-off: typos are possible, so IDs are validated at start with clear errors (spec: invalid data). A custom dropdown drawer is a possible later improvement.

### 2. Data shapes
- `WaveSet : ScriptableObject` with `firstWaveDelay`, `betweenWaveDelay` (seconds, `Min(0)` in the Inspector, still sanitized) and `List<Wave>`.
- `[Serializable] Wave { List<WaveEntry> entries }`, `[Serializable] WaveEntry { GameObject prefab; int count; string[] spawnPointIds }`.
- `WaveSet.ToPlan(...)` produces an engine-free `WavePlan` (delays + per wave a list of `(int prefabKey, string[] pointIds, int count)`), so logic tests never touch assets. Prefabs are mapped to integer keys; the adapter keeps the key → prefab table.
- Delays live on the wave set (not the spawner), so one asset fully describes a run.

### 3. Plain C# logic
- `WaveSequence`: states `WaitingForFirst`, `Running`, `Intermission`, `Finished`, `Disabled`. `Tick(float dt)` counts delays; `NotifyEnemyGone()` decrements the alive count. Raises `WaveStarted(int number, int total)`, `WaveCleared(int number)`, `AllCleared`. On starting a wave it asks a callback `Func<int waveIndex, int spawnedCount>` to spawn, then treats a count of 0 as an immediate clear. Paused time is handled by the adapter passing `Time.deltaTime` (0 while `timeScale` is 0).
- `SpawnPlanner`: given a wave, the set of known point IDs (sorted by ordinal ID for the "empty list = all" case) and spread radii, returns a list of `SpawnSlot { prefabKey, pointId, offset (x, z) }` plus a list of validation errors. Round-robin per entry; then groups slots by point across the whole wave and places k slots at angles `2πi/k` on the radius circle (k = 1 or radius 0 → offset zero). Start angle 0 along +X for determinism.
- `WavePlanValidator` (or a `Sanitize` on `WavePlan`): drops entries with missing prefab, count < 1, or no usable point, ignores unknown IDs, clamps negative delays, and returns error strings naming wave number (1-based), entry number and problem.

### 4. Thin adapters
- `SpawnPoint : MonoBehaviour` with `id`, `spreadRadius`. `OnDrawGizmos` draws a wire disc and, in the editor only (`#if UNITY_EDITOR`, `Handles.Label`), its ID. No runtime cost.
- `WaveSpawner : MonoBehaviour` with `waveSet`, `spawnPoints` (serialized array), optional `enemyParent`, and `UnityEvent`s `onWaveStarted(int, int)`, `onWaveCleared(int)`, `onAllWavesCleared`. In `Awake` it validates, builds the plan and `WaveSequence`; in `Update` it calls `Tick(Time.deltaTime)`. When spawning it samples each slot position onto the NavMesh (`NavMesh.SamplePosition` with a small max distance, a serialized field), instantiates the prefab with the spawn point's rotation, and subscribes to the instance's `HealthComponent.Died`.
- An instance destroyed without dying is detected with a tiny `SpawnedEnemyTracker` component added at spawn whose `OnDestroy` reports "gone" if `Died` never fired. A per-instance `bool` guarantees one report per enemy.
- Exposes `CurrentWave` and `TotalWaves` for a future HUD.

### 5. Spawn point discovery: serialized array on the spawner
The spawner holds a serialized `SpawnPoint[]`, filled in the editor (MCP in `FortArena`). With an empty array it logs the "no spawn points" error.
- Alternative: `FindObjectsByType<SpawnPoint>` once in `Awake`. Allowed by the rules (not in `Update`), and less setup, but makes the dependency implicit. Kept as a possible fallback only if the user prefers it; the array is the default because it is explicit and keeps scene order stable for the duplicate-ID rule.

### 6. Clearing on death, not on removal
The wave counts down on `HealthComponent.Died` so the next-wave delay starts at the kill, which is what the player perceives. The body's linger and sink continue independently.

### 7. Folder and namespace
`Assets/Scripts/Enemies/Waves/` in namespace `Game.Enemies.Waves`, inside the existing `Game.Runtime` assembly. Tests in `Assets/Tests/EditMode/Enemies/Waves/`. Asset `Assets/Data/Waves/FortArenaWaves.asset`.

## Risks / Trade-offs

- [Spawn point off the NavMesh] → `SamplePosition` within the serialized max distance; on failure, log an error naming the point and skip that enemy so the wave can still clear.
- [Spread circle crosses a wall] → sampling snaps to the nearest NavMesh point; designer keeps radii small (1 m) near walls.
- [Enemies spawn on top of the player] → spec requires points at least 10 m from the player start; at runtime the player may stand on a point, which is accepted for this slice.
- [String IDs break on rename] → validation errors name the bad ID at Play start.
- [Static state with domain reload off] → no static state is added; everything lives on the spawner instance.
- [Many simultaneous `Instantiate` calls cause a hitch on WebGL] → max 6 enemies per example wave; measure in the WebGL build and add pooling later if needed.

## Open Questions

- Should enemies face the player when they appear rather than the spawn point's forward? Cosmetic; can change later without touching specs.
