# Architecture

A guided tour of how the code in this repository is organised and why.

For the game itself see [design-doc.md](design-doc.md) (vision, pillars, controls) and [scope.md](scope.md) (what is in and out of the slice).

## 1. Overview

An isometric action game vertical slice: a sword-wielding player against waves of orcs in the `FortArena` scene, plus a dungeon level (`Dungeon`) in progress. It is built with **Unity 6, C# and the new Input System**, targeting **WebGL**. It is a portfolio project built by one developer working with an AI coding assistant, so the process (specs, tests, a decision log) is part of the deliverable as much as the game.

Two rules shape almost every file:

1. **Gameplay rules are plain C# classes with no `MonoBehaviour` dependency.** State machines, movement math and damage rules can be tested without starting Unity's runtime.
2. **`MonoBehaviour`s stay thin.** They only connect the engine (input, transforms, animator, physics) to the plain C# logic. They contain no gameplay decisions.

Everything tunable (speeds, timings, hit points) lives in `ScriptableObject`s or serialized fields, never as magic numbers in logic.

## 2. Architecture at a glance

```mermaid
flowchart TD
    Input["Input System actions<br/>Player/Move, Attack, StrongAttack, Guard, Dash, Jump"]

    subgraph Adapters["Thin MonoBehaviour adapters (scene layer)"]
        PMob["PlayerMobility"]
        PG["PlayerGuard"]
        PC["PlayerCombat"]
        PM["PlayerMovement"]
        PA["PlayerAnimation"]
        HC["HealthComponent"]
    end

    subgraph Logic["Plain C# logic (no Unity objects, unit tested)"]
        MSM["MobilityStateMachine"]
        GSM["GuardStateMachine"]
        CSM["ComboStateMachine"]
        MS["MovementSolver"]
        H["Health"]
    end

    subgraph Config["Tuning data (ScriptableObjects)"]
        MCfg["MobilityConfig → MobilityTimings"]
        GCfg["GuardConfig → GuardSettings"]
        CC["ComboTreeConfig → ComboTimings"]
        HCfg["HealthConfig"]
        MSet["MovementSettings"]
    end

    Input --> PMob --> MSM
    Input --> PG --> GSM
    Input --> PC --> CSM
    GCfg --> PG
    PG -- "Health.Interceptor (block, parry)" --> HC
    Input --> PM --> MS
    MCfg --> PMob
    CC --> PC
    HCfg --> HC --> H
    MSet -.-> PM
    PMob -- "TryCancel / StartDashAttack / attack gate" --> PC
    PMob -- "invulnerability (dash)" --> HC
    PC -- "invulnerability (move windows)" --> HC
    PMob -- "phase, dash displacement, launch speed" --> PM
    PMob -- "PhaseChanged" --> PA
    PC -- "AttackStarted / StateChanged / IsBusy / lunge" --> PM
    PC -- "StateChanged" --> PA
    PM -- "CharacterController velocity" --> PA
    PA --> Animator["Animator (Player.controller)"]
    PM --> CharCtrl["CharacterController"]
```

Read it top to bottom: input arrives at an adapter, the adapter feeds a plain C# object, and the result is applied back to the engine (move the character, play an animation). The tuning data flows in from the side. The diagram shows the player only; enemies, camera, HUD, visuals and audio follow the same shape (sections 4.5 to 4.17).

## 3. The core pattern: logic, adapter, config

Every feature follows the same three-part split:

| Part | What it is | Example (combat) | Example (health) |
|---|---|---|---|
| **Logic** | Plain C# class, no `MonoBehaviour`. Advanced with explicit inputs such as a delta time. | `ComboStateMachine` | `Health` |
| **Adapter** | Thin `MonoBehaviour`. Reads input or scene state, calls the logic, applies the result. | `PlayerCombat` | `HealthComponent` |
| **Config** | `ScriptableObject` holding tunable values, converted to an immutable, engine-free snapshot for the logic. | `ComboConfig` → `ComboTimings` | `HealthConfig` |

Why this split:

- **Testability.** The logic takes a delta time instead of reading `Time.deltaTime`, so a test can run a three-hit combo at 30, 60 or 144 fps in milliseconds.
- **Reviewability.** A reader can judge the rules (the part that matters) without wading through Unity plumbing, and the adapters are short enough to read at a glance.
- **Designer-friendly tuning.** Timings are edited in the Inspector on an asset, so no recompile is needed to retune combat feel.
- **WebGL safety.** The logic uses no threads, files or blocking waits, so it cannot break the WebGL target.

## 4. Module tour

All gameplay code is in `game/Assets/Scripts/`, in one assembly (`Game.Runtime`), split by folder into namespaces:

| Folder / namespace | What it holds | Sections |
|---|---|---|
| `Movement` (`Game.Movement`) | Player movement, dash, jump, animation driver | 4.1, 4.9 |
| `Combat` (`Game.Combat`, `Game.Combat.Moves`; `Guard/` is a folder in `Game.Combat`) | Combo tree, move frame data, health, hits, hitstop, player stun and death, guard and parry, victory | 4.2–4.4, 4.8, 4.11, 4.12 |
| `Enemies` (`Game.Enemies`, `Game.Enemies.Waves`; `Crowd/` is a folder in `Game.Enemies`) | Orc AI, attack, stun, knockback, airborne juggle, death, crowd behaviour, waves | 4.5–4.7, 4.10, 4.13 |
| `Cameras` (`Game.Cameras`) | Follow camera and floor-height tracking | 4.14 |
| `Levels` (`Game.Levels`) | Dungeon layout rules (the builder is in `Assets/Editor/`) | 4.15 |
| `Visuals` (`Game.Visuals`) | Combat feedback, telegraphs, trails, shake, wall fade, torches | 4.16 |
| `UI` (`Game.UI`) | HUD: lifebar, combo meter, moves list, end screens | 4.8, 4.17 |
| `Audio` (`Game.Audio`) | Background music, with a Web Audio path for WebGL | 4.18 |

Editor-only tools (`Game.Editor`, `Assets/Editor/`): the dungeon builder, the Kenney material remap, the `MovePoint` Inspector drawer, the post-build music copy and the hero mesh builder. `Assets/Scripts/Throwaway/` (`Game.Throwaway`) holds a probe asset kept from the move-timing migration.

### 4.1 Movement (`Game.Movement`)

Purpose: camera-relative ground movement that feels responsive and cannot be exploited (no faster diagonals).

| Script | Role |
|---|---|
| `MovementSolver` | **Logic.** Turns a move input plus the camera yaw into a horizontal velocity and a facing angle. Clamps the input vector (not each axis) so diagonals never exceed max speed, scales speed with partial stick deflection, and turns at a configurable rate. `SnapFacing` sets the facing instantly at the start of an attack. |
| `MovementState` | Small immutable result of one solver step: velocity and yaw. |
| `MovementSettings` | Tunables (max speed, turn rate) and their defaults, shared by the component and the tests. |
| `PlayerMovement` | **Adapter.** Reads `Player/Move`, resolves the camera yaw (with a serialized fallback so it works before a camera exists), calls the solver and applies the result through a `CharacterController` so walls stop the player. Applies gravity through `VerticalMotion`. While a combo is active it ignores move input and applies the attack lunge instead. With `PlayerMobility` present, a dash moves it by the dash displacement (no turning), a dash recovery or landing holds it still, and the jump's launch speed is applied on takeoff (section 4.9). A plunge or air attack holds the vertical speed. While stunned it neither moves nor turns; while guarding it stands still but turns toward the input to aim the block. `PlayerCombat`, `PlayerMobility`, `PlayerStun` and `PlayerGuard` are optional serialized references, filled with `GetComponent` in `Awake` when left empty (so they show None in the Inspector outside Play mode). `EnterDeadMode()` and `Freeze()` (victory) lock input and horizontal motion but keep gravity. |
| `PlayerAnimation` | **Adapter.** Drives the Animator. Locomotion is a blend tree fed by the real horizontal speed of the `CharacterController`, so pushing into a wall plays idle, not run. It also crossfades into the attack animations when the combo state changes, and into the dash, dodge and jump animations when the mobility phase changes (section 4.9). It contains no gameplay rules. |

### 4.2 Combat (`Game.Combat`): the combo tree

Purpose: a Devil May Cry style two-button sword combo. Left click (Normal) chains N1 → N2 → N3 → N4; right click (Strong) starts S from idle or branches off the chain into a finisher (NS, NNS, NNNS). The moves list names them: LLLL Swordplay, LLLR Vortex, LLR Severance, LR Backslash, R Rising Strike. Specs: `player-combat`, plus the open changes `branching-combo`, `air-combo`, `phase-relative-windows`, `launcher-juggle`.

