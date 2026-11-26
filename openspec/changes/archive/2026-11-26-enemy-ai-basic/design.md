# Design

## Context

See `proposal.md` (Why) for the motivation, and `specs/enemy-ai/spec.md` and the `enemy-visual` delta for the required behaviour. Current state that shapes the approach:

- **The level.** `SampleScene` is a single `Plane` scaled 10 × 10 (a flat 100 × 100 m floor with a mesh collider), the Player, a camera, a light, and one instance of each orc 2 m apart. There are no walls or obstacles yet. The scope plans one arena with waves of enemies.
- **The orcs.** Each prefab root has one `CapsuleCollider` and no rigidbody, `HealthComponent`, `Hurtbox`, `EnemyDeath` and `EnemyHitFeedback`. The `Model` child holds the Animator (root motion off). The model faces root +Z and the pivot is at the feet. Move holds a run clip (`run` 0.83 s for the Assassin, `run1` 0.58 s for the Destroyer), both looping. The controllers have the triggers `Die` and `Hit` and no float or bool parameters.
- **Death.** `EnemyDeath` turns off the hurtbox and colliders on `HealthComponent.Died`, then writes the root position every frame while the body sinks. `Died` is raised during `PlayerHitDetector.LateUpdate`. `docs/architecture.md` already sets the rule that AI must stop on `IsDead`.
- **Hit feedback.** `EnemyHitFeedback` moves only the `Model` child's local position. It never touches the root.
- **The player.** A `CharacterController` with a top speed of 6 m/s, untagged, no target marker. Its transform origin is about 1 m above the floor. `TagManager` has no custom layers.
- **Packages.** `com.unity.ai.navigation` 2.0.9 is already listed in `Packages/manifest.json`, but nothing uses it: the scene has no `NavMeshSurface` and no baked data. `NavMeshAgent` and the `NavMesh` queries are in the built-in AI module (`com.unity.modules.ai`), so runtime code needs no assembly reference to the package. Only the bake uses the package.
- Code lives in `Game.Runtime` (`Assets/Scripts/<Area>/`) and follows the logic / adapter / config split. EditMode tests are in `Game.Tests.EditMode`.

## Goals / Non-Goals

**Goals:**
- All decisions that are ours (state transitions, turning, when to re-path, validation, the values handed to the agent) are plain C# and covered by EditMode tests.
- The agent does what it is good at (paths, speed, stopping, avoidance), and our code does not duplicate it.
- The adapter only reads the scene, calls the logic and applies the result: no `Find*` or `GetComponent` in `Update`, no allocation per frame.
- No change to `Health`, `HealthComponent`, `Hurtbox`, hit detection, `EnemyDeath`, `EnemyHitFeedback` or the player code. The existing 185 tests stay unchanged and pass.

**Non-Goals:**
- A spawner. The orcs stay placed in the scene. The target lookup and the agent setup are built so spawned enemies work later without change.
- Moving obstacles, carving at runtime as part of the game, and runtime rebaking.
- Root motion. The run clips may slide a little against the ground at the tuned speeds. That is accepted for a placeholder.
- Reacting to hits (stagger, aggro on damage). The player's reach is far inside every aggro radius, so a hit from outside it cannot happen today.
- PlayMode tests. The agent's movement is checked by hand in Play mode, as for the other adapters.

## Decisions

### D1: Movement approach: NavMesh (chosen by the user)

Two options were compared for this level and the WebGL target. The user chose **B, NavMesh**. The comparison is kept as a record.

**Option A: direct steering with obstacle checks (no NavMesh).** Each frame the enemy turns toward the player and moves straight at them, casting its own capsule along the step and sliding along whatever it hits.

**Option B: NavMesh.** A `NavMeshSurface` is baked over the arena. Each orc gets a `NavMeshAgent` that is given the player's position as its destination and a stopping distance equal to its attack range.

