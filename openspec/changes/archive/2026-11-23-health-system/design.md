# Design

## Context

See `proposal.md` - Why. Current state that shapes this design:

- Gameplay code lives in one assembly, `Game.Runtime` (`game/Assets/Scripts/Game.Runtime.asmdef`, root namespace `Game`). Its only reference is `Unity.InputSystem`. Each feature gets a subfolder and a matching namespace: `Scripts/Movement` uses `Game.Movement`.
- EditMode tests live in `Game.Tests.EditMode` (`game/Assets/Tests/EditMode`, NUnit). They mirror the runtime folders (`Tests/EditMode/Movement/MovementSolverTests.cs`).
- `player-movement` already uses the pattern this change follows: a plain C# class with all the logic (`MovementSolver`) and a thin `MonoBehaviour` adapter (`PlayerMovement`).
- `docs/design-doc.md` asks for gameplay logic and damage rules in plain C# with EditMode coverage. It also asks for tunables in ScriptableObjects or serialized fields, and for WebGL-safe code.
- Nothing in the project deals damage yet. The first callers will be combat (player attacks), enemy AI and dodge (invulnerability).

## Goals / Non-Goals

**Goals**

- Each scenario in `specs/health/spec.md` maps to one EditMode test against the plain C# model, without needing a scene.
- One API that the player, enemies and dummies all use, whether they are called from plain C# or through the component.
- Event ordering and the death guard hold even when a listener calls back into the model during an event.

**Non-Goals**

- Deciding who may damage whom. `Health` accepts any damage and leaves team filtering to hit detection.
- Max HP changing at runtime, revive, and reset. Respawn is out of scope, and restart can recreate the object.
- Making `HealthComponent` testable in EditMode. It is checked by hand in Play mode (see Risks).

## Decisions

### D1: Namespace `Game.Combat`, not `Game.Health`

All new types go in `game/Assets/Scripts/Combat/` under `Game.Combat`. Putting a class named `Health` inside a namespace named `Game.Health` would make `Health` ambiguous: from code in `Game`, `Health` would resolve to the namespace (CS0118). Callers would have to write `Health.Health` or add aliases. Damage rules belong to the combat domain, and the later hit-detection and attack code can live next to them.

- **Alternative: `Game.Health` with a `HealthModel` class.** This avoids the clash but renames the class the brief asked for.
- **Alternative: `Game.Damage`.** This also works, but it is narrower than the combat code that will arrive next.

### D2: Plain C# `Health` owns every rule

`Health` is a `sealed` class with no Unity object references. It has a constructor `Health(int maxHp)` that throws `ArgumentOutOfRangeException` for values below 1. Its members are `MaxHp`, `CurrentHp`, `IsDead`, `IsInvulnerable { get; set; }`, `TakeDamage(DamageInfo)`, `Heal(int)`, and the events `event Action<DamageResult> Damaged` and `event Action Died`. `TakeDamage` and `Heal` return `void`. Callers that need the outcome subscribe to the events or read `CurrentHp`.

- **Alternative: return a bool or a result from `TakeDamage`.** This is handy for hit-stop decisions, but no caller exists yet. Adding a return value later does not break callers, so it waits until combat needs it.

### D3: `DamageInfo` is a readonly struct with a constructor

The fields are `int Amount`, `GameObject Source` (may be `null`) and `Team SourceTeam`. They are set only through a constructor. Later fields (knockback, hit direction, stagger) will be added as optional constructor parameters with defaults, so existing `new DamageInfo(10, go, Team.Player)` calls keep compiling. This covers the spec's "MUST NOT require existing callers to change".

- **Alternative: a class.** One allocation per hit is GC pressure that WebGL handles badly during crowd fights.
- **Alternative: public mutable fields.** This allows object-initializer syntax, but a value could change after it was raised in an event. Readonly is safer and costs nothing.
- `Source` is a `GameObject` and not `object` or an interface, because every real source will be a scene object, and the type stays clear in the Inspector-facing event. Tests pass `null`.

### D4: The `Damaged` event carries a `DamageResult`

`readonly struct DamageResult { DamageInfo Info; int HpRemoved; int CurrentHp; }`. The spec requires the notification to report both the damage as given and the HP actually removed (overkill), so a bare `DamageInfo` is not enough. `CurrentHp` saves the HUD a second lookup.