The combo is a tree of moves identified by a step number: N1–N3 are steps 1–3, the dash attack 4 (4.9), the plunge 5, N4 6, S 7, NS 8, NNS 9, NNNS 10, and the air attacks 11 and 12 (4.12).

| Script | Role |
|---|---|
| `ComboStateMachine` | **Logic.** The whole attack timeline: phases (Idle, Attack, Recovery) and the current step; `PressAttack(AttackButton)` follows the successor table inside a Chain window; a one-press buffer that keeps its button (the last press wins); finishers' recoveries always play, with only a buffered restart near the end; `TryCancel()` for dash, jump and guard (only inside a Cancel window); `ForceEnd()` for stun and death; an exact per-tick lunge distance; every Hit window as its own boundary (`HitIndexThisTick`, `HitWindowIdThisTick`, so multi-hit moves hit once per window). A move with an end turn (NS) raises `MoveEndTurn` and flips the facing. Raises `StateChanged` and `AttackStarted`. Timing is state-machine time, not animation events, so it is deterministic and testable. |
| `ComboTimings` | Immutable snapshot of the tree: the moves, a successor table, the normal and strong openers, the dash attack, plunge and air moves. Validates itself and returns an error naming the move and field. The old constructor still builds the linear three-hit combo. |
| `AttackStepConfig` | Plain data for one move: its `MoveData` (4.11), lunge, damage per hit, extra hits, hitbox(es), stun, knockback (4.13), air effect (`launchHeight`, `airHoldFrames`, `slamsAirborne`) and end turn. |
| `ComboConfigBase`, `ComboTreeConfig`, `ComboConfig` | **Config.** `ComboTreeConfig` is the shipped tree (`Assets/Data/Combat/PlayerComboTreeConfig.asset`); `ComboConfig` is the old three-hit combo kept as a fallback (`PlayerComboConfig.asset`). Both derive from `ComboConfigBase` and convert to `ComboTimings`. |
| `IAttackGate` | One-member interface (`BlocksAttackPress`) that lets another component veto attack presses, so Combat never depends on Movement. |
| `PlayerCombat` | **Adapter.** Ticks the state machine with game time, reads `Player/Attack` and `Player/StrongAttack` (one press per button press) unless the registered `IAttackGate` blocks it, validates the config and disables itself with a clear error if it is invalid. `StartDashAttack(distance, seconds)` enters step 4, `StartPlunge()` step 5. Runs early in the frame (execution order -50). |

The plunge (step 5) is an air-to-ground slam started by an attack press in the air or as the third air move; `MobilityPhase.Plunge` owns the hang and dive (4.9) and `PlungeImpactFeedback` sells the landing.

### 4.3 Health and damage (`Game.Combat`)

Purpose: one hit-point model shared by the player, enemies and training dummies.