| | A: direct steering | B: NavMesh |
|---|---|---|
| New package | None | None. `com.unity.ai.navigation` 2.0.9 is already installed, and the runtime is the built-in AI module. |
| WebGL | Two capsule casts per enemy per frame, negligible for 8 enemies. Nothing to bake or ship. | Supported. Pathfinding runs on the main thread. Pre-baked data adds a small asset to the build. A runtime rebake would be a frame spike, but this arena does not need one. |
| This level (flat, no obstacles) | Behaves the same as B, because the straight line is always the path. | Pathfinding gives no visible gain until the arena has walls or pillars. |
| Obstacles added later | Slides along simple, convex obstacles. Gets stuck behind concave ones (a U-shaped wall). | Walks around any obstacle that was baked. |
| Several enemies | They block each other through the capsule casts and may queue in a line. | Agent avoidance spreads them around the player, which looks better for waves of 8. |
| Testability | Steering and stopping are plain C#, tested like the rest of the code. | The agent moves the transform itself. Stopping, speed and acceleration are engine behaviour that EditMode tests cannot cover, only Play mode. |
| Fit with existing code | Same logic / adapter / config split as the player. | The agent must be stopped and disabled on death, or it pulls the sinking body back onto the NavMesh (D4). The agent's speed, acceleration and stopping distance must be copied from the AI config (D5). |
| Extra work | None beyond the code. | A NavMesh bake (scene edit plus a baked asset), an agent per prefab, the `enemy-visual` rule against navigation components relaxed, and a re-bake whenever the arena changes. |

Consequences of the choice, handled below: the agent moves the orc, so the "speed" and "stop at range" rules become engine behaviour with a small tolerance in the spec (0.1 m inside the range, 5 percent on speed). Turning stays ours (D3), so the turn rate is still tested.

### D2: Plain C# `EnemyAiStateMachine`

`Game.Enemies.EnemyAiStateMachine` holds the current `EnemyAiState` (`Idle`, `Chase`, `Attack`, `Dead`) and is built from `EnemyAiSettings` (D6).
- `Evaluate(bool hasTarget, float distance)` applies the transition table once and returns the state. It needs no delta time, because no rule depends on a timer.
  - Any state, no target: Chase and Attack → Idle.
  - Idle: `distance ≤ attackRange` → Attack; else `distance ≤ aggroRadius` → Chase.
  - Chase: `distance > loseAggroRadius` → Idle; else `distance ≤ attackRange` → Attack.
  - Attack: `distance > loseAggroRadius` → Idle; else `distance > attackRange + attackExitMargin` → Chase.
  - Dead: nothing.
- `Kill()` switches to Dead from any state. A second call does nothing.
- `event Action<EnemyAiState, EnemyAiState> StateChanged` (old, new), raised only on a real change.

Comparisons use `≤` for entering and `>` for leaving, matching the spec scenarios at exactly 8 m and 1.6 m. The attack exit margin is the hysteresis for the attack range, and the gap between the aggro and lose-aggro radii is the hysteresis for noticing. The user confirmed that enemies lose interest.

The distance is the flat distance between the orc and the player, not the path length. On this open floor they are the same. With obstacles, an orc may enter Attack across a thin wall. That is accepted until line of sight exists.

Alternative: one class per state (the State pattern). It is heavier for four states with one rule each, and the table is easier to read and test as a whole.

### D3: Plain C# `FacingSolver`: our code turns the orc, the agent does not

The agent's `updateRotation` is off. `Game.Enemies.FacingSolver.Step(float yawDegrees, Vector3 desiredDirection, float turnSpeed, float dt)` returns the new yaw: it flattens the direction, keeps the yaw when the direction is (near) zero, and otherwise turns by at most `turnSpeed × dt` the short way round (`Mathf.MoveTowardsAngle`).

The adapter chooses the direction:
- **Chase:** the agent's `desiredVelocity`, so the orc faces where it is walking around obstacles. When that is zero (the first frame of a path), it faces the player.
- **Attack:** toward the player.
- **Idle, Dead:** no turning.

Why not the agent's own rotation: `NavMeshAgent` only turns toward its path while moving, so it cannot face the player while stopped in Attack, and its `angularSpeed` is not a hard limit when the path bends sharply. One solver for both states keeps the turn rate exact and tested.