### D5: State is updated before events are raised, and death is latched first

`TakeDamage` follows this order:

1. Return early if `Amount <= 0`, `IsDead` or `IsInvulnerable`.
2. Compute the removed HP, `min(Amount, CurrentHp)`, and update `CurrentHp`.
3. If `CurrentHp == 0`, set `IsDead = true` and note that this call caused the death.
4. Raise `Damaged`.
5. If this call caused the death, raise `Died`.

`IsDead` is set before any event runs. A listener that deals more damage during `Damaged` therefore hits the early return, so `Died` can only fire once (spec scenario "Death fires once even if a listener deals damage"). `Heal` uses the same guard and raises no event. The brief does not ask for a heal event, and adding `Healed` later breaks nothing.

- **Alternative: compute `IsDead` from `CurrentHp == 0`.** This is equivalent in practice, but a separate latch makes "this call caused the death" explicit and robust if a future change adds revive or temporary HP.

### D6: `Team` enum: `Neutral = 0`, `Player`, `Enemy`

`Neutral` is the default value, so a default-constructed `DamageInfo` (for environmental damage, or a field someone forgot to set) is not mistaken for player or enemy damage.

### D7: `HealthConfig` ScriptableObject holds max HP only

`[CreateAssetMenu(menuName = "Game/Health Config")]` with `[SerializeField, Min(1)] int maxHp = 100`, exposed through a read-only property. The 100 default is a placeholder that keeps a fresh asset valid. Real values per entity are chosen in the combat and enemy changes. Elites and dummies get their own assets, so one HP value never lives in several prefabs.

### D8: `HealthComponent` is a thin adapter

- `[SerializeField] HealthConfig config`. `Awake` builds `Health` from it and subscribes its forwarders. If `config` is null, it logs `Debug.LogError` with the object name (passing the object as context), leaves `Health` null and sets `enabled = false`.
- It exposes `Health` (the model, for code that wants everything) plus convenience members: `CurrentHp`, `MaxHp`, `IsDead`, `IsInvulnerable`, `TakeDamage(DamageInfo)` and `Heal(int)`. These forward to `Health` and do nothing when `Health` is null. This is how the spec's "the component takes no damage" holds without exceptions.
- Two kinds of events: C# `event Action<DamageResult> Damaged` and `event Action Died` for scripts, and serialized `UnityEvent<DamageResult> onDamaged` and `UnityEvent onDied` for responses wired in the Inspector. Both kinds are raised from the same forwarders, so the order matches the model.
- `OnDestroy` unsubscribes the forwarders. No `Update`, so there are no per-frame lookups.
- Editor-only verification aid: `#if UNITY_EDITOR` `[ContextMenu]` items "Debug: Take Damage" and "Debug: Heal", driven by a serialized `debugAmount` (default 10). They make the manual Play mode check possible before hit detection exists, and they are stripped from builds.

- **Alternative: expose only `Health` and skip the forwarding members.** This means less code, but every caller would need a null check for the missing-config case, and Inspector wiring would need its own adapter anyway.

## Risks / Trade-offs

- **[A listener exception stops the event chain]** If a `Damaged` listener throws, later listeners and `Died` do not run for that hit, but state is already updated (D5). → Accepted. Listeners are our own code, and swallowing exceptions would hide bugs. The model stays consistent either way.
- **[The component is not covered by EditMode tests]** `Awake` does not run for components added in EditMode tests. → All rules sit in `Health`, which is fully tested. The component is checked by the manual Play mode steps in `tasks.md` (config, Inspector event, missing config).
- **[`GameObject` source in a plain C# struct]** This ties `DamageInfo` to `UnityEngine`, though not to `MonoBehaviour`. → Acceptable under `AGENTS.md`, which bans `MonoBehaviour` dependencies, not engine types. Tests pass `null`.
- **[Integer HP limits fractional effects]** Damage multipliers or damage over time will need rounding. → Decided with the user. Round at the caller when such effects arrive.
- **[The invulnerability flag is a bare toggle]** Two systems toggling it (dodge and a future spawn shield) could clear each other's state. → Only dodge is planned. If a second source appears, replace the bool with a counter or a set of reasons. That is an internal change and the spec stays the same.

## Migration Plan

None. This adds new code only. Nothing references it until later changes. Rollback means reverting the commit.