| Script | Role |
|---|---|
| `Health` | **Logic.** Integer HP, damage, healing, invulnerability counted per source (the dash and a move's Invulnerability windows do not end each other; no timers of its own), an optional `Interceptor` (`IDamageInterceptor`) that may change a hit before it applies (the guard, 4.12), and `Damaged` and `Died` events. State is updated before events are raised and death is latched, so a listener that deals more damage cannot make `Died` fire twice. |
| `DamageInfo` | Immutable description of one hit: amount, source object and source team, plus optional stun seconds, hitstop, knockback, `AirHit` (launch, hold, slam) and a `Guarded` flag. New fields are added as optional constructor parameters without breaking callers. |
| `DamageResult` | What actually happened: damage removed and HP left, raised with `Damaged`. |
| `Team` | `Neutral`, `Player`, `Enemy`. `Neutral` is the default so an unset value is never mistaken for a real side. |
| `HealthConfig` | **Config.** Max HP as a `ScriptableObject`. |
| `HealthComponent` | **Adapter.** Builds `Health` from the config, re-raises its events as C# events and as Inspector-wired `UnityEvent`s, and offers editor-only debug context menu items. |

Status: the health model is built and tested. The player's attacks now deal damage through hit detection (4.4).

### 4.4 Hit detection (`Game.Combat`)

Purpose: connect an attack's swing to the health of whatever it hits.

The hit window is part of the combo timeline: each move in the combo config has one or more Hit windows (4.11), each with its own damage and hitbox (center and size in the attacker's local space). `ComboStateMachine` opens and closes the window as extra boundaries, so it is exact at any frame rate, follows pause, and is cut at once by a chain or a cancel. It exposes `HitStepThisTick`, `HitSwingIdThisTick`, `IsHitWindowOpen`, `SwingId` and `HitWindowOpened`/`HitWindowClosed`.

| Script | Role |
|---|---|
| `TeamRules` | **Logic.** `CanHit(attacker, target)`: a Neutral attacker hits everyone, any other attacker hits every team but its own. |
| `SwingHitTracker` | **Logic.** Remembers which `Health` the current swing has hit, cleared when the swing id changes, so each target is hit once per swing. |
| `HitResolver` | **Logic.** From the candidates in a hitbox, picks the targets to damage: drops null health, the attacker itself, forbidden teams and already-hit targets. |
| `HurtboxRegistry` | Static collider-to-`Hurtbox` map, so an overlap result is resolved by a dictionary lookup, not `GetComponent`. Cleared on every Play start. |
| `Hurtbox` | **Adapter.** Makes an object hittable: links its colliders to a `HealthComponent` and a team. Logs an error and disables itself without health. |
| `PlayerHitDetector` | **Adapter.** In `LateUpdate`, if a hit window was open this frame, runs one non-allocating `Physics.OverlapBoxNonAlloc` with that attack's box, resolves targets and applies `DamageInfo(damage, player, team, stunSeconds)`, where `stunSeconds` is the current attack's `AttackStepConfig.stunFrames`; the move's hitstop goes with it. Editor-only Gizmos draw the four boxes (the dash attack's in light blue) when selected, and the active box filled in Play mode. |
| `TrainingDummy` | A static capsule on the Enemy team with 500 HP (`DummyHealthConfig`) that logs each hit. Prefab: `Assets/Prefabs/TrainingDummy.prefab`. |

Limits: one box sampled once per frame (not swept), no hits during recoveries, and the overlap mask is Everything until a hurtbox layer is added.

**How the hit windows and boxes were set (change `attack-hit-timing`).** Damage lands the first frame the window is open with a target in the box, so the window start is the moment the sword must look like it touches. The values were measured, not guessed: the player model was sampled in a preview scene with `AnimationClip.SampleAnimation` at 60 Hz and the sword tip (the sword mesh's vertex farthest from the grip) was read in the player's local space (z forward, origin at the middle of the body capsule, so the floor is about 1 m below it). The tip first passes 1.0 m in front of the player at about 0.228 s (Attack1, `Sword_Regular_A`), 0.238 s (Attack2, `_B`) and 0.652 s (Attack3, `_C`, whose 0.6 s wind-up is why it is late). The windows were then 0.23 to 0.29 s, 0.24 to 0.29 s and 0.655 to 0.74 s; they are now authored as frames 14 to 17, 14 to 17 and 39 to 44. The boxes sit lower (centre y -0.35 and -0.5, bottom at -1.1) and stop just past the blade's reach (z 1.8 and 2.2); the earlier boxes were centred 1 m above the origin, over an orc's head. `PlayerComboConfigTests` holds the crossing times and fails if a window drifts more than 0.03 s from them. If the animations or the sword change, repeat the measurement and update the config and the test constants together.

**How the dash attack's box was set (change `player-dash-and-jump`).** The same method, with the sword mesh's whole vertex set instead of the tip: `Sword_Dash_RM` was sampled on a temporary copy of the model at the animation speed the attack plays at (1.44), and the sword's extent in the player's local space was taken over the hit window (0.15 to 0.30 s). The slash sweeps from the left, across the front, to the right: x from -0.8 to 1.7, y from -0.6 to 0.6, z from -0.5 to 1.8. The box is centre (0.45, 0, 0.65), size (2.5, 1.2, 2.3). Narrower windows (0.17 to 0.28 s, 0.19 to 0.28 s) gave nearly the same extent, so the window was left alone. Unlike the other boxes it is centred on the blade at hip height. A test swing into a copy of the training dummy removed 20 HP once.

### 4.5 Enemies (`Game.Enemies`): health and death

Purpose: the two orc placeholders (`OrcAssassin`, `OrcDestroyer`) can be hit, die, and be removed. The orcs use the same health and hurtbox as the training dummy, so hit detection is unchanged.

Each orc prefab root holds a capsule, `HealthComponent` (its own HP asset: `OrcAssassinHealthConfig` 60, `OrcDestroyerHealthConfig` 120), `Hurtbox` (team Enemy) and `EnemyDeath`. The Model child holds the animator, whose controller has the trigger `Die` and an Any State to Death transition.

| Script | Role |
|---|---|
| `DeathTimings` | **Logic.** Immutable linger, sink time and sink distance. `Sanitize(out error)` turns negative or NaN fields into 0 and names the first bad one. |
| `DeathSequence` | **Logic.** The timeline Alive, Lingering, Sinking, Done, with overshoot carried across phases (frame-rate independent). `SinkOffset` and a `Finished` event raised once. A second `Begin()` is ignored, so removal time never moves. |
| `EnemyDeathConfig` | **Config.** `ScriptableObject` with the three timings (`Assets/Data/Combat/EnemyDeathConfig.asset`, shared by both orcs). |
| `EnemyDeath` | **Adapter.** Disabled while the orc is alive, so it costs nothing per frame. On `HealthComponent.Died` it turns off the hurtbox and body colliders, sets the `Die` trigger, and then ticks `DeathSequence` and sinks the root. On `Finished` it calls `Despawn()`. |

`Despawn()` is the one removal step (`Destroy` today). A wave or pooling change replaces it, and must then also reset health, turn the hurtbox and colliders back on, and reset the animator.

**Hit feedback.** A hit that removes HP shows on the orc through a Hit clip, a white flash and a short shake:

| Script | Role |
|---|---|
| `HitFeedbackTimings` | **Logic.** Immutable flash time and colour, shake time, amplitude, frequency and push distance. `Sanitize(out error)` works like `DeathTimings`. |
| `HitFlash` | **Logic.** `Weight` goes 1 to 0 linearly over the flash time. `Trigger()` restarts it. A flash time of 0 never activates. |
| `HitShake` | **Logic.** An offset of a side-to-side jitter plus a push away from the attacker, both fading to exactly zero (never more than push plus amplitude, 0.13 m by default). |
| `EnemyHitFeedbackConfig` | **Config.** `ScriptableObject` (`Assets/Data/Combat/EnemyHitFeedbackConfig.asset`), shared by both orcs. |
| `EnemyHitFeedback` | **Adapter.** Disabled while idle. On `HealthComponent.Damaged` it sets the `Hit` trigger (only if HP is left), then triggers the flash and the shake. On `Died` it resets the `Hit` trigger. `Update` moves only the `Model` child and sets the emission through `CharacterTint` (4.11), clearing both when done. The root and the collider never move. |

**Flash.** Under URP Lit the flash was invisible (URP Lit needs the `_EMISSION` keyword, which a property block cannot set). Since the move to the cel shader `Game/ToonLit`, which reads `_EmissionColor` directly, the flash shows (see `docs/art-direction.md`). The shake works (tuned to amplitude 0.07, push 0.11). Since the hit-stun change (4.8) every non-lethal hit sets the `Hit` trigger, including during a swing, except while the orc is down after a launch (4.13). The controllers use explicit transitions Idle, Move, Attack and Hit to Hit (trigger `Hit`) and Hit to Idle at the end of the clip, and there is no Any State to Hit, so a hit can never pull a dying orc out of Death.

**Rule for future enemy AI and movement: stop on `HealthComponent.IsDead`.** `EnemyDeath` sets the root position every frame while the body sinks, so an AI mover that keeps running would fight it. Hits on a dying orc do nothing because `Health` already latches death and the hurtbox is off.

### 4.6 Enemy AI (`Game.Enemies`): notice, chase, stand and face

Purpose: an orc notices the player, runs at them over a baked NavMesh, stops in attack range and turns to face them. The Attack state only decides that the orc stands and faces the player; the swing itself is section 4.7. Spec: `enemy-ai`.

**States.** Decided by the flat (horizontal) distance to the player against three radii, in `EnemyAiStateMachine`:

| From | Condition | To |
|---|---|---|
| any | no target | Idle (from Chase and Attack) |
| Idle | distance ≤ attack range | Attack |
| Idle | distance ≤ aggro radius | Chase |
| Chase | distance > lose-aggro radius | Idle |
| Chase | distance ≤ attack range | Attack |
| Attack | distance > lose-aggro radius | Idle |
| Attack | distance > attack range + exit margin | Chase |
| any | `Kill()` | Dead (final, ignores everything) |

The gap between aggro and lose-aggro is the hysteresis for noticing; the exit margin is the hysteresis for the attack range.

**Who does what.** The `NavMeshAgent` owns paths, speed, acceleration, stopping and avoidance. Our code owns the decisions and the turning: the agent's `updateRotation` is off and `angularSpeed` is 0, and `FacingSolver` turns the root at no more than the turn speed (toward the agent's desired velocity in Chase, toward the player in Attack). So an orc can face the player while standing still, and the turn rate is exact and tested.

| Script | Role |
|---|---|
| `EnemyAiSettings` | **Logic.** Immutable tunables. `Sanitize(out error)`: negative or NaN becomes 0, a lose radius below the aggro radius is raised, an attack range above the aggro radius is lowered, the first change is named. |
| `EnemyAiState`, `EnemyAiStateMachine` | **Logic.** The table above. `Evaluate(hasTarget, distance)`, `Kill()`, `StateChanged` raised only on a real change. |
| `FacingSolver` | **Logic.** New yaw after turning at most `turnSpeed × dt` the short way round; the vertical part of the direction is ignored. |
| `DestinationTracker` | **Logic.** The re-path rule: `SetDestination` is called on the first Chase frame and then only when the target has moved more than 0.25 m from the last destination sent, so a path query happens a few times a second, not every frame. |
| `AgentParameters` | **Logic.** Speed, acceleration, stopping distance (= attack range) and angular speed 0 that the adapter writes to the agent. The AI config is the one place to tune them. |
| `EnemyAiConfig` | **Config.** `ScriptableObject` per enemy type: `OrcAssassinAiConfig` and `OrcDestroyerAiConfig` in `Assets/Data/Combat/`. |
| `AiTarget`, `AiTargetRegistry` | **Marker and registry.** `AiTarget` on the Player registers its transform in `OnEnable` and removes it in `OnDisable`. Enemies read `AiTargetRegistry.Current`, so there is no scene search and spawned enemies work unchanged. Cleared on every Play start. |
| `EnemyAi` | **Adapter** on each orc root, with a `NavMeshAgent`. Reads the target, evaluates, applies the state to the agent, turns the root and sets the animator `Moving` bool from the agent's real velocity (above 0.1 m/s). Logs one error for a bad or missing config, one error if the orc is not on a NavMesh, and one warning if there is no target; in those cases the orc stays idle. |

**Death hand-off.** On `HealthComponent.Died`, `EnemyAi` kills the state machine, clears `Moving`, stops and clears the agent path, disables the agent and disables itself, in the same frame. A disabled agent no longer writes the transform, so `EnemyDeath`'s sink owns the root from then on (`Died` arrives in `LateUpdate`, after this frame's agent movement, so the body sinks from where it stood). `EnemyDeath` and `EnemyHitFeedback` are unchanged.

**Animation.** Each orc controller has the bool `Moving` with Idle to Move (true) and Move to Idle (false), no exit time, 0.15 s blend. Move is now a 2D locomotion blend tree on `MoveX`/`MoveZ` for circling (4.13). Death has no outgoing transition, so `Moving` cannot pull it out, and after a Hit the animator returns through Idle into Move if `Moving` is set.

**NavMesh setup.** Each scene bakes its own `NavMeshSurface` (agent type Humanoid, Physics Colliders) over its static level geometry only, so the Player and the orcs never cut holes in the mesh: `Assets/Scenes/FortArena/NavMesh-Arena.asset`, `Dungeon/NavMesh-Dungeon.asset` and `SampleScene/NavMesh-Plane.asset`. **Re-bake whenever the arena's static geometry changes**: a stale bake lets orcs walk through new walls. Future static obstacles go under the object the surface collects. Agents use Low Quality avoidance, which is cheaper on WebGL.

**Movement option comparison (short).** Direct steering with capsule casts would behave the same on today's flat, empty floor and is fully unit-testable, but it gets stuck behind concave obstacles and makes enemies queue instead of spreading around the player. The NavMesh walks around any baked obstacle and spreads enemies, at the cost of engine-owned movement that EditMode cannot test, a bake step and one baked asset. The user chose NavMesh; the values handed to the agent are tested and the movement is checked in Play mode.

### 4.7 Enemy attack (`Game.Enemies`, `Game.Combat`): orcs swing at the player

Purpose: an orc in Attack range swings at the player with a timed wind-up, hit window, recovery and cooldown, and damages the player through the same hit path the player uses. Animation-only telegraph, no knockback. Spec: `enemy-attack`.

**Timeline.** `EnemyAttackTimeline` runs Ready, WindUp, Active (the hit window), Recovery, Cooldown, then Ready. It is driven by delta time (exact at any frame rate, a long frame carries across phases, `dt = 0` pauses). `TryBegin` is only accepted in Ready. `Cancel` clears the hit flag, raises `HitWindowClosed` once if the window was open and starts no cooldown. Each swing gets a new `SwingId`.

