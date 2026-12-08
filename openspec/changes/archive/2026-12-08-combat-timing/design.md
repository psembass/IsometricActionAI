# Design

## Context

Current state, observed in code:

- **Player combo**: `ComboConfig` (SO) → `AttackStepConfig`/`AttackHitConfig` (seconds) → `ComboTimings` (immutable snapshot + `Validate()`) → `ComboStateMachine` (plain C#, 428 lines, boundary-crossing `Tick(dt)` with `BoundaryEpsilon`) → `PlayerCombat` (MonoBehaviour, `Tick(Time.deltaTime)`).
  - The combo has `Attack`/`Recovery` states. `Attack` lasts `duration`, which is tied to the attack clip length. `Recovery` is a separate clip (`_Rec`), or the tail of one clip (Attack3, dash attack).
  - The hit window lies inside `duration`. The chain window may reach into the recovery.
- **Enemy swing**: `EnemyAttackConfig` (SO, seconds) → `EnemyAttackSettings` (snapshot + `Sanitize`) → `EnemyAttackTimeline` (WindUp/Active/Recovery/Cooldown, same tick pattern) → `EnemyAttack`.
- **Animation**: `PlayerAnimation` crossfades on combo `StateChanged`. Attack clips play at speed 1, because durations equal clip lengths. The dash attack and mobility clips use an `ActionSpeed` multiplier = clip length / configured seconds. Orc Attack states play at speed 1, with a tooltip asking for wind-up + hit + recovery = clip length.
- **No hitstop exists.**
- **Invulnerability**: `Health.IsInvulnerable` is a single bool, written by dash mobility.
- **Hit flash**: `EnemyHitFeedback` writes `_EmissionColor` through a `MaterialPropertyBlock`.
- **Mobility** (`MobilityConfig`) stays in seconds. Dash invulnerability starts at 0 s.

Shipped values (assets) and their frame migration (60 fps, nearest frame, ties up):

| Move | Startup | Active | Recovery | Total | Hit | Chain | Lunge | Stun | Other |
|---|---|---|---|---|---|---|---|---|---|
| Attack1 | 14 (0.23) | 9 (→0.375) | 55 | 78 (1.292) | 14–17 | 12–54 | 6 | 30 | |
| Attack2 | 14 (0.24) | 13 (→0.458) | 58 | 85 (1.416) | 14–17 | 15–60 | 6 | 30 | |
| Attack3 | 39 (0.655) | 6 (→0.75) | 55 | 100 (1.667) | 39–44 | — | 9 | 48 | |
| Dash attack | 9 (0.15) | 9 (→0.30) | 48 | 66 (1.1) | 9–18 | — | 12 | 42 | |
| Orc Assassin | 29 (0.48) | 5 (→0.57) | 17 | 51 (0.85) | 29–34 | — | — | 18 (player) | cooldown 36 |
| Orc Destroyer | 48 (0.8) | 11 (→0.98) | 84 | 143 (2.38) | 48–59 | — | — | 30 (player) | cooldown 72 |

Combo globals: input buffer 15, crossfades 3/6/9 frames. Every player move gets a Cancel window covering the whole move (0–total). All hitstop values are 0.

## Goals / Non-Goals

**Goals:**
- One plain-C# move model shared by player and enemies. It must be unit-testable without assets.
- Keep the existing state machines and their tests' structure. Change their inputs (frames → seconds), not their control flow, so the diff stays reviewable.
- Every timing rule in the specs is checkable in EditMode.

**Non-Goals:**
- Fixed-step simulation. Timelines still advance by `Time.deltaTime` with boundary crossing; frames are only the authoring unit.
- Migrating dash/jump, player/enemy stun timers, AI timers or hit-feedback timings to frames.
- Pausing stun timers, AI movement, mobility or hit feedback during hitstop. Hitstop pauses move timers and animators only, as the spec says.
- Changing animator controller structure.

## Decisions

### D1. Frames are ints in data, seconds at runtime
`MoveData` stores `int` frames. A static `FrameTime` (`Fps = 60`, `ToSeconds(int)`) converts them. The 60 is a unit definition, not a tunable, so a named constant is acceptable under the no-magic-numbers rule. Timelines keep accumulating `float` seconds and compare against `frame / 60f` with the existing `BoundaryEpsilon`.
*Alternative*: an integer frame counter stepped per rendered frame. Rejected: it breaks at variable WebGL frame rates and would rewrite both state machines.

### D2. Move model types (namespace `Game.Combat.Moves`)
- `MoveWindowType` enum: `Hit = 0, Chain = 1, Cancel = 2, Invulnerability = 3, Armor = 4`. Explicit values, so `Guard`/`Parry` can be appended without reserialising existing data.
- `MoveWindow` (serializable struct): `type`, `startFrame`, `endFrame` (exclusive).
- `MoveData` (serializable): `startupFrames`, `activeFrames`, `recoveryFrames`, `List<MoveWindow> windows`, `hitstopFrames`, `MoveAnimationData animation`.
- `MovePhase` enum: `None, Startup, Active, Recovery`.
- `MoveTimeline` helper (plain C#, stateless): given `MoveData`, it reports the phase at elapsed seconds, the phase boundaries in seconds, whether a window of type T is open at time t, and the first window of a type. Validation is `MoveValidator.Validate(name, MoveData) → string error`, following the move-timing rules.

Attack-specific values (damage, hitbox, lunge, stun) stay beside the move in `AttackStepConfig`, which now holds a `MoveData move` plus `lungeDistance`, `lungeFrames`, `stunFrames` and `AttackHitConfig hit` (damage + hitbox only). Enemy-specific values (cooldown, facing, player stun) stay on `EnemyAttackConfig` beside its `MoveData swing`.
*Alternative*: put damage and hitbox on each Hit window. Deferred: single-hit moves don't need it, and it can be added later without changing the window list.

### D3. Map phases onto the existing state machines instead of rewriting them
- **`ComboStateMachine`**: the Attack state ends at `(startup + active) / 60`. Recovery lasts `recovery / 60`. The chain window comes from the move's Chain window, and the hit window from its first Hit window.
  - `Cancel()` is split. `TryCancel()` is used by dash/jump and checks for an open Cancel window. `ForceEnd()` is used by death and stun. The existing `Cancel` call sites are reviewed one by one.
  - `Tick` is unchanged apart from receiving hitstop-filtered time (D5).
- **`EnemyAttackTimeline`**: WindUp = startup, Active = active, Recovery = recovery. Cooldown comes from frames. Its phase durations now come from `MoveData` through `EnemyAttackSettings`.
- **Migration**: the active phase is set to end at the old attack `duration`, not at the old hit-window end, so the Attack→Recovery state switch moves by at most half a frame. This also makes the active marker the contact pose and the recovery marker the end of the attack clip. As a result, the "active" debug colour stays red through the swing's follow-through. That is accepted, and a designer can shorten it later.
  - Attack1's chain window opening at frame 12 (before its hit at 14) is kept as it is today.

### D4. Animation: segments + markers → per-phase speed via `Animator.speed`
- `MoveAnimationData` (serializable) holds:
  - `List<MoveClipSegment>`, each with an `AnimationClip clip` and a `string animatorState`. The state name is data, not code, so this does not break the "no clip names in code" rule.
  - Three markers (`segmentIndex`, `float sourceFrame`): startup, active and recovery. Source frames are in the clip's own `frameRate`.
- A plain-C# `MoveAnimationMap` is built from clip lengths and frame rates, read once by the MonoBehaviour. It answers `Sample(moveSeconds) → (segmentIndex, speed)`, and is fully EditMode-testable.
- Presenters (`PlayerAnimation`, `EnemyAttack`) sample once per frame. On a segment change they `CrossFade` to that segment's state, and they set `animator.speed = speed × (inHitstop ? 0 : 1)`. When the move ends they reset `animator.speed = 1`. The dash attack's `ActionSpeed` parameter is set to 1 and the dash attack follows the same path.
- *Alternative*: per-state speed-multiplier parameters in the controllers. Rejected: it needs controller edits on three controllers, and MCP is the only allowed route for asset edits of that kind. `Animator.speed` needs none.
- *Alternative*: drive `animator.Play(state, 0, normalizedTime)` every frame. Rejected: it kills crossfades.
- Migrated markers reproduce today's speed-1 playback:
  - Player A/B: active marker at the old hit start, recovery marker at the attack clip end (segment 1 = the `_Rec` clip, frame 0).
  - Attack3: one clip, markers at 0.655 s and 0.75 s.
  - Dash attack: today it plays at speed 1.58 / 1.1, so the markers are at 0.15 × 1.436 and 0.30 × 1.436 s of source.
  - Orcs: markers at the old wind-up and wind-up + hit times. The recovery runs to the clip end, which is at speed 1 only if the clip length equals the old swing length. This is checked during implementation; see Risks.
- Invalid markers log once and fall back to speed 1 (spec). They are validated separately from the move, because they need clip lengths.

### D5. Hitstop as a per-character clock filter
- `HitstopClock` (plain C#) has `Begin(seconds)`, which keeps the maximum of the remaining and the new length, `IsActive`, and `Filter(dt) → dt'`. `Filter` consumes hitstop first and passes the leftover through, which keeps frame-rate independence.
- A thin `HitstopComponent` on the player and each orc owns the clock. `PlayerCombat` and `EnemyAttack` call `Tick(clock.Filter(Time.deltaTime))`. The presenters read `IsActive` to zero `animator.speed`.
- Trigger: `DamageInfo` gains `HitstopFrames` (from the attacking move). In the shared hit path, after `Health.ApplyDamage` returns `removed > 0`, the target's clock begins, and so does the attacker's clock, once per tick even with many targets. The attacker is resolved from `DamageInfo.Source` → `HitstopComponent`, cached on the hit scanner, with no `GetComponent` in `Update`.
- *Alternative*: global `Time.timeScale` freeze. Rejected: the spec says bystanders keep moving, and it would also pause UI and AI.

### D6. Invulnerability and Armor windows
- `Health` invulnerability becomes source-counted: `AddInvulnerability(object)` / `RemoveInvulnerability(object)`, with `IsInvulnerable => count > 0`. The dash and move windows then don't overwrite each other. The existing `IsInvulnerable` setter is kept as a thin wrapper for the dash source, to keep its call sites and tests stable.
- `PlayerCombat` adds or removes its source when an Invulnerability window opens or closes, or when the move ends.
- Armor: an `IMoveStateSource` interface (`CurrentPhase`, `IsArmored`, `InHitstop`) is implemented by `PlayerCombat` and `EnemyAttack`. `EnemyStun` and `PlayerStun` check `IsArmored` before stunning. No migrated move has either window, so the shipped behaviour is unchanged.

### D7. Debug view
- `MovePhaseDebugView` sits on the player and each orc prefab. The whole class is behind `#if UNITY_EDITOR || DEVELOPMENT_BUILD`.
  - It reads `IMoveStateSource` (cached in `Awake`) and writes `_BaseColor` (URP Lit) through get-modify-set on the renderer's `MaterialPropertyBlock`. `EnemyHitFeedback` is changed to the same get-modify-set pattern, so its `_EmissionColor` and the debug `_BaseColor` don't overwrite each other.
  - When the view turns off, the debug view clears `_BaseColor` from the block.
- A static toggle lives in a `PhaseDebugToggle` component. It uses a new `Debug/TogglePhaseView` action (Keyboard F3) in a new `Debug` action map of `InputSystem_Actions.inputactions`, enabled only in editor and dev builds.
- Colours (yellow/red/blue/white) are serialized fields on a small `PhaseDebugColors` SO, not literals.
- Adding the component to prefabs is a prefab change, done through MCP or given as inspector steps.

### D8. Timing rules config and tests
- `CombatTimingRules` SO (`reactionFrames = 18`, `marginFrames = 4`) lives at `Assets/Data/Combat/CombatTimingRules.asset`. Rules tests load it and the real configs with `AssetDatabase.LoadAssetAtPath`, as `PlayerComboConfigTests`/`EnemyAttackConfigTests` already do.
- Dodge startup = `ceil(invulnerabilityStart × 60 − ε)` from `MobilityConfig`.
- The minimum telegraph becomes `EnemyAttackSettings.MinStartupFrames = 15` (replacing `MinWindUp = 0.25f`). It stays a validation floor, as today.
- Migration fidelity is tested by a pure test of the conversion helper, `FrameTime.FromSeconds(seconds)` (nearest, ties up), on the recorded legacy values, plus a one-time check that the asset values equal the D-table. That check is recorded in `ai-log`, not kept as a permanent test, because it would block future tuning.

## Risks / Trade-offs

- [Asset migration by hand: field types change, so old serialized seconds are dropped] → Values come from the table above. Assets are set through the Inspector or MCP (the clip references need GUIDs), and checked in Play mode against `git diff` of the old asset. Old fields are renamed rather than reused, so a stale field can't silently be read as frames.
- [`Animator.speed` drift: the animator runs freely between phase changes, so float error could move the contact pose] → The speed is recomputed every frame from the move's elapsed time and the current segment. Error is under one rendered frame, and the debug view makes it visible.
- [Orc clip length ≠ old swing length] → The recovery speed then changes visibly, but timing is unchanged. The clip lengths are measured during implementation and noted in ai-log. If they differ, the recovery marker or the end is placed so today's look is kept.
- [Hitstop during a dash or stun animation freezes the animator while non-move timers continue] → Unreachable with all hitstop = 0. Documented for the tuning pass.
- [Armor and invulnerability are new code paths with no shipped user] → Covered by EditMode tests on the plain-C# parts and one manual Play-mode check with a temporary Armor window. The window is not committed.
- [The `ai-game-developer` MCP server is currently unreachable] → Prefab and asset-reference steps fall back to exact Inspector instructions for the user, per AGENTS.md.

## Migration Plan

1. Land the plain-C# model + tests first. There is no behaviour change yet.
2. Switch the configs and state machines to `MoveData`, and migrate the assets in the same change, so the project never runs on half-migrated data. Port the existing tests to frames using the D-table.
3. Add the animation map, then hitstop, then the debug view, each verifiable on its own.
4. Rollback: `git revert` of the change. The assets are text-serialized and revert with it.

## Open Questions

- Should the "active" phase of the player's migrated attacks later be shortened to the Hit window? This is a tuning decision after playtesting. It needs no spec or structure change.
