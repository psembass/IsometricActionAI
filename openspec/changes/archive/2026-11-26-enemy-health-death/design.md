# Design

## Context

See `proposal.md` (Why) for the motivation, and `specs/enemy-death/spec.md` and the `enemy-visual` delta for the required behaviour. Current state that shapes the approach:

- `Health` (plain C#) latches death before raising events. It already ignores damage and healing once dead, and raises `Died` exactly once, even when a `Damaged` listener deals more damage. `HealthComponent` builds `Health` in `Awake` from a `HealthConfig` (`maxHp`, `[Min(1)]`) and re-raises `Damaged`/`Died` as C# events and `UnityEvent`s.
- `Hurtbox` registers its colliders in `HurtboxRegistry` in `OnEnable` and unregisters them in `OnDisable`. `PlayerHitDetector` runs an overlap query in `LateUpdate`, maps colliders through the registry, resolves the targets (`HitResolver` dedupes by `Health`, so several colliders count once), and then applies damage in a loop. So `Died` is raised **inside that loop**, during `LateUpdate`.
- Both orc prefabs: the root is at scale 1 with one `CapsuleCollider` and no rigidbody. A `Model` child holds the Animator (root motion off). The controllers have the states Idle (default), Move, Attack, Hit and Death, with **no parameters and no transitions**. Death is `death1` (1.63 s, not looping) for both orcs.
- `SampleScene` already holds one instance of each orc prefab, 2 m apart, and no training dummy (the orcs replaced it in `enemy-placeholder-assets`). The dummy prefab still exists.
- The combo deals 10 / 10 / 25 (`PlayerComboConfig.asset`), 45 per full combo.
- Code lives in the single `Game.Runtime` assembly (`Assets/Scripts/<Area>/`). EditMode tests are in `Game.Tests.EditMode`. The project follows a logic / adapter / config split (`docs/architecture.md`).

- Hit clips: `gethit` is 0.71 s on the Assassin and 1.79 s on the Destroyer, not looping, already in each controller's Hit state.
- The orc renderers use 21 project-owned URP Lit materials in `Art/Materials/Enemies/` (copies made from the vendor textures). Emission is off on all of them. On URP Lit, `_BaseColor` multiplies the albedo, so lerping it to white does not brighten anything.
- Sections 1 to 5 of `tasks.md` (the death work) are already implemented. The hit feedback was added to the plan afterwards and must not change `EnemyDeath`.

Decided with the user: removal by `Destroy` behind one replaceable step (no pooling yet), no ragdoll and no permanent corpse, and placeholder HP of 60 (Assassin) and 120 (Destroyer). Added later: hit feedback made of the hit animation, a white emission flash and a model shake. An editor hit log was offered and not chosen.

## Goals / Non-Goals

**Goals:**
- The death timeline (linger, sink, finish) is plain C#, frame-rate independent and covered by EditMode tests.
- The death adapter costs nothing per frame while the orc is alive.
- No change to `Health`, `HealthComponent`, `Hurtbox`, hit detection or the combo. The existing tests stay unchanged and pass.
- Swapping `Destroy` for pooling later touches one method.
- The flash and shake curves are plain C#, deterministic (no `Random`) and covered by EditMode tests. The feedback adapter, like the death adapter, costs nothing per frame while nothing plays.
- Hit feedback never moves the root or the collider, so it cannot change what a hitbox hits.

**Non-Goals:**
- A reset or respawn path for `Health` (needed by pooling, not by this change).
- Stopping AI or movement on death. No such code exists yet. The AI change must check `IsDead`.
- Fading or dissolving the body (would need material work on vendor-derived URP materials).
- Making the adapter or the prefabs EditMode-testable. They are checked in Play mode.
- Gameplay stagger: the Hit state is visual only. Whether a hit interrupts an enemy attack, and the Elite's stagger resistance, belong to the AI change.
- A shared base controller or override controllers for the orcs (still deferred to the AI change, see the `enemy-placeholder-assets` design D4).

## Decisions

### D1: Plain C# `DeathSequence` owns the death timeline
`Game.Enemies.DeathSequence` is a small state machine with the phases `Alive → Lingering → Sinking → Done`:
- `Begin()` starts the timeline. A second call does nothing, so a repeated death cannot restart it or move its removal time (spec "Hits on a dying orc change nothing").
- `Tick(float dt)` advances it, and does nothing before `Begin()` or after `Done`. Like `ComboStateMachine`, it carries the overshoot across phases, so one long frame can go from Lingering straight to Done.
- `SinkOffset` (0 to the sink distance, linear over the sink time) and `Phase` are read by the adapter.
- `event Action Finished` is raised once, on entering Done. If the linger and the sink are both 0, `Begin()` goes straight to Done and raises `Finished` (spec "Missing configuration", removal right after death).

It is built from an immutable `DeathTimings` (`LingerSeconds`, `SinkSeconds`, `SinkDistance`). `DeathTimings.Sanitize(out string error)` returns a copy with each negative or NaN field set to 0, and an error naming the first such field, or null. This follows the `ComboTimings.Validate()` pattern, but the result still runs instead of disabling the enemy, because a misconfigured death must still remove the body.

A sink time of 0 or a sink distance of 0 means no Sinking phase: Done follows Lingering at once.

Alternative: a coroutine with `WaitForSeconds` in the adapter. It is simpler but not EditMode-testable, hides the timing rules in a `MonoBehaviour`, and goes against `AGENTS.md`.

### D2: `EnemyDeathConfig` ScriptableObject, one shared asset
`Game.Enemies.EnemyDeathConfig` has `lingerSeconds = 2.5`, `sinkSeconds = 1.0`, `sinkDistance = 0.6` (`[Min(0)]` in the Inspector) and `ToTimings()`. One asset, `Assets/Data/Combat/EnemyDeathConfig.asset`, is used by both orcs.
- 2.5 s covers the 1.63 s death clip plus about 0.9 s on the last pose. Both orcs use `death1` with the same length, so one asset is enough. A designer can give one orc its own asset later without changing code.
- The death **trigger name** is not in the asset. It is a serialized field on the adapter, because it belongs to that orc's animator controller, not to the timing.

Alternative: putting the death fields in `HealthConfig`. Rejected: the player and the training dummy use `HealthConfig` too, and neither uses this death behaviour.

### D3: `EnemyDeath` adapter on each orc root
`Game.Enemies.EnemyDeath : MonoBehaviour`, `[DisallowMultipleComponent]`, on the prefab root next to `HealthComponent` and `Hurtbox`.
- **Serialized:** `HealthComponent health`, `Hurtbox hurtbox`, `Collider[] bodyColliders`, `Animator animator`, `string deathTrigger = "Die"`, `EnemyDeathConfig config`. Empty references are filled once in `Awake`: health and hurtbox with `GetComponent`, colliders with `GetComponents<Collider>()` on the root, and the animator with `GetComponentInChildren<Animator>()`. The trigger is hashed once with `Animator.StringToHash`.
- **`Awake`:** builds the `DeathSequence` (a missing config logs an error naming the orc and uses zero timings; a sanitize error is logged with the field name), subscribes to `health.Died` and `sequence.Finished`, and sets `enabled = false`. **The component is disabled while the orc is alive, so `Update` never runs** until death. With no `HealthComponent`, it logs an error and stays inert.
- **On `Died`:** in this order, in the same frame: `hurtbox.enabled = false` (which unregisters its colliders), every body collider `enabled = false`, `animator.SetTrigger(hash)` (or one warning naming the orc if there is no animator), remember the root's start position, `sequence.Begin()`, `enabled = true`.
- **`Update`:** `sequence.Tick(Time.deltaTime)` and `transform.position = start + Vector3.down * sequence.SinkOffset`. Scaled time means a time scale of 0 pauses the death too (spec "Removal follows game time").
- **On `Finished`:** calls `Despawn()`, one private method that does `Destroy(gameObject)`. That method is the only line the wave or pooling change replaces.
- `OnDestroy` unsubscribes from `health.Died`.

Why turn colliders off rather than move the orc to another layer: `TagManager` has no custom layers, and adding one is a project-settings change that needs approval. Turning off the hurtbox removes it from the registry, and turning off the capsule removes it from overlap queries and from `CharacterController` collisions, which covers "not a target" and "walk through the body".

### D4: Death raised inside the hit loop is safe
`Died` arrives in `PlayerHitDetector.LateUpdate`, between two `TakeDamage` calls of the same swing:
- `HitResolver` already finished, so turning off the hurtbox changes the registry but not the list being applied. `HitResolver` dedupes by `Health`, so the dead orc is not in the list twice. Even if it were, `Health` ignores damage once dead.
- `Destroy` (zero timings) is deferred to the end of the frame, so nothing in the loop sees a destroyed object.
- `SwingHitTracker` may keep the dead orc's plain `Health` in its set until the next swing. It is a C# object with no Unity lifetime, so this is harmless, and the set is cleared on the next `Begin`.

### D5: Animator: `Die` trigger, Any State → Death
In each orc controller, through an MCP editor script that uses the `AnimatorController` API (never YAML):
- add the trigger parameter `Die`;
- add an Any State → Death transition with the condition `Die`, `hasExitTime = false`, duration 0.1 s, and `canTransitionToSelf = false`;
- add no transitions out of Death. The clip does not loop, so the animator holds its last frame.

`canTransitionToSelf = false` and the single `SetTrigger` together cover "Death trigger set several times enters Death once". The trigger name lives only in the controller and in the serialized `deathTrigger` field. No clip or state name is used from code (the `enemy-visual` rule).

Alternative: `animator.CrossFade("Death", …)` from code. It needs no controller edit, but it puts a state name in code and bypasses the controller graph that the AI change will extend.

### D6: Prefab setup and HP assets
- `Assets/Data/Combat/OrcAssassinHealthConfig.asset` with `maxHp = 60` and `OrcDestroyerHealthConfig.asset` with `maxHp = 120`, both created as `HealthConfig` assets.
- On each prefab root: `HealthComponent` (its config), `Hurtbox` (team `Enemy`, health and colliders set explicitly to the root's capsule), and `EnemyDeath` (all references set explicitly, the shared config, trigger `Die`). Setting the references explicitly keeps the setup visible in the Inspector, and the `Awake` fallbacks are only a safety net.
- All prefab edits go through MCP, each followed by a console check. The scene instances inherit them, so the scene file changes only if an instance has overrides on these components (checked in the tasks).

Alternative: a prefab variant shared by both orcs. Premature with two prefabs whose models differ. The AI change can introduce one.

### D7: Hit animator: `Hit` trigger with explicit transitions, never from Death
In each orc controller, through the same kind of MCP `AnimatorController` script as D5:
- add the trigger parameter `Hit`;
- add the transitions **Idle → Hit, Move → Hit, Attack → Hit and Hit → Hit**, each with the condition `Hit`, no exit time and a 0.05 s duration. Hit → Hit restarts the clip on every hit;
- add **Hit → Idle** with exit time 1.0, a 0.1 s duration and no condition;
- leave Death with no incoming transition other than Any State → Death (D5).

Why explicit transitions instead of Any State → Hit: an Any State transition also fires from Death, so the hit trigger could pull a dying orc out of Death. Explicit sources make "never from Death" a property of the graph (spec "Hit trigger during Death"), with no extra `Dead` bool to keep in sync with `EnemyDeath`.

The adapter also sets the trigger only on non-lethal hits and calls `ResetTrigger` on `Died`, so a trigger set earlier in the same frame is not left pending (spec "Hit and death in the same frame"). The Destroyer's long `gethit` (1.79 s) restarts on almost every combo hit. That is accepted for a placeholder, and the clip can be swapped (enemy-visual rule).

Alternative: crossfading to the Hit state by name from code. Rejected for the same reason as in D5.

### D8: Plain C# `HitFlash` and `HitShake`
Both are in `Game.Enemies`, with no `MonoBehaviour`. Each has `Trigger(…)`, `Tick(dt)` and `IsActive`, and restarts at full strength on a new `Trigger`. Each is built from the sanitized timings in D9:
- `HitFlash`: `Weight` goes from 1 to 0 linearly over the flash time. A flash time of 0 never activates.
- `HitShake`: `Trigger(Vector3 pushDirection)` takes a flattened, normalised direction, or zero for no push. `Offset = envelope × (pushDirection × pushDistance + side × amplitude × sin(2π × frequency × t))`, where `envelope = 1 − t / shakeSeconds` and `side` is the horizontal perpendicular of the push direction (world X when there is no push). It is exactly zero at the end, and its size never exceeds `pushDistance + amplitude` (spec "Shake and settle": 0.13 m). A shake time of 0 never activates.

Deterministic curves keep the tests exact. A random jitter would look slightly livelier, but it would need a seeded random to be tested.

### D9: `EnemyHitFeedbackConfig`, one shared asset
`Game.Enemies.EnemyHitFeedbackConfig`: `flashSeconds = 0.1`, `flashColor = white` (HDR, intensity 1), `shakeSeconds = 0.15`, `shakeAmplitude = 0.05`, `shakeFrequency = 30`, `pushDistance = 0.08`, all `[Min(0)]`. `ToTimings()` returns an immutable `HitFeedbackTimings` with a `Sanitize(out string error)` like `DeathTimings` (negative or NaN → 0, the field named). The asset is `Assets/Data/Combat/EnemyHitFeedbackConfig.asset`. The hit **trigger name** is a serialized field on the adapter (default `Hit`), for the same reason as the death trigger (D2).

### D10: `EnemyHitFeedback` adapter
`Game.Enemies.EnemyHitFeedback : MonoBehaviour`, `[DisallowMultipleComponent]`, on the orc root. It is separate from `EnemyDeath`, so the finished death code stays unchanged.
- **Serialized:** `HealthComponent health`, `Animator animator`, `Transform model` (the `Model` child), `Renderer[] renderers`, `string hitTrigger = "Hit"`, `EnemyHitFeedbackConfig config`. Empty references are filled once in `Awake` (`GetComponent`, `GetComponentInChildren<Animator>`, the animator's transform, `GetComponentsInChildren<Renderer>` under the model). It caches the trigger hash, the `_EmissionColor` property id, one `MaterialPropertyBlock`, and the model's rest `localPosition`.
- **`Awake`:** builds `HitFlash` and `HitShake` (with zero timings and an error naming the orc when the config is missing), subscribes to `health.Damaged` and `health.Died`, and sets `enabled = false`.
- **On `Damaged(result)`:** if `result.CurrentHp > 0`, `animator.SetTrigger(hit)`. Then, for every hit, `flash.Trigger()` and `shake.Trigger(direction)`, where the direction runs from the attacker (`result.Info.Source`) to the orc, flattened, or is zero with no source. It enables the component if either is active. Only damage notifications start feedback, and `Health` raises none for a dead or invulnerable orc or for 0 damage, so the "no feedback" rules need no extra checks.
- **On `Died`:** `animator.ResetTrigger(hit)`. The flash and shake of the lethal hit keep playing.
- **`Update`:** ticks both with `Time.deltaTime`, sets `model.localPosition = rest + model.parent.InverseTransformVector(shake.Offset)`, and sets `_EmissionColor = flashColor × weight` in the property block on each renderer. When both are finished, it restores the rest position, clears the property block (`SetPropertyBlock(null)`) and sets `enabled = false`.
- The shake moves only `model` (the Animator object). With root motion off, the Animator does not write that transform, and `EnemyDeath`'s sink moves the root, so the three never fight. The collider is on the root and does not move.
- `OnDestroy` unsubscribes.

### D11: Emission on the orc materials
Through an MCP editor script, on the 21 materials in `Art/Materials/Enemies/` only: enable the `_EMISSION` keyword, set `_EmissionColor` to black, and set `globalIlluminationFlags` to `None`. Black emission looks the same as before, so the enemy-visual "renders textured" requirement is unchanged. A material without the keyword ignores `_EmissionColor` from a property block, and a WebGL build only contains the emission shader variant if a material uses it. Vendor materials are not touched.

Alternative: tinting `_BaseColor` toward a colour such as red. It needs no material edits, but it can only darken the texture, which is much harder to see than a white flash. The user chose emission.

### D12: Tests
EditMode tests in `Tests/EditMode/Enemies/`:
- `DeathSequenceTests`: one test per timing scenario in the spec (the default timeline at T + 2.5, 3.0 and 3.5 s; sinking off; zero timings finish in `Begin`; one long tick crosses every phase; `Begin` twice keeps the original schedule; `Tick` before `Begin` does nothing; `Finished` is raised once).
- `DeathTimingsTests`: each negative or NaN field is set to 0 and named in the error.
- `HitFlashTests`: weight 1 at trigger, 0.5 at half the flash time, 0 and inactive at the end; a re-trigger restarts at 1; a flash time of 0 never activates; `Tick` before `Trigger` does nothing.
- `HitShakeTests`: offset exactly zero at and after the shake time; size never above push distance plus amplitude over a sampled run; no push component with a zero direction; a re-trigger restarts the envelope; a shake time of 0 never activates.
- `HitFeedbackTimingsTests`: each negative or NaN field set to 0 and named in the error.
- `EnemyHealthConfigTests`: loads the two orc health assets with `AssetDatabase` and checks that both exist and that the Destroyer's max HP is greater than the Assassin's. The exact 60 / 120 values are not asserted, so tuning does not break tests.

Everything else (animator, colliders, removal, the combo kill counts, the visible flash and shake) is checked in Play mode with the steps in `tasks.md`.

## Risks / Trade-offs

- **[Future AI moves a dead orc]** `EnemyDeath` sets the root position every frame while dying, which would fight an AI mover. → The AI change must stop on `IsDead`. This is noted in `docs/architecture.md`.
- **[Destroy now, pooling later]** Pooling needs a `Health` reset, turning the hurtbox and colliders back on, and resetting the animator. → All of that sits in `EnemyDeath` and `Despawn()`. The current design adds no pooling code that would have to be undone.
- **[The death clip may not settle within the linger]** The clips are 1.63 s, and the linger is 2.5 s. If a designer picks `death3` (3.9 s), the body would sink mid-fall. → The linger is in the asset. Its tooltip says to keep it longer than the Death clip.
- **[Sinking through the floor looks cheap]** → It is a placeholder. A sink distance of 0 turns it off, and the body is then simply removed after the linger.
- **[Animator culling]** With `Cull Completely`, an offscreen orc may not advance its death clip. → Has no effect on gameplay, because removal is timed by `DeathSequence` and not by the animator.
- **[Scene overrides]** If the `SampleScene` instances already override the root's components, the prefab edits may not show in the scene. → The tasks check the instances for overrides after the prefab edit.

- **[Property blocks and the SRP Batcher]** A renderer with a property block drops out of SRP batching. → The block is set only during a flash (0.1 s) and cleared afterwards, so idle orcs batch as before. Revisit if waves of 8 enemies flashing together cost too much in WebGL.
- **[Emission keyword on every orc material]** It adds the emission shader variant and a small per-pixel cost. → Accepted, because the flash needs it. Turning it off again is one MCP script.
- **[Shake through a scaled model]** The `Model` child has a scale of 0.912 / 0.928. → The offset is converted with `InverseTransformVector`, so the world distance matches the config.
- **[The hit clip hides the shake, or the reverse]** → Both are short and tunable. The shake can be turned off in the asset (shake time 0), and the clip can be swapped.
- **[Future AI stagger]** The AI change decides whether a hit interrupts an attack. → The Move → Hit and Attack → Hit transitions are visual placeholders. The AI change owns them and may add conditions or remove them.

## Migration Plan

The change is additive: new scripts, three new assets, components added to two prefabs and a parameter and a transition added to two controllers. The hit feedback adds one more script and asset, a trigger and five transitions per controller, and the emission keyword on 21 materials (turned back off with one MCP script). To roll back, remove the components from the prefabs and the trigger and transition from the controllers (both through MCP), then revert the commit. The new scripts and assets can stay unused. The assistant does not delete files, so the user removes any of them.