**Commit and cancel rules.** A swing is committed once it starts: the orc stops turning and the hitbox keeps the facing it had at the start. A player hit interrupts it only through a stun (4.8), which Armor windows block. The orc's death, or the player's death (no target, so Idle), also cancels it. A swing is requested only when the orc faces the player within the config's tolerance (20°).

| Script | Role |
|---|---|
| `EnemyAttackSettings` | **Logic.** Immutable tunables: the swing's `MoveData` (wind-up at least 15 frames), cooldown, player stun, damage (at least 1), hitbox centre and size, start-facing tolerance. `Sanitize(out error)` names the first bad field. |
| `EnemyAttackTimeline` | **Logic.** The phases above, `TryBegin`, `Tick`, `Cancel`, `IsSwinging`, `HitOpenThisTick`, `SwingId`, `HitWindowOpened`/`HitWindowClosed`. |
| `EnemyAttackConfig` | **Config.** One `ScriptableObject` per enemy type in `Assets/Data/Combat/`. In startup / active / recovery / cooldown frames: `OrcAssassinAttackConfig` 29 / 5 / 17 / 36, damage 8; `OrcDestroyerAttackConfig` 48 / 11 / 84 / 72, damage 25. |
| `EnemyAttack` | **Adapter**, execution order 100. `Update` ticks the timeline, `LateUpdate` scans the hitbox while the window is open, `TryStartSwing(angle)` starts a swing, `Cancel()`, `IsSwinging`. It sets the animator bool `Attacking`. Died cancels it. Logs one error for a missing config or bad hitbox. Editor-only gizmos: outline when selected, filled while the window is open. |
| `HitScanner` (`Game.Combat`) | The one overlap, hurtbox lookup, `HitResolver.Resolve` and `TakeDamage` routine, used by `PlayerHitDetector` and `EnemyAttack`. `Scan` takes an optional `stunSeconds` (and hitstop) that rides on `DamageInfo.StunSeconds` (`Health` ignores it; listeners of `Damaged` decide whether it stuns). Collider buffer and lists are reused (no allocation per scan). |
| `HealthLogger` (`Game.Combat`) | Logs "name took N from source (team), HP cur/max" on `Damaged` and "name died" on `Died`. On the Player (and any object a developer wants to watch). |

**Shared hit path.** `AttackerInfo` gained an optional `OnlyTarget` team. `HitResolver.Resolve` drops any target whose team differs from it, so orcs scan with `OnlyTarget = Player` and ignore each other, Neutral dummies and themselves. With `OnlyTarget` null the results are the old ones for every team pair. `SwingHitTracker` still limits each swing to one hit per target.

**The player is hittable.** The Player in each scene has a `HealthComponent` (`PlayerHealthConfig`, 100 HP), a `Hurtbox` (team Player) and a `HealthLogger`. The player's own attacks do not hurt the player (the player's team is not in its own target list). The player's death is handled in 4.8.

**AI integration.** `AiTarget` takes the optional `HealthComponent` and `AiTargetRegistry.CurrentHealth` exposes it; both are cleared on unregister and on every Play start. `EnemyAi` treats a dead target as no target, passes `IsSwinging` to `EnemyAiStateMachine.Evaluate(hasTarget, distance, swinging)` (a running swing keeps the Attack state, so the distance rules cannot pull the orc out of it), skips turning while swinging, requests a swing after turning, and cancels the attack on Idle and on death.

**Animator.** Each orc controller has the bool `Attacking`. Idle, Move and Hit go to Attack when it is true (no exit time, 0.05 s); Attack goes back to Idle when it is false or at the end of the clip (0.4 s blend). Assassin uses clip `atack17` at state speed 1.3; Destroyer uses `atack1` (`atack2` has root motion and is kept for a future special attack). `Moving`, `Hit` and `Die` are unchanged, and Death still cannot be left.

**Frame order for an orc.** `EnemyAi.Update` decides and requests the swing, `EnemyAttack.Update` (order 100) ticks the timeline and sets `Attacking`, then `EnemyAttack.LateUpdate` scans the box if the window is open this frame.

### 4.8 Player death, restart and HUD (`Game.Combat`, `Game.UI`)

**Death flow.** `PlayerDeath` (thin adapter on the Player) listens to `HealthComponent.Died`. In order it: cancels the combo, switches off `PlayerCombat`, `PlayerHitDetector` and `PlayerMovement` (which also disables the `Player` input map), calls `PlayerAnimation.PlayDeath` (crossfade to the `Death` state, then the component disables itself so nothing replaces the pose), and calls `PlayerDeathSequence.NotifyDied()`. The plain C# `PlayerDeathSequence` (`Alive → Dead → PromptShown → Restarting`) owns the prompt delay and the single-restart rule; `PlayerDeath.Update` only ticks it. Tuning comes from `PlayerDeathConfig` (prompt delay 2.37 s = `Death_D` clip length 2.167 s + 0.2 s; death crossfade 0.1 s). A missing config logs one error and falls back to `PlayerDeathTimings.Zero`, so the prompt still appears next frame. Restart reloads the active scene by build index, at most once per death.

**Enemy stun (hit-stun change).** A player hit that removes HP and leaves the orc alive stuns it for `DamageInfo.StunSeconds × stun scale`.

| Part | Role |
|---|---|
| `EnemyStunTimer` (`Game.Enemies`) | **Logic.** `Apply(seconds)` sets the remaining time to the longer of the current and the new one (never shortens), `Tick(dt)` counts down (a non-positive `dt` pauses it), `Ended` is raised once, `Stop()` ends it silently (death). |
| `EnemyStunSettings`, `EnemyStunConfig` | **Logic and config.** One `ScriptableObject` per enemy type, holding the stun scale and the post-stun delay: `OrcAssassinStunConfig` (scale 1.0, delay 0.5 s) and `OrcDestroyerStunConfig` (0.5, 0.3 s) in `Assets/Data/Combat/`. A negative or NaN scale or delay is used as 0 and logged. |
| `EnemyAiState.Stunned`, `EnemyAiStateMachine.Stun()` / `EndStun(hasTarget, distance)` | **Logic.** Stunned is entered from any state except Dead and held by `Evaluate` until `EndStun`, which applies the normal rules from the current distance: Attack inside the attack range, Chase inside the lose-aggro radius, otherwise Idle. `Kill()` still wins. |
| `EnemyStun` | **Adapter**, execution order -10, on each orc. On `Damaged` it skips lethal hits, armored swings and zero stuns; otherwise it calls `EnemyAttack.Cancel()`, `EnemyAi.EnterStun()` and `EnemyStunTimer.Apply`. It ticks the timer in `Update` (disabled while not stunned). When the stun ends it calls `EnemyAi.ExitStun()` and then `EnemyAttack.RaiseCooldown(postStunDelay)`. Death ends the stun with no delay. A missing config logs one error and the orc is never stunned. |
| Post-stun delay | `EnemyStunConfig.postStunDelaySeconds` (Assassin 0.5 s, Destroyer 0.3 s). `EnemyAttackTimeline.RaiseCooldown(seconds)` starts a cooldown of that length from Ready, extends a running one only when the delay is longer, and does nothing during a swing. The AI keeps running meanwhile (it can turn and chase); `TryBegin` is refused until the cooldown ends. |
| `EnemyAi` (Stunned) | The agent is stopped and its path cleared when Stunned is entered; while stunned the orc does not turn, repath or request a swing, and `Moving` is false. |
| `EnemyHitFeedback` | Sets the `Hit` trigger on every non-lethal hit, including during a swing, so a stunning hit plays the Hit clip. It no longer looks at `EnemyAttack`. |

**Frame order of a stun.** The player's hit lands in `PlayerHitDetector.LateUpdate` (0), where `Damaged` reaches `EnemyStun`, which cancels the swing. `Cancel` clears `HitOpenThisTick`, so `EnemyAttack.LateUpdate` (100) then finds no open window: a stun in the frame the hit window opens deals no damage (the same mechanism as the death cancel). The stun's timer ticks in `EnemyStun.Update` (-10), before `EnemyAi.Update` (0), so an ended stun hands the AI back in the same frame.

**Player stun (hit-stun change).** A non-lethal enemy hit that removes HP stuns the player for that swing's stun time (`EnemyAttackConfig.playerStunFrames`), under three rules that stop a stun lock: the stun is capped, a hit during a stun never extends it, and every stun is followed by an immunity. A stunned player cannot attack, jump, dash or move, and a stun has no early end except death; the player escapes a hit by dashing before it lands.

