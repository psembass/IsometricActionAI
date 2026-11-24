# Design

## Context

See `proposal.md` - Why, and `specs/` for the required behavior. Current state that shapes the approach:

- `ComboStateMachine` (plain C#, `Game.Combat`) owns the combo timeline. `Tick(dt)` resolves every boundary crossed in one `dt` in order and carries the overshoot into the next state. `PressAttack()` can start an attack after `Tick` in the same frame. Events: `StateChanged`, `AttackStarted(step)`.
- `PlayerCombat` (execution order -50) calls `Tick` then `PressAttack` in `Update`. `PlayerMovement` (order 0) then makes the single `CharacterController.Move` call, including the lunge.
- `AttackStepConfig` is a serializable struct inside `ComboConfig`. `ComboTimings` is the immutable copy that the machine and tests use, and `ComboTimings.Validate()` names the bad field.
- `Health` (plain C#) and `HealthComponent` (adapter) exist. `DamageInfo(amount, source, team)` is a readonly struct, and `Team` is `Neutral`, `Player`, `Enemy`. `Health` leaves team filtering to hit detection.
- Animation clips have no animation events. The combo change decided, with the user, that the timeline is driven by state-machine timing.
- `TagManager` has no custom layers. The scene is `SampleScene`, and it is not known yet whether the Player has a `HealthComponent`.

Decided with the user for this change: physics overlap queries (not triggers), 10 / 10 / 25 damage, editor-only Gizmos.

## Goals / Non-Goals

**Goals:**
- Every rule in the specs except the physics query itself, the Gizmos and the dummy's log is covered by EditMode tests on plain C# types.
- Hit timing is exact at any frame rate, and uses the same clock as the combo.
- No per-frame allocations and no `GetComponent` in `Update`/`LateUpdate`.
- Existing combo tests compile and pass unchanged.

**Non-Goals:**
- Swept or continuous hit volumes. One box per attack, sampled once per frame.
- Hitting during recoveries.
- A dedicated physics layer for hurtboxes (see Risks).
- Making `PlayerHitDetector`, `Hurtbox` or `TrainingDummy` EditMode-testable. They are checked in Play mode.

## Decisions

### D1: The hit window comes from state-machine timing, not animation events
Each attack's `hitWindowStart`/`hitWindowEnd` is a time on that attack's timeline, and `ComboStateMachine` opens and closes it as two more boundaries in `Tick`.

Why:
- The combo already rejected animation events with the user, and the clips have none. Adding events means editing FBX import settings per clip, which keeps the timing in a second place, apart from the combo config.
- Animation events are tied to the Animator: they can be skipped when a crossfade cuts a clip (which every chain does), they double-fire or misfire on re-entry, and they cannot run in EditMode tests.
- The machine already resolves boundaries exactly within one `dt` (overshoot carry). The hit window gets the same frame-rate independence, the same pause behavior and the same cancel and chain handling at no extra cost.
- Trade-off: the window can drift from the visual swing if a designer changes a clip. This is mitigated by the Gizmo drawing and by tuning in Play mode (Risks).

Alternative: a separate timer class listening to `AttackStarted` and reading `Elapsed`. It would duplicate the overshoot logic, and miss a window opened and closed inside one long tick.

### D2: Machine surface for the hit window
`ComboStateMachine` gains:
- `int HitStepThisTick`: the step whose hit window was open at any moment since the start of the last `Tick`, including one opened by a `PressAttack` after it, or 0. It is reset at the start of `Tick`.
- `bool IsHitWindowOpen`: the window is open now.
- `int SwingId`: incremented on every attack start, so a re-entered Attack1 is a new swing.
- `event Action<int> HitWindowOpened(step)` and `event Action<int> HitWindowClosed(step)`. Closed is raised at the window end, and also when a chain or `Cancel()` ends the attack early (spec "Ending an attack early closes its hit window").

Window boundaries are added to `NextBoundary`. A window of zero length (start == end) is "no hit" and never opens. A window with start 0 opens in `EnterAttack`, so it works for an attack started by `PressAttack`. If two windows are active in one tick (only below about 3 fps), `HitStepThisTick` holds the later one: see Risks.

### D3: Per-attack hit values live in `AttackStepConfig`, inside `PlayerComboConfig`
A nested `[Serializable] struct AttackHitConfig { float hitWindowStart, hitWindowEnd; int damage; Vector3 hitboxCenter; Vector3 hitboxSize; }` becomes the field `hit` on `AttackStepConfig`.
- **One asset row per attack.** A designer tunes the window and the box together while watching the swing, and validation can check the window against the attack's duration.
- The existing six-argument `AttackStepConfig` constructor stays and sets `hit` to default, which is an empty window and no hit. Existing tests therefore compile unchanged. A new overload takes `AttackHitConfig`.
- `ComboTimings.Validate()` adds the rules from the `player-combat` delta, with field names such as `attack1.hit.hitWindowEnd`.
- `hitboxCenter` is in the attacker's local space (x right, y up, z forward). `hitboxSize` is the full size.

Defaults (placeholders, tuned in Play mode with the Gizmos):

| | hit window | damage | center | size |
|---|---|---|---|---|
| Attack1 | 0.10–0.20 s | 10 | (0, 1, 1.0) | (1.6, 1.2, 1.4) |
| Attack2 | 0.12–0.25 s | 10 | (0, 1, 1.0) | (1.6, 1.2, 1.4) |
| Attack3 | 0.25–0.45 s | 25 | (0, 1, 1.2) | (2.4, 1.2, 1.8) |

Each window ends at or before the attack's chain window start (0.20 and 0.25 s), so a buffered chain never cuts a hit short.

Alternative: a separate `AttackHitConfig` ScriptableObject. It splits one attack across two assets, and cross-checking against the duration needs both.

### D4: Plain C# hit rules: `TeamRules`, `SwingHitTracker`, `HitResolver`
These are in `Game.Combat`, with no `MonoBehaviour` and no physics:
- `TeamRules.CanHit(Team attacker, Team target)` returns `attacker == Neutral || attacker != target`.
- `SwingHitTracker` has `Begin(int swingId)`, which clears the hit set when the id changes, and `bool TryMark(Health target)`, which returns false if the target was already hit this swing. It is keyed by the `Health` instance, so several colliders of one object count as one target. It uses a reused `HashSet<Health>`.
- `HitResolver.Resolve(IReadOnlyList<HitCandidate> candidates, int count, in AttackerInfo attacker, SwingHitTracker tracker, List<Health> results)`, where `HitCandidate { Health Health; Team Team; }` and `AttackerInfo { Team Team; Health Self; }`. In candidate order it drops null health, the attacker's own `Health`, targets that `TeamRules` forbids, and targets that `TryMark` rejects, and appends the rest to `results`. Dead targets are not filtered here: `Health` already ignores them (spec "Dead target"), and filtering them would hide that rule.

Applying damage is a loop over `results` calling `TakeDamage(new DamageInfo(damage, sourceGameObject, attacker.Team))`. It stays in the adapter because `DamageInfo.Source` is a `GameObject`.

### D5: Overlap queries in `PlayerHitDetector.LateUpdate`
A thin `PlayerHitDetector : MonoBehaviour` on the Player:
- **Serialized:** `PlayerCombat combat` (cached with `GetComponent` in `Awake` when empty), `Team team = Player`, `HealthComponent self` (optional, cached in `Awake`), `LayerMask hitMask = Everything`, `int maxColliders = 16`.
- **`Awake`:** allocates the `Collider[]` and the candidate/result lists once. A missing `PlayerCombat` logs an error and disables the component. Damage and hitbox values are read from `combat.Timings` each frame. `PlayerCombat` is extended to re-expose `HitStepThisTick`, `IsHitWindowOpen` and `SwingId`.
- **`LateUpdate`:** runs after `PlayerMovement` has moved and turned the player this frame, so the box matches the drawn pose. If `HitStepThisTick > 0`, it calls `tracker.Begin(SwingId)`, then `Physics.OverlapBoxNonAlloc(transform.TransformPoint(center), size / 2, buffer, transform.rotation, hitMask, QueryTriggerInteraction.Collide)`, maps colliders to candidates through `HurtboxRegistry`, resolves and applies damage. If the buffer comes back full, it logs a warning once.

Why overlap queries (user decision): the query runs on exactly the frames the machine says, with no `Rigidbody`, no collider enable/disable, no wait for the physics step, and no allocation.

Alternatives: trigger colliders (rejected by the user, they are timed by `FixedUpdate`, not the combo), or casting from the sword bone (needs a weapon socket and tunnels at low fps; the retargeted rig makes it fragile).

### D6: `Hurtbox` and `HurtboxRegistry`
- `Hurtbox : MonoBehaviour` has `[SerializeField] Team team`, `[SerializeField] HealthComponent health` (cached with `GetComponentInParent` in `Awake` when empty), and `[SerializeField] Collider[] colliders` (from `GetComponents<Collider>` in `Awake` when empty). With no health, it logs an error and disables itself.
- `OnEnable`/`OnDisable` register and unregister its colliders in `HurtboxRegistry`, a static `Dictionary<Collider, Hurtbox>`. This replaces `GetComponent` on every overlap result. The registry is cleared in a `[RuntimeInitializeOnLoadMethod(SubsystemRegistration)]` method, so it is safe with domain reload off.
- The `Health` reference comes from `health.Health` at query time, because `HealthComponent` builds it in its own `Awake`.

Alternative: `TryGetComponent` per overlap result. It is simpler, but breaks the `AGENTS.md` rule about no `GetComponent` in `Update`.

### D7: Training dummy
- The dummy is a capsule primitive (`CapsuleCollider`, no `Rigidbody`), so it is static and the `CharacterController` collides with it. It has `HealthComponent` with `DummyHealthConfig.asset` (500 HP), `Hurtbox` (team `Enemy`), and `TrainingDummy`.
- `TrainingDummy` subscribes to `HealthComponent.Damaged` and logs `"{name} took {Amount} from {Source?.name ?? "none"} ({SourceTeam}), HP {CurrentHp}/{MaxHp}"` with itself as context, plus one line on `Died`. It has no `Update`.
- It is saved as `Assets/Prefabs/TrainingDummy.prefab`, and one instance is placed in `SampleScene` about 2.5 m in front of the player spawn. Scene and prefab work goes through MCP only, followed by a console check.
- It uses only Unity primitives, so `docs/assets.md` needs no entry.

### D8: Gizmos
`PlayerHitDetector` gets an `#if UNITY_EDITOR` block:
- `OnDrawGizmosSelected` draws the three boxes as wire cubes, one color per attack, using `Gizmos.matrix = transform.localToWorldMatrix`.
- `OnDrawGizmos`, in Play mode only, draws the box of `HitStepThisTick` as a filled, semi-transparent red cube.
- Outside Play mode, the values are read from the config asset through `combat`. Nothing is drawn without a config.

## Risks / Trade-offs

- **[The hit window does not match the visible swing]** → The defaults are guesses. Tune them in Play mode with the Gizmos on, and use the Animation window preview to find the swing frames.
- **[A very long frame overlaps two windows]** At about 3 fps or below, a single tick can open and close Attack1's window and open Attack2's, and only Attack2 gets a query. → Accepted. Unity caps `maximumDeltaTime` at 0.333 s, and this only hurts a frame that is already broken.
- **[One sample per frame can miss a thin target]** The box is sampled once per frame, not swept. → The boxes are wide and the attacker barely moves during a window (lunges of 0.3 m). Revisit for fast enemies.
- **[Moving targets lag their colliders by a frame]** `Physics.autoSyncTransforms` is off. → Not a problem for the static dummy. Enemy movement must use physics-friendly movement or call `Physics.SyncTransforms`, which the enemy change will decide.
- **[Everything layer mask]** Overlaps return walls and floor too. Mapping them costs a dictionary miss each. → Fine at this scale. Add a `Hurtbox` layer when enemies arrive, and ask first, because it changes Project Settings.
- **[A static registry]** A collider destroyed without `OnDisable` would leave a stale key. → Unity always calls `OnDisable` before destroy. The registry also checks for a destroyed `Hurtbox` on lookup.
- **[The Player has no `HealthComponent` yet]** Then the self rule has nothing to exclude in the scene. → The self rule is covered by EditMode tests. The Play mode self-hit check is optional and needs a `HealthComponent` and `Hurtbox` on the Player (task 6).

## Migration Plan

The change is additive. `PlayerComboConfig.asset` deserializes the new `hit` fields as zero (no hit) until it is set to the defaults in task 2. Removing `PlayerHitDetector` turns hits off and leaves the combo unchanged. To roll back, revert the commit, the prefab and the scene edit.

## Open Questions

- The final hit windows, box sizes and damage values. These are tuning only.