### D4: `EnemyAi` adapter on each orc root

`Game.Enemies.EnemyAi : MonoBehaviour`, `[DisallowMultipleComponent]`, `[RequireComponent(typeof(NavMeshAgent))]`.
- **Serialized:** `EnemyAiConfig config`, `HealthComponent health`, `NavMeshAgent agent`, `Animator animator`, `string movingParameter = "Moving"`, `float repathDistance = 0.25` (`[Min(0)]`, tooltip). Empty references are filled once in `Awake` (`GetComponent`, `GetComponentInChildren<Animator>`). The parameter is hashed once.
- **`Awake`:** sanitizes the config (D6) and logs any error with the field and the orc's name, applies the agent parameters (D5), builds the state machine, subscribes to `health.Died`. A missing config logs an error naming the orc and disables the component, so the orc stays in Idle.
- **`Start`:** if `agent.isOnNavMesh` is false, logs one error naming the orc ("not on a NavMesh, bake the scene's NavMeshSurface"), disables the agent and itself. This is the spec's "off the navigation area" rule, and it prevents the agent's own per-frame errors.
- **`Update`:** reads the target from `AiTargetRegistry` (D7). With none, it evaluates with `hasTarget = false` and logs the warning once. Otherwise: flat distance → `Evaluate` → apply the state to the agent → `FacingSolver` → set the root yaw → `animator.SetBool(Moving, …)` (D8). Applying the state:
  - **Chase:** `agent.isStopped = false`. If the `DestinationTracker` (below) says so, `agent.SetDestination(target.position)`. The agent snaps the destination to the nearest NavMesh point, which handles the player's origin being 1 m above the floor and a player standing off the mesh.
  - **Idle, Attack:** `agent.isStopped = true` and `agent.velocity = Vector3.zero`, so the orc stops at once instead of coasting.
- **`DestinationTracker`** (plain C#): `ShouldRepath(Vector3 target)` is true on the first call after a reset, and afterwards when the target has moved more than `repathDistance` from the last destination sent. It is reset on leaving Chase. This keeps `SetDestination` (a path query) to a few calls per second per orc instead of one per frame.
- **On `Died`:** `Kill()`, `Moving` false, `agent.isStopped = true`, `agent.ResetPath()`, `agent.enabled = false`, `enabled = false`. A disabled agent no longer writes the transform, so `EnemyDeath`'s sink owns the root from then on. `Died` arrives in `LateUpdate`, after the agent's movement for this frame, and `EnemyDeath` reads its start position at that moment, so the sink starts where the orc stood.
- `OnDestroy` unsubscribes. Editor-only gizmos draw the aggro, lose-aggro and attack radii when the orc is selected, to make the Play-mode checks visible.

The scaled game time drives both the agent and our turning, so a time scale of 0 freezes the AI.

### D5: NavMesh setup and agent parameters

**Surface.** A `NavMeshSurface` on the `Plane`, agent type Humanoid, collect objects **Current Object Hierarchy**, use geometry **Physics Colliders**. Collecting only the plane's hierarchy keeps the Player and the orcs from cutting holes in the mesh. Future static obstacles go under an arena root that the surface collects (a later level change). The baked data is saved as an asset next to the scene (the package's default, `Assets/Scenes/SampleScene/`). The bake runs through an MCP editor script using the package's editor bake call. If that script cannot reach the package's editor assembly, the user presses Bake in the `NavMeshSurface` Inspector, and the result is then checked through MCP.

**Agent on each prefab root,** set through MCP: agent type Humanoid, base offset 0 (the pivot is at the feet), radius and height matching the root capsule, `updateRotation` off, `autoBraking` on, obstacle avoidance **Low Quality** (cheaper on WebGL, enough for 8 enemies), and the avoidance priority left at its default.