| Part | Role |
|---|---|
| `PlayerStunSettings`, `PlayerStunConfig` | **Logic and config.** `PlayerStunConfig` (`Assets/Data/Combat/PlayerStunConfig.asset`): max stun 0.6 s, immunity 1.0 s, Hit crossfade 0.05 s. A negative or NaN field is used as 0 and logged by name. |
| `PlayerStunState` | **Logic.** `TryStun(seconds, armored)` refuses while armored, stunned, immune, stopped or at 0 s, and caps the length. `Tick(dt)` ends the stun and starts the immunity (a long frame's leftover counts into it); a non-positive `dt` pauses both. `Stop()` (death) ends everything with no immunity. `Ended` is raised only by a natural end. |
| `PlayerStun` | **Adapter**, execution order -70, so it ticks before `PlayerMobility` (-60) reads presses. On `Damaged` it skips lethal hits and hits during a dash's movement (`PlayerMobility.Phase == Dash`), then on a started stun it calls `PlayerCombat.ForceEnd()`, `PlayerMobility.EndForAction()` (cuts a dash recovery or a landing; a jump in the air carries on) and `PlayerAnimation.PlayHit`. A missing config logs one error naming the player and the player is never stunned. It never grants invulnerability. |
| Consumers of `PlayerStun.IsStunned` | `PlayerMobility` drops Dash, Jump and attack presses (the attack through `BlocksAttackPress`); `PlayerMovement` skips its move and turn step but keeps gravity; `PlayerAnimation` ignores combo and mobility crossfades; `PlayerDeath` calls `Stop()` first. References are serialized, with no lookups in `Update`. |
| `Hit` state | `Player.controller` state `Hit` (clip `Hit_Chest` from `hit-chest.fbx`, 0.375 s, Generic like the other clips), no transitions, speed from `ActionSpeed`. `PlayerAnimation.PlayHit(stun, crossfade)` fits it to the stun; `EndHit()` returns to Locomotion (or the falling pose in the air). |

A stun grants no invulnerability. EditMode tests: `PlayerStunStateTests`, `PlayerStunSettingsTests`.

**Frame order of same-frame hits (unchanged, documented only).** `PlayerCombat.Update` (-50) → `PlayerMovement`/`EnemyAi.Update` (0) → `EnemyAttack.Update` (100) → `PlayerHitDetector.LateUpdate` (0) → `EnemyAttack.LateUpdate` (100, enemy damage lands). The player's own hit for a frame therefore resolves before the lethal enemy hit and stands; from the next frame the detector is off. `Health` ignores damage after `IsDead`, so a second enemy hit in the same pass raises no event.

**HUD.** `HealthBarModel` (plain C#, `Game.UI`) turns a damage result into a fill amount and never reads `Health`. `HealthBarView` (uGUI) builds it in `Start`, subscribes to `Damaged` and sets the fill of the designed lifebar art (no numbers since `player-hud-styled-bar`); no `Update`. `DeathPromptView` is the end screen in the gothic GrenzeGotisch font: "Game Over" on death, "Thank you for playing" on victory (`PlayerVictory`, below). It selects the Restart button and polls the `UI/Restart` action (R, gamepad Start) only while shown. The Restart action lives in the `UI` map because the `Player` map is disabled on death. The scene has a `HUD` Canvas and an `EventSystem` with `InputSystemUIInputModule`.

**Death with dash and jump (change `player-dash-and-jump`).** `PlayerDeath` no longer disables `PlayerMovement`. It first calls `PlayerMobility.Stop()` and disables it (ending any dash or jump and clearing invulnerability in that frame), then force-ends the combo and switches off combat and hit detection as before, and calls `PlayerMovement.EnterDeadMode()`: the `Player` input map is disabled as before, horizontal motion and turning stop, and only the vertical step still runs. A ground death behaves exactly as before; an air death falls straight down and rests. This replaces the earlier known limit (a mid-air death floating).

**Victory (spec `run-victory`).** `PlayerVictory` (adapter) feeds the plain C# `RunVictorySequence` the wave spawner's `AllCleared` and the player's death (death wins a tie), ticks it, and when the screen is due calls `PlayerMovement.Freeze()` and shows the end screen. Tuning: `RunVictoryConfig`. A restart reloads the scene.

**Post-hit invulnerability.** Any non-lethal hit makes the player invulnerable for a short time (`PlayerStunConfig.postHitInvulnerabilitySeconds`, 0.5 s) through the plain C# `PostHitInvulnerability`, so two enemies cannot land hits in the same moment (4.13).

### 4.9 Dash, jump and air moves (`Game.Movement`, `Game.Combat`)

Purpose: a dodge with an invulnerability window, a forward dash that can become a dash attack and pulls toward a nearby enemy, a jump with air control, the air combo and the plunge. Spec: `player-dash`, `player-jump`, and the modified `player-combat`, `player-movement`, `player-visual`, `player-death`; the air combo is in the open change `air-combo`.

| Script | Role |
|---|---|
| `DashDirection`, `DashKind` | **Logic.** `Resolve` turns the held move input and the camera yaw into the unit dash direction (straight back from the facing when there is no input). `Classify` picks Forward (under 45°), Back (over 135°) or Left/Right (45° to 135° inclusive) from the angle to the facing. |
| `MobilityTimings`, `MobilityConfig` | **Config.** Distance, duration, recovery, invulnerability window, cooldown, crossfades, jump height and landing time. `MobilityTimings.Validate()` returns an error naming the field. The player's asset is `Assets/Data/Movement/PlayerMobilityConfig.asset`. Gravity is passed in from `PlayerMovement`, so the launch speed (`sqrt(2·g·h)`) has one source. |
| `MobilityStateMachine` | **Logic.** Phases None, Dash, DashRecovery, Rising, Falling, Landing, Plunge (hang, then a dive at constant speed until grounded) and AirAttack (holds the height, once per jump) in one machine, so the mutual-exclusion rules (no jump mid-dash, no dash in the air) are local. The dash displacement is `distance × (min(t1,dur) − min(t0,dur)) / dur` per tick, which sums exactly to the distance at any frame rate. The cooldown starts when the dash's movement ends. `EndForDashAttack()` ends a Forward dash and reports the remaining distance and time; `EndForAction()` cuts a recovery or landing; `Stop()` is for death. |
| `VerticalMotion` | **Logic.** Midpoint vertical integration (exact under constant gravity), plus the grounded clamp. The old "add gravity, then move by the new velocity" lost about 6 cm of a 1.2 m jump at 60 fps. |
| `PlayerMobility` | **Adapter**, execution order -60. Ticks the machine with last frame's grounded flag and vertical velocity, then arbitrates presses. A Dash or Jump press that the machine allows first calls `PlayerCombat.TryCancel()` and, if that succeeds, starts (so the new action's crossfade is the last of the frame). An Attack press during a Forward dash ends the dash and calls `StartDashAttack`; during a recovery or landing it ends that phase so `PlayerCombat` sees a normal Attack1; in the air a Normal press starts the air combo (two air attacks, then the plunge) and a Strong press the plunge; during other dashes it is dropped (it is the `IAttackGate`). It writes the dash's invulnerability through `HealthComponent.IsInvulnerable` only on change and clears it in `OnDisable`; move windows use their own sources. A missing or invalid config logs one error and disables it, and move and attack keep working. |
| `DashMagnet` | **Logic.** When a dash with move input starts, picks the enemy inside a cone around the dash direction (35° half-angle, 5 m) closest to the aim line; the player turns to it and the dash stops 1.4 m from it (`TryDash(direction, distance, facing)`). The dash attack has its own, wider magnet. Tuned in the "Dash magnet" sections of `PlayerMobilityConfig`. |

**The dash attack is combat step 4.** It reuses the combo's hit window, swing id, facing snap, cancel and death path. When a Forward dash becomes the dash attack it *continues the dash*: `StartDashAttack(distance, seconds)` replaces the configured lunge with the dash's remaining movement, so the player covers the full dash distance whenever the press comes. The carried movement only runs during the attack phase, so the dash attack's duration (0.3 s) must be at least the dash duration. The attack does not chain to Attack2 or 3. Its recovery (0.8 s) can be cut by an attack press, which starts Attack1 and then the normal combo; a press during the attack phase is dropped, not remembered.

**Animation.** `Player.controller` has the states `Dash_Forward`, `Dodge_Back`, `Dodge_Left`, `Dodge_Right`, `DashAttack`, `Jump_Rising`, `Jump_Falling` and `Jump_Landing`, with no transitions, plus the float `ActionSpeed` bound to each state's speed. `PlayerAnimation` sets `ActionSpeed` on entry so each clip fits its configured time: dash and dodge states use clip length / (dash duration + recovery), the dash attack uses clip length / (duration + recovery), rising uses clip length / the rise time, landing uses clip length / the landing duration, and falling uses 1 (the clip does not loop, so a long fall holds its last frame). One state covers a dash and its recovery, like Attack3. Entering `None` crossfades back to Locomotion. Clip lengths are serialized references, read once.

**Root drift.** Root motion is off and the Animator has no avatar (Generic rig), so a root bone that travels in a clip would slide the model away from the player object and snap it back. `Sword_Dash_RM` and `Shield_Dash_RM` moved the `root` bone about 3.8 m and 1 m. Both clips now use the avatar mask `Assets/Art/Animations/Sword_Dash_RM_NoRoot.mask` in their import settings, which leaves every bone active except `root`; the player object's own lunge and dash movement supply the travel. Other clips in `retargeted_animations.fbx` were checked and do not move the root. Re-check any new clip with a root travel curve before use.

**Input** (`Assets/InputSystem_Actions.inputactions`, `Player` map): `Attack` left mouse and gamepad West; `StrongAttack` right mouse; `Guard` middle mouse and gamepad right shoulder; `Dash` Left Shift and gamepad East; `Jump` Space and gamepad South. `Sprint` also uses Left Shift but has no reader; two actions on one key do not conflict. `UI/Restart` is R and gamepad Start.

### 4.10 Enemy waves (`Game.Enemies.Waves`)

Purpose: authored waves of orcs that appear at named spawn points, a delay before the first wave and between waves, and reports when a wave starts, is cleared, and when all are cleared. Spec: `enemy-waves` (`openspec/specs/enemy-waves/spec.md`). All files are in `Assets/Scripts/Enemies/Waves/`.

| Script | Role |
|---|---|
| `WaveSet`, `Wave`, `WaveEntry` | **Config.** The designer's `ScriptableObject` (`Assets/Data/Waves/FortArenaWaves.asset`): two delays and a list of waves, each a list of entries "prefab × count, from these spawn point IDs" (empty list = every point). `ToPlan` converts it to a `WavePlan`; distinct prefabs get integer keys and the adapter keeps the key → prefab table. |
| `WavePlan`, `WaveEntryPlan` | **Logic.** Engine-free snapshot. `Sanitize(errors)` clamps negative delays and drops entries with a missing prefab (or one without `HealthComponent`) or a count below 1, with errors naming wave, entry and field. |
| `SpawnPointSet`, `SpawnPlanner` | **Logic.** `SpawnPointSet` ignores blank and repeated IDs (first wins). `SpawnPlanner.PlanWave` gives each entry's enemies their listed points in turn, ignores unknown IDs with an error and skips an entry with no usable point. Enemies sharing a point in the wave are placed evenly on its spread-radius circle (one enemy, or radius 0, stands on the point). |
| `WaveSequence` | **Logic.** Delay timers, alive count and the states waiting / running / intermission / finished / disabled. `Tick(dt)` and `NotifyEnemyGone()` drive it; it raises `WaveStarted(n, total)`, `WaveCleared(n)` and `AllCleared` (once). A wave that spawns nothing clears at once. |
| `SpawnPoint` | **Adapter.** `id` and `spreadRadius`; draws a disc and the ID label in the Scene view only. |
| `WaveSpawner` | **Adapter.** Builds the plan in `Awake`, ticks in `Update` with `Time.deltaTime`, samples each slot onto the NavMesh, instantiates the prefab and adds a `SpawnedEnemyTracker`. Re-exposes the events as C# events and `UnityEvent`s, logs each report, and exposes `CurrentWave` and `TotalWaves`. A missing wave set, an empty wave set or no spawn points logs one error and leaves the sequence disabled. |
| `SpawnedEnemyTracker`, `GoneOnce` | **Adapter / logic.** Reports an enemy gone on `HealthComponent.Died`, or on destroy if it never died, exactly once. A wave clears on the kill, not when the body is removed. |
| `SummonQueue`, `SummonTimings`, `SummonConfig` | **Logic / config.** Summon before spawning (spec `enemy-summon`). `SummonConfig` (`Assets/Data/Waves/SummonConfig.asset`) holds summon time, fade time, circle radius and the circle prefab; `SummonTimings.Sanitize` clamps negative times and turns summoning off for a missing prefab or a radius not above 0. On a wave start the spawner samples the NavMesh, puts a `SummonCircle` (`Game.Visuals`, shader `Game/SummonCircle`) on each spot and queues the spawns as one batch; `SummonQueue` releases the batch when the summon time has passed and the enemies are instantiated in that frame. The wave's enemy count is known when the circles go down, so `WaveSequence` is unchanged. No config = immediate spawning plus one error. |

Spawn points are scene objects and the wave set is an asset, so entries name points by string ID and the spawner resolves them once at start. The spawned orcs need no wiring: `EnemyAi` finds the player through `AiTargetRegistry`.

### 4.11 Move timing (`Game.Combat.Moves`, `Game.Combat`)

Purpose: player attacks and enemy swings share one data model, so timing is authored, checked and shown the same way for both. Specs: `move-timing`, `move-animation`, `hitstop`, `combat-timing-rules`, `combat-debug-view`. Dash, jump, stun and AI timers stay in seconds.

**Data.** `MoveData` holds startup, active and recovery lengths in 60 fps frames, a list of typed windows (Hit, Chain, Cancel, Invulnerability, Armor), hitstop frames and animation data. Each window edge (and the lunge end and end-turn start) is a `MovePoint`: a phase plus a 0–1 position inside it, resolved to whole frames, so retiming a phase moves its windows with it (change `phase-relative-windows`; the Inspector shows a phase popup, a slider and the resolved frame). A resolved window's end frame is exclusive. Frames are only the authoring unit: timelines still advance by delta time. `MoveTimeline` answers phase and window questions, and `MoveValidator` rejects bad data by move and field. Enemy swings take their damage window from the Active phase, so a narrower Hit window does not narrow it.

**Data drives animation.** Each move lists clip segments and a marker for each phase start. `MoveAnimationMap` turns them into an `animator.speed` per phase, so a clip can be replaced without changing balance. A segment's `stateSpeed` must match the controller state's Speed (the Assassin's is 1.3).

**Hitstop.** A hit that removes HP freezes both attacker and target for the move's hitstop frames. `HitstopClock` (on a `HitstopComponent`) filters the delta time of the move timer, and the animator slows to match. The longer of two hitstops wins. Stun timers, AI and the dash keep running. Shipped values: light hits 4 frames, finishers 8, dash attack 5, plunge 10; Assassin hits 6, Destroyer 8 (see `docs/art-direction.md`). A parry adds its own hitstop (4.12).

**Windows on a running move.** `IMoveStateSource` (on `PlayerCombat` and `EnemyAttack`) reports the phase, armor and hitstop. An Armor window blocks the stun; an Invulnerability window makes the mover ignore damage until it closes or the move ends. Which moves use them is set in the config assets.

**Debug view.** F3 (`PhaseDebugToggle`, on the Player) tints characters yellow, red or blue by phase and white in hitstop (`MovePhaseDebugView`, colours in `PhaseDebugColors`). It works only in the editor and development builds. `CharacterTint` is the only writer of a character's renderer property block, so the debug tint and the hit flash do not erase each other.

**Timing rules.** `CombatTimingRules` (reaction 18, margin 4 frames) and `CombatTimingRulesTests` check the real assets: every enemy startup covers reaction + dodge startup + margin and at least 15 frames, and every move validates.

### 4.12 Guard and parry (`Game.Combat`, folder `Combat/Guard/`)

Purpose: Royal Guard style defence. Hold middle mouse to block hits from the front; tap it just before a hit lands to parry. Built on the ai-lead branch without an OpenSpec change; the decisions are in `docs/ai-log.md` (ai-lead 15–17).

| Script | Role |
|---|---|
| `GuardStateMachine` | **Logic.** Block: hits within a 150° front arc lose all but 20 % of their damage (at least 1 HP) and do not stun; hits from behind land in full. Parry: a hit within 9 frames of a fresh press deals no damage; mashing (a press within 30 frames of the last) opens no parry window. A parry opens a 45-frame counter window (the next attack deals 1.5×) and a 30-frame grace in which every other hit is deflected. |
| `GuardSettings`, `GuardConfig` | **Config.** Frames at 60 fps, in `Assets/Data/Combat/PlayerGuardConfig.asset`, including the "Crowd" section (grace, hold-off radius and time). |
| `IDamageInterceptor` | Set as `Health.Interceptor`; the guard changes or cancels each hit before `Health` applies it. |
| `IParryable`, `IHoldOff` | Implemented by `EnemyStun` (stagger) and `EnemyAttack` (drop the wind-up, then a cooldown), so Combat never references Enemies. On a parry every enemy within 8 m still in its wind-up drops it and no enemy starts a swing for 60 frames. |
| `PlayerGuard` | **Adapter**, execution order -55. A fresh press cuts a combo through its Cancel windows, a dash recovery or a landing; holding raises the guard once the player is free. Release, an attack, dash, jump, stun or death drops it. |

Feedback: `GuardFeedback` (sparks, camera shake, blue glow), `EnemyParryReaction` on the orcs (stagger clip, push back with `KnockbackSlide`, blue flash) and `ParrySlowMotion` with the plain C# `SlowMotionPulse` (after the parry's hitstop, time drops to 0.25 for 0.3 s and eases back; the only writer of `Time.timeScale`).

### 4.13 Crowd pressure, knockback and the juggle (`Game.Enemies`)

Purpose: fights against several orcs that stay fair (one committed attacker at a time) but still feel crowded, and attacks that move enemies around. Mostly built on the ai-lead branch (`docs/ai-log.md` ai-lead 9, 18, 20, 21); the juggle is the open change `launcher-juggle` (capability `enemy-airborne`).

| Script | Role |
|---|---|
| `AttackTokenPool`, `EnemyAttackTokens` | **Logic / config.** Shared attack slots (`Assets/Data/Combat/EnemyAttackTokens.asset`): at most 2 holders, a minimum gap between grants, booked hit moments at least 0.7 s apart (`TryScheduleHit`), a 0.9 s breather after the player is hit, and an expiry safety net. An enemy asks for a slot when its attack is ready and frees it when recovery starts, or on stun, death or leaving Attack. The pool is rebuilt each Play session. |
| `CrowdCircler`, `CrowdSteering`, `CrowdEngageRules`, `CrowdMode` | **Logic** (folder `Enemies/Crowd/`). A ready enemy without a slot holds a ring just outside its attack range and strafes, pauses, feints, steps back or taunts; neighbours push apart. Outside the player's 150° front arc an enemy must wait 3 s before taking a slot, and strafes toward the front meanwhile. |
| `EnemyCrowdSettings`, `EnemyCrowdRegistry` | **Config / registry.** The "Crowd" section of each `Orc*AiConfig`; the list of living enemies, so spacing needs no scene search. `EnemyAi` moves a circling enemy with `NavMeshAgent.Move` and writes `MoveX`/`MoveZ` for the 2D locomotion blend tree. |
| `KnockbackRules`, `KnockbackSlide` | **Logic.** Each player move has a knockback distance and frames; `EnemyStun` pushes the enemy away from the attacker along the NavMesh once the hitstop ends, scaled by the enemy's `knockbackScale` (Assassin 1, Destroyer 0.5), and stretches the stun to cover the slide. No push on a lethal hit or through Armor. |
| `AirHit`, `AirborneMotion`, `EnemyAirborne` | **Logic / adapter.** Rising Strike (S) launches an orc to about 2 m; air hits hold it, the plunge slams it down. `AirborneMotion` is the ease-out rise, gravity fall, hold, slam and `Landed` event; `EnemyAirborne` lifts the orc through `NavMeshAgent.baseOffset` (the agent stays on the mesh), plays `Launched` and `GetUp`, and holds the stun until it lands. `launchScale` 0 means never launched (the Destroyer). A body killed in the air falls before it sinks. |

### 4.14 Camera (`Game.Cameras`)

Purpose: an orthographic dimetric follow camera that keeps the player readable and never moves on a jump. Specs: `camera-follow`, plus the open change `camera-floor-height`.

| Script | Role |
|---|---|
| `CameraFollowSolver`, `ScreenPlane` | **Logic.** Look-ahead, dead zone, damped catch-up, hard limit and level bounds, in that order, on the ground plane; `ScreenPlane` converts ground offsets to screen offsets for the tilted camera. |
| `FloorHeightTracker` | **Logic.** The view height follows the height where the player last stood on the ground (held while airborne), eased with a critically damped `SmoothDamp`, so balconies and stairs lift the view but jumps do not. |
| `CameraFollowSettings`, `CameraFollowConfig` | **Config.** `Assets/Data/Camera/CameraFollowConfig.asset`; level bounds are per scene on the component. |
| `CameraFollow` | **Adapter.** In `LateUpdate` reads the player's position and grounded state and moves the camera. Never rotates it or changes its size. |

Camera shake is separate (`CameraShake`, 4.16) and is applied only while URP renders the camera, so gameplay never reads a shaken transform.

### 4.15 Levels and the dungeon (`Game.Levels`, `Game.Editor`)

Purpose: the `Dungeon` scene is built from a text grid, so the layout can be edited and checked as data. Spec: the open change `dungeon-scene` (the follow-up changes `enemy-ai-levels`, `room-encounters` and `dungeon-progression` are planned in `docs/scope.md`).

- **Rules, plain C#:** `LevelGrid` parses the grid (errors by line and column), `LevelCell` and `LevelMetrics` hold cell kinds and sizes, `WallHeightRule` and `WallPieceRule` pick wall heights and pieces, `RailingRule` finds railing edges, `LevelColliders` merges collider boxes (one sloped box per stair flight), `TorchRules` places torches, `AtlasBoxMesh` builds atlas-textured boxes. `GateMarker` is a data-only marker for future gates.
- **Builder, editor only:** `DungeonBuildConfig` (shows validation problems in the Inspector) and **Game > Level > Build Dungeon** (`DungeonBuilder`), which replaces `Dungeon/Generated` and never touches `Dungeon/Dressing`.
- **Wall fade:** `OcclusionFade` and `OcclusionFadeCenter` (`Game.Visuals`) fade walls between the camera and the player; the `_OCCLUSION_FADE` feature of `Game/ToonLit` computes the same per pixel.
- Tests check the real `Dungeon_Layout.txt`: room sizes, a flood fill from the start, and which rooms are reached only through which.

The dungeon has no enemies yet; `FortArena` is the shipped scene.

### 4.16 Visual feedback (`Game.Visuals`)

All cosmetic: no gameplay reads these. Rules that can be tested are plain C# (the second column); the art rules are in `docs/art-direction.md`.

| Adapter | Logic | What it does |
|---|---|---|
| `HitImpactFeedback` | — | Pooled hit spark at the contact point (red variant on the hero) and a camera shake. |
| `CameraShake`, `CameraShakeChannel` | `TraumaShake` | Trauma model (offset grows with trauma squared), raised through an event-channel asset. |
| `BladeTrail` | `BladeTrailBuffer` | Catmull-Rom slash ribbon recorded during a move's active phase. |
| `DashAfterimages` | `AfterimageTrail` | Baked ghost copies of the hero during a dash and the plunge dive. |
| `WindUpGlow` | `WindUpGlowCurve` | The enemies' release-build attack tell: the rim light builds through the wind-up and flashes just before the hit window. |
| `AttackTelegraph` | — | Ground marker of an enemy swing's real hitbox (behind the F3 debug view). |
| `GuardFeedback`, `ParrySlowMotion` | `SlowMotionPulse` | Guard and parry feedback (4.12). |
| `PlungeImpactFeedback` | — | Shake and burst when the plunge lands. |
| `SummonCircle` | — | Floor circle before a wave enemy appears (4.10). |
| `LightFlicker` | — | Torch and brazier light noise. |
| `OcclusionFadeCenter` | `OcclusionFade` | Wall fade (4.15). |

`CharacterTint` (`Game.Combat`) is the only writer of a character's renderer property block, with independent overrides for the debug tint, the hit flash and the rim glow.

### 4.17 HUD extras (`Game.UI`)

| Script | Role |
|---|---|
| `ComboMeter` (`Game.Combat`), `ComboMeterView` | **Logic / adapter.** "Combo N" top right: each enemy damaged adds one (`PlayerHitDetector.EnemiesDamaged`), taking damage or 3 s without a hit breaks it, shown from 2. Spec change `combo-meter`. |
| `MoveButton`, `MoveListInput`, `MoveListConfig`, `MoveListView` | **Logic / config / adapter.** The static moves list bottom right: each row is mouse icons plus a name, parsed from strings like `LLLR` (`Assets/Data/UI/MoveListConfig.asset`). Spec change `mouse-controls-move-list`. |

### 4.18 Music (`Game.Audio`)

Purpose: the intro plays once, then the loop forever, for the whole session; Play again never restarts it. Spec change `background-music`.

- `MusicSchedule` (plain C#) computes when the loop starts after the intro on the DSP clock.
- `MusicPlayer` is created before the first scene loads (`RuntimeInitializeOnLoadMethod`) from `Assets/Resources/Music/MusicConfig.asset`, kept with `DontDestroyOnLoad`, and chains two `AudioSource`s with `PlayScheduled`.
- In a WebGL player, Unity's re-encoded audio adds silence at the seams, so `WebMusic` (with `Assets/Plugins/WebGL/WebMusic.jslib`) plays the original `.ogg` files through the browser's Web Audio for sample-exact seams, waiting for the browser to allow audio (`WebAudioState`). The editor script `MusicBuildCopy` copies the files into the build's `StreamingAssets/Music/`. On failure it logs one warning and falls back to the Unity path.
- The music files belong to the developer and are not in Git; without them the game runs silently.

## 5. How the pieces talk to each other

**Frame order.** The player's components carry explicit execution orders so each reads this frame's state from the one before it: `PlayerStun` -70, `PlayerMobility` -60, `PlayerGuard` -55, `PlayerCombat` -50, then the default 0 (`PlayerMovement`, `EnemyAi`, `PlayerHitDetector`); on enemies `EnemyStun` -10 and `EnemyAttack` 100; `MovePhaseDebugView` 200. In one frame:

1. `PlayerStun.Update` ticks the stun and its immunity.
2. `PlayerMobility.Update` ticks the mobility machine, then handles the Dash, Jump and Attack presses (cancelling or starting combat as needed) and writes the dash invulnerability.
3. `PlayerGuard.Update` raises, holds or drops the guard.
4. `PlayerCombat.Update` ticks the state machine and forwards the attack presses, unless the attack gate blocks them.
5. `PlayerMovement.Update` reads the mobility phase and `PlayerCombat.IsBusy`. A dash moves the player by the dash displacement; a dash recovery or landing holds it still; an active attack skips the solver and moves it only by the lunge distance; otherwise it runs `MovementSolver`. Either way a single `CharacterController.Move` call applies movement and the vertical step (the jump's launch speed is applied here on the takeoff frame).
6. In `LateUpdate`: `PlayerAnimation` reads the velocity that move produced and sets the animator `Speed` value; `PlayerHitDetector` and then `EnemyAttack` scan their open hit windows (4.8 has the same-frame hit order); `CameraFollow` moves the camera.

Because `PlayerMobility` reads the grounded flag and vertical velocity from the previous frame, the start of a landing can lag by one frame.

**Events instead of polling.** `PlayerCombat` exposes `AttackStarted` and `StateChanged`. `PlayerMovement` listens to `AttackStarted` to snap the facing to the held direction. `PlayerAnimation` listens to `StateChanged` to crossfade animations. The animator states for attacks have no transitions; the code is the single place that decides what plays.

**Dependency direction.** Movement and animation depend on `PlayerCombat`. `PlayerCombat` knows nothing about them: dash and jump call `PlayerCombat.TryCancel()` and `StartDashAttack`, and veto attack presses through the `IAttackGate` interface that Combat owns. In the same way Combat never references Enemies: the guard reaches enemies through `IParryable` and `IHoldOff`, and hits carry their effects (`DamageInfo` stun, knockback, `AirHit`) for the target's own components to apply.

**Registries instead of scene searches.** `HurtboxRegistry` (collider → hurtbox), `AiTargetRegistry` (the player) and `EnemyCrowdRegistry` (living enemies) are static lists filled in `OnEnable`/`OnDisable` and cleared on every Play start, so spawned enemies need no wiring and nothing calls `Find*`. Shared assets (`EnemyAttackTokens`, `CameraShakeChannel`) connect prefabs to each other without scene references.

**Performance and WebGL rules** (from AGENTS.md, followed throughout): no `Find*` or `GetComponent` in `Update` (references are cached in `Awake`), the new Input System only, no threads or blocking waits.

## 6. Testing

Three assembly definitions keep tests and editor tools separate from shipped code:

- `Game.Runtime` (`Assets/Scripts/`): all gameplay code, references the Input System.
- `Game.Editor` (`Assets/Editor/`): editor-only tools (dungeon builder, Inspector drawers, build steps).
- `Game.Tests.EditMode` (`Assets/Tests/EditMode/`): editor-only, references `Game.Runtime` and the Unity test runners.

The suite had **1221 EditMode tests**, all passing, at the last recorded run (2026-12-18, see `docs/ai-log.md`). The test folders mirror the script folders:

| Folder | Covers |
|---|---|
| `Movement/` | Movement solver (speed cap, diagonals, turn rate, facing snap), dash direction and magnet, the mobility machine (exact dash distance at any frame rate, cooldown, jump phases, plunge, air attack), vertical motion |
| `Combat/` | The combo tree (chains, buffer, cancels, hit windows, end turn, dash attack, plunge, air combo, launcher), timing validation and the real config assets, health, hit rules, hitstop, guard and parry, player stun and death, post-hit invulnerability, victory, combo meter |
| `Combat/Moves/` | Frame conversion, phase-relative points, move timelines, validation, per-phase animation speed |
| `Enemies/` | AI state machine, facing, re-path rule, attack timeline and settings, attack slots and crowd pressure, circling and steering, knockback, airborne motion, stun timer, hit feedback, death sequence, the real enemy assets |
| `Enemies/Waves/` | Wave plan, spawn planning, the wave sequence, summon queue |
| `Cameras/` | Follow solver, screen plane, floor-height tracking, settings validation |
| `Levels/` | Grid parsing, wall heights and pieces, railings, atlas boxes, and the real dungeon layout |
| `Visuals/` | Trauma shake, blade trail buffer, afterimage timing, wind-up glow, slow-motion pulse, wall fade |
| `UI/`, `Audio/` | Lifebar model, moves-list parsing, music schedule |

Two kinds of test matter most: **frame-rate tests** run a timeline at 30, 60 and 144 fps (and one long frame) and expect the same result, and **asset tests** load the shipped `ScriptableObject`s and check them against the rules (for example `CombatTimingRulesTests`: every enemy wind-up leaves the player time to react and dodge).

The `MonoBehaviour` adapters are deliberately not unit tested. They hold no rules, so they are checked in Play mode, scripted through Unity MCP where possible, with the steps and what could not be checked recorded in `docs/ai-log.md`.

## 7. Process: how the project is built

- **Spec-first with OpenSpec.** Every feature starts as a change in `openspec/changes/` (proposal, requirements with scenarios, design with decisions, tasks). When a change is done it is archived to `openspec/changes/archive/` and its requirements are merged into the living specs in `openspec/specs/` (27 capabilities, from `player-movement` to `run-victory`). Changes still open: `air-combo`, `background-music`, `branching-combo`, `camera-floor-height`, `combo-meter`, `dungeon-scene`, `launcher-juggle`, `mouse-controls-move-list`, `phase-relative-windows`.
- **The ai-lead branch.** Part of the work (cel shading, combat effects, guard and parry, attack slots and crowd behaviour, knockback, the dash magnet, the plunge) was done in an autonomous mode where the AI led and OpenSpec was not required. Those decisions are recorded only in `docs/ai-log.md` (entries "ai-lead 1" to "ai-lead 28").
- **Small, reviewable changes.** One feature or fix per change; the AI proposes the list of files before editing and waits for approval.
- **Decision log.** `docs/ai-log.md` records what the AI did, what had to be corrected and what is still uncertain, for every task.
- **Asset provenance.** Every third-party or AI-generated asset is listed in `docs/assets.md` with source, licence and tool.
- **Scene edits** go through Unity MCP tools rather than hand-edited scene files, each followed by a console check.

## 8. Repository map and status

```
docs/              design doc, scope, this file, balance, art direction, AI log, asset list
openspec/          specs (current behaviour) and changes (active and archived)
tools/             Blender and Unity helper scripts (pose lab, mocap retargeting)
game/Assets/
  Scripts/           Game.Runtime: Movement/, Combat/, Enemies/, Cameras/, Levels/, Visuals/, UI/, Audio/
  Editor/            Game.Editor: dungeon builder, Kenney remap, MovePoint drawer, music build copy
  Tests/EditMode/    Game.Tests.EditMode, same folders as Scripts/
  Data/              ScriptableObject tuning: Camera/, Combat/, Levels/, Movement/, UI/, Visuals/, Waves/
  Resources/Music/   MusicConfig (the clips themselves are not in Git)
  Plugins/WebGL/     Web Audio .jslib files
  Art/               models, animations, animators, materials, shaders, textures, UI art
                     (Art/Thirdparty/ is git-ignored: Asset Store orcs, Kenney kit, VagrantFree)
  Audio/ Prefabs/ Scenes/ Settings/
```

Scenes: `FortArena` (the wave arena, the shipped WebGL build), `Dungeon` (blockout, no enemies yet), `SampleScene` (old test scene with a training dummy).

**Built:** camera-relative movement, dash and dodges with the magnet, jump, the two-button combo tree with finishers, the dash attack, air combo, plunge, launcher and juggle, block and parry, frame-data move timing with hitstop and phase-scaled animation, health, hit detection, knockback, player stun, death and victory, two orc types with AI, telegraphed attacks, stun, crowd circling and attack slots, enemy waves with summon circles, the lifebar HUD, combo meter, moves list and end screens, cel shading with ink outlines and combat VFX, the follow camera with floor height, the dungeon blockout, background music, and a WebGL build on itch.io.

**Not built yet** (see `docs/scope.md`): enemies that chase over stairs (`enemy-ai-levels`), room encounters with gates (`room-encounters`) and dungeon progression (`dungeon-progression`); a ranged enemy; knockdown and get-up as a reaction tier; character and arena art passes; sound effects.
