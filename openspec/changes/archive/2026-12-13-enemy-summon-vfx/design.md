# Design

## Context

- See proposal.md - Why. Requirements are in `specs/enemy-summon/spec.md` and the delta in `specs/enemy-waves/spec.md`.
- `WaveSpawner` builds a `WaveSequence` in `Awake` and ticks it in `Update`. When a wave starts, `WaveSequence` calls the spawn callback `Func<int, int>`, which returns how many enemies were spawned. A wave clears when that many "gone" notifications arrive; a count of 0 clears at once.
- `WaveSpawner.TrySpawn` samples the NavMesh and instantiates in one step, and skips an enemy with no NavMesh spot.
- Existing ground markers (`AttackTelegraph` + `Game/TelegraphDecal`) and the parry ring (`Game/SoftRing`) are procedural URP unlit shaders driven through a `MaterialPropertyBlock`. The summon circle follows the same pattern.

## Goals / Non-Goals

**Goals:**
- The timing rule (when queued enemies are released) lives in plain C# with EditMode tests.
- `WaveSequence`'s clearing rules stay unchanged.
- WebGL-cheap: one quad and one small particle system per circle, no textures, no post effects.

**Non-Goals:**
- Pooling circles. A wave has at most 6 enemies.
- A rise-from-the-ground animation, or holding AI and hurtboxes off. See proposal.md - out of scope.

## Decisions

### 1. Split placing from instantiating
When a wave starts, the spawn callback samples the NavMesh for every slot, places a circle at each spot that was found, and queues `(prefabKey, position, rotation)`. It returns the number queued. `WaveSequence` therefore knows the wave's enemy count at once, and its alive count is above 0 until those enemies exist and die. No change to `WaveSequence` is needed.
- Alternative: give `WaveSequence` a "summoning" state. Rejected: it would mix a visual timing into the wave rules, and the existing callback contract already covers it.

### 2. `SummonQueue` (plain C#)
- `Enqueue(T item)` adds an item, and `Tick(float dt)` returns the items whose summon time has passed. All items of one wave are queued in the same frame, so they release in the same tick.
- One queue entry is kept per batch (wave), with its remaining time. A summon time of 0 releases on the next `Tick`. In practice the spawner releases a zero-time batch at once in the same frame (see 4).
- `Clear()` drops everything. It is used when the spawner is destroyed.
- Tests cover: release exactly at the summon time, not before; paused time (dt 0) does not count; a zero summon time; two batches queued at different times release independently.

### 3. `SummonConfig` (ScriptableObject) → `SummonTimings` snapshot
- Fields: `summonTime` (s, example 0.8), `fadeTime` (s, example 0.4), `circleRadius` (m, example 1.0), `circlePrefab` (GameObject with `SummonCircle`).
- `Sanitize(out List<string> errors)` follows the existing config pattern:
  - Negative times are reported and clamped to 0.
  - A missing prefab or a radius ≤ 0 is reported and turns summoning off.
- With summoning off, or no config assigned, the spawner instantiates immediately as it does today, after logging one error that names the spawner.

### 4. Spawner flow
- `SpawnWave(i)`: for each slot, `NavMesh.SamplePosition`. On success, instantiate the circle prefab at the hit position plus a small ground offset (a serialized field on `SummonCircle`), call `circle.Begin(timings)`, and enqueue the spawn. Returns the count queued.
- `Update`: tick the sequence, then tick the queue. For each released item, instantiate the enemy, add `SpawnedEnemyTracker`, and tell its circle to flash and fade.
- When the summon time is 0, `SpawnWave` releases at once, so enemies appear in the wave-start frame, as the spec requires.
- If the spawner is destroyed, it clears the queue and destroys the circles still alive. Each circle is parented under the spawner's optional `enemyParent`, or under nothing; the spawner keeps a list of them.

### 5. `SummonCircle` (thin MonoBehaviour, `Game.Visuals`)
- Caches its `MeshRenderer`, `ParticleSystem` and `MaterialPropertyBlock` in `Awake`. Scales the quad to the radius.
- Time runs on `Time.deltaTime`. Phases:
  - Summoning: `_Progress` goes 0 → 1 over the summon time. The embers play.
  - Released: `_Flash` goes 1 → 0 over a short fixed share of the fade time, and `_Alpha` goes 1 → 0 over the fade time. The embers stop emitting.
  - Done: `Destroy(gameObject)`.
- Not a hit target and not an obstacle: no collider, and on the `Ignore Raycast` layer.

### 6. `Game/SummonCircle` shader
- URP unlit, transparent, additive (`Blend One One`), `ZWrite Off`. It is drawn on a horizontal quad from UVs, with no texture, like `SoftRing`.
- Polar coordinates from the quad centre:
  - Outer ring and a thinner inner ring, with a flickering fire edge from cheap 2D value noise on angle and time.
  - A hexagram: two triangles drawn as line distances.
  - Six small rune dots between the rings.
- `_Progress` reveals the outer ring clockwise by angle, then fades in the sigil. `_Flash` adds white-hot over everything. `_Alpha` scales the output. The HDR `_Color` defaults to orange-red, so URP bloom picks it up if bloom is on.
- Target 2.0, no loops over many samples: WebGL-safe.

### 7. Embers
A child `ParticleSystem` on the prefab, using the existing `SoftAdditive` material:
- Disc emitter with the circle's radius, about 20 particles per second, max 30.
- Upward velocity 0.6–1.2 m/s, lifetime 0.6–0.9 s, small size, orange to transparent.
- `Stop(withChildren, StopEmitting)` on release, so the live embers finish naturally.

## Risks / Trade-offs

- [The player stands where an enemy will appear] → accepted. The circle is the warning, and the enemy appears overlapping the player as it does today. A push-out is out of scope.
- [Bloom is off in the WebGL URP asset] → the circle still reads because of its additive orange colour. Check it in the WebGL build.
- [Circle drawn under the floor or z-fighting] → a small ground offset on the prefab, as `AttackTelegraph` has.
- [Many transparent overdraw layers] → a 2 m quad per enemy, at most 6. Negligible.

## Open Questions

- Should all enemy types use the same circle radius? For now there is one radius in the config. A per-prefab override can come later.