**Values copied from the config in `Awake`.** A plain C# `AgentParameters.From(EnemyAiSettings)` gives `speed = moveSpeed`, `acceleration = acceleration`, `stoppingDistance = attackRange`, and `angularSpeed = 0` (turning is ours, D3). The adapter writes them to the agent. So the AI config is the only place a designer tunes them, and values typed into the agent's Inspector are overwritten at startup (said in the `EnemyAi` tooltip).

Alternative: the agent turns the orc and our code only decides states. It is less code, but loses the turn-rate rule in Attack (D3).

Alternative: `agent.updatePosition = false` and our code moves the transform from the agent's `nextPosition`. It gives back exact control of the step, but bypasses avoidance and duplicates what the agent already does.

### D6: `EnemyAiConfig` and `EnemyAiSettings`

`Game.Enemies.EnemyAiConfig : ScriptableObject` with `moveSpeed`, `acceleration`, `turnSpeedDegrees`, `aggroRadius`, `loseAggroRadius`, `attackRange`, `attackExitMargin` (all `[Min(0)]`, with tooltips) and `ToSettings()`. `EnemyAiSettings` is the immutable snapshot. `Sanitize(out string error)` returns a copy where:
- each negative or NaN field is 0;
- `loseAggroRadius < aggroRadius` raises it to `aggroRadius`;
- `attackRange > aggroRadius` lowers it to `aggroRadius`;
- the error names the first field it changed, or is null.

As with `DeathTimings`, a bad config still runs, with the corrected values, because a misconfigured enemy is easier to spot moving than frozen.

| Asset (`Assets/Data/Combat/`) | Move | Accel | Turn | Aggro | Lose | Attack | Exit margin |
|---|---|---|---|---|---|---|---|
| `OrcAssassinAiConfig` | 4.5 m/s | 40 m/s² | 540°/s | 8 m | 12 m | 1.6 m | 0.3 m |
| `OrcDestroyerAiConfig` | 3.0 m/s | 25 m/s² | 300°/s | 7 m | 11 m | 2.0 m | 0.3 m |

Both are slower than the player (6 m/s), so the player can outrun them and the lose-interest rule can be seen. The accelerations reach top speed in about 0.11 and 0.12 s, inside the spec's 0.2 s. The attack ranges are measured between the two ground positions, so they include about 0.5 m of body radius on each side. They will be retuned when enemy attacks exist.

### D7: `AiTarget` marker and `AiTargetRegistry`

`Game.Enemies.AiTarget : MonoBehaviour` on the Player registers its transform in the static `AiTargetRegistry` in `OnEnable` and removes it in `OnDisable`. `AiTargetRegistry.Current` is the one target (the latest registered, null when none). It is cleared on Play start with `[RuntimeInitializeOnLoadMethod(SubsystemRegistration)]`, like `HurtboxRegistry`, so it stays correct with domain reload turned off.

A prefab cannot hold a serialized reference to the scene's Player, and spawned enemies will have the same problem, so the target has to be found at runtime.

Alternatives: the built-in `Player` tag with `GameObject.FindWithTag` once in `Start`. It needs no new script, but it is a scene search per enemy and a string tag. A serialized player reference set on each scene instance works today but breaks for spawned enemies.

### D8: Animator: `Moving` bool

In each controller, through an MCP editor script that uses the `AnimatorController` API (never YAML):
- add the bool parameter `Moving`;
- add Idle → Move (`Moving` true) and Move → Idle (`Moving` false), each without exit time, with a 0.15 s blend;
- leave Death, Hit and Attack unchanged. Hit returns to Idle when its clip ends, and Idle → Move then fires at once if `Moving` is set. Death has no outgoing transitions, so `Moving` cannot pull it out.

The adapter sets `Moving` from the agent's real `velocity`: true above 0.1 m/s. So an orc waiting at an unreachable point or held up by another agent plays idle instead of running in place, the same rule as `PlayerAnimation`.

The Attack state is not entered in this change. Its clip waits for the attack change.

Alternative: a `Speed` float and a locomotion blend tree like the player's. It needs a walk clip in the tree and is more than the two states need now.

### D9: Tests

EditMode tests in `Tests/EditMode/Enemies/`:
- `EnemyAiStateMachineTests`: one test per transition and per spec scenario: starts Idle; Idle stays outside the aggro radius and switches at exactly the radius; Idle → Attack directly; Chase → Attack at the range; Attack stays inside the exit margin and returns to Chase beyond it; Chase and Attack → Idle beyond the lose radius and not between the radii; losing the target → Idle; `Kill()` from every state; Dead ignores every later input; `StateChanged` is raised once per real change.
- `FacingSolverTests`: the turn is capped at `turnSpeed × dt`; a 180° turn at 300°/s takes 0.6 s at 30 and 144 fps; it takes the short way round (350° to 10° turns +20°); a zero direction keeps the yaw; the vertical part of the direction is ignored.
- `DestinationTrackerTests`: the first call repaths; a target moved 0.2 m does not, 0.3 m does (with 0.25 m); after a reset the next call repaths.
- `AgentParametersTests`: speed, acceleration and stopping distance come from the settings, and angular speed is 0.
- `EnemyAiSettingsTests`: each negative or NaN field becomes 0 and is named; a small lose radius is raised and an oversized attack range is lowered, each named.
- `EnemyAiConfigTests`: loads the two orc assets with `AssetDatabase`, checks that both sanitize with no error, that the Assassin's move and turn speed are greater than the Destroyer's, and that the Destroyer's attack range is greater. Exact values are not asserted, so tuning does not break tests.
- `AiTargetRegistryTests`: register, unregister and clear, using plain `Transform`s created and destroyed in the test.

The bake, the agent's movement and stopping, avoidance, the animator and the death hand-off are checked in Play mode with the steps in `tasks.md`.

## Risks / Trade-offs

- **[Movement is engine behaviour]** Speed, acceleration, stopping and avoidance are the agent's and not covered by EditMode tests. → The spec allows small tolerances, the values handed to the agent are tested (`AgentParametersTests`), and Play mode checks them (task 7.1).
- **[Overshoot past the attack range]** The agent brakes toward its stopping distance, and a long frame can carry it a little further. → The state machine switches to Attack at the range and the adapter zeroes the velocity in that frame. The spec allows 0.1 m.
- **[Agent fights the death sink]** An enabled agent snaps its transform to the NavMesh each frame. → It is stopped, cleared and disabled in the `Died` handler (D4), in the same frame.
- **[Not on the NavMesh]** With no bake, or an orc placed off the mesh, the agent logs errors every frame. → `Start` checks `isOnNavMesh`, logs one error and turns the agent off.
- **[Re-baking]** Every change to the arena's static geometry needs a new bake, and a stale bake lets orcs walk through new walls. → Noted in `docs/architecture.md`. Moving obstacles would use `NavMeshObstacle` carving, which is out of scope.
- **[Avoidance cost on WebGL]** Avoidance runs on the main thread. → Low Quality avoidance and at most 8 agents. Measure in the WebGL test build of week 3.
- **[The player is not an agent]** Agents do not avoid the player, only stop at range. → The stopping distance is the attack range, larger than both bodies together, and the player's `CharacterController` already treats the orc capsule as a wall.
- **[Run clips slide at the tuned speeds]** The clips were not authored for 4.5 and 3.0 m/s. → Placeholder. The Animator speed can be matched later without touching the logic.
- **[Flat distance through walls]** The state rules use flat distance, so an orc behind a thin wall may stop and face the player through it. → Accepted until line of sight exists. No walls exist yet.
- **[Bake through MCP]** The bake call is in the package's editor assembly, which an MCP script may not reach. → Fallback: the user presses Bake once, and the result is checked through MCP.

## Migration Plan

Additive: new scripts, two config assets, one baked NavMesh asset, `EnemyAi` and a `NavMeshAgent` per orc prefab, `AiTarget` on the Player and a `NavMeshSurface` on the `Plane` in `SampleScene`, and one bool and two transitions per controller. To roll back, remove the components and the controller additions through MCP and revert the commit. The new scripts and assets can stay unused. The assistant does not delete files, so the user removes any of them, including the baked NavMesh asset.
