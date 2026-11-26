# Tasks

Decided with the user: movement uses the NavMesh (design D1), and enemies lose interest beyond the lose-aggro radius.

## 1. State machine and logic (plain C#)

- [x] 1.1 Add `Game.Enemies.EnemyAiSettings` (move speed, acceleration, turn speed, aggro radius, lose-aggro radius, attack range, attack exit margin) with `Sanitize(out string error)` per design D6, in `Assets/Scripts/Enemies/`; verify with `EnemyAiSettingsTests`: each negative or NaN field becomes 0 and is named, a lose radius below the aggro radius is raised to it and named, an attack range above the aggro radius is lowered to it and named, and valid settings come back unchanged with no error
- [x] 1.2 Add `Game.Enemies.EnemyAiState` and `EnemyAiStateMachine` (`Evaluate(hasTarget, distance)`, `Kill()`, `StateChanged`) per design D2; verify with `EnemyAiStateMachineTests`, using the Assassin example values: starts Idle; Idle at 8.1 m stays Idle and at 8.0 m switches to Chase; Idle at 1.0 m goes straight to Attack; Chase at 1.6 m switches to Attack; Attack at 1.8 m stays and at 2.0 m returns to Chase; Chase and Attack at 12.1 m switch to Idle and at 10 m do not; no target switches Chase and Attack to Idle; `Kill()` from each state gives Dead; Dead ignores every later `Evaluate`; `StateChanged` is raised once per real change and not when the state stays
- [x] 1.3 Add `Game.Enemies.FacingSolver` per design D3; verify with `FacingSolverTests`: the yaw change is capped at turn speed × dt; a 180° turn at 300°/s takes 0.6 s at both 30 and 144 fps; 350° to 10° turns +20°; a zero direction keeps the yaw; the vertical part of the direction is ignored
- [x] 1.4 Add `Game.Enemies.DestinationTracker` and `AgentParameters.From(EnemyAiSettings)` per design D4 and D5; verify with `DestinationTrackerTests` (first call repaths, 0.2 m does not and 0.3 m does with a 0.25 m threshold, a reset makes the next call repath) and `AgentParametersTests` (speed, acceleration and stopping distance from the settings, angular speed 0)
- [x] 1.5 Run the full EditMode suite through MCP `tests-run`; verify every test passes, including the existing 185, and record the count

## 2. Target lookup

- [x] 2.1 Add `Game.Enemies.AiTargetRegistry` (static `Current`, `Register`, `Unregister`, cleared on `SubsystemRegistration`) and the `AiTarget` component that registers in `OnEnable` and unregisters in `OnDisable`, per design D7; verify with `AiTargetRegistryTests`: register sets `Current`, unregister of the current target clears it, unregister of another transform leaves it, clear empties it
- [x] 2.2 Add `AiTarget` to the Player in `SampleScene` through MCP, save the scene, then check the console; verify with a read-only MCP query that the Player has one `AiTarget` and the console is clean

## 3. Config assets

- [x] 3.1 Add `Game.Enemies.EnemyAiConfig` ScriptableObject (fields per design D6, `[Min(0)]`, tooltips, the lose-radius tooltip saying it must be at least the aggro radius) with `ToSettings()`; verify it compiles and appears under Create → Game
- [x] 3.2 Create `Assets/Data/Combat/OrcAssassinAiConfig.asset` and `OrcDestroyerAiConfig.asset` with the values in the design D6 table through MCP, then check the console; verify both assets exist with those values and the console is clean
- [x] 3.3 Add `EnemyAiConfigTests` (both assets load with `AssetDatabase` and sanitize with no error; the Assassin's move and turn speed are greater than the Destroyer's; the Destroyer's attack range is greater than the Assassin's); verify it passes in `tests-run`

## 4. NavMesh

- [x] 4.1 Add a `NavMeshSurface` to the `Plane` in `SampleScene` through MCP (agent type Humanoid, collect Current Object Hierarchy, Physics Colliders, per design D5), then check the console; verify with a read-only query that the `Plane` has one `NavMeshSurface` with those settings
- [x] 4.2 Bake the surface through an MCP editor script using the package's editor bake call, or, if the script cannot reach it, ask the user to press Bake in the Inspector; save the scene and check the console; verify that a NavMesh data asset exists next to the scene, that the surface references it, and that `NavMesh.SamplePosition` finds the mesh within 0.1 m under both orc spawns and the Player spawn

## 5. AI adapter

- [x] 5.1 Add `Game.Enemies.EnemyAi` per design D4 and D5: `[RequireComponent(typeof(NavMeshAgent))]`; serialized references with one-time `Awake` fallbacks, parameter hash cached; sanitize errors and a missing config logged with the orc's name (missing config disables it); agent parameters applied from the settings and `updateRotation` off; one error and the agent turned off in `Start` when it is not on a NavMesh; `Update` evaluates, applies the state to the agent (`SetDestination` through the tracker in Chase, stopped with zero velocity in Idle and Attack), turns with `FacingSolver`, sets the root yaw and the `Moving` bool from the agent's velocity; one warning per orc when there is no target; on `Died` it kills the state machine, clears `Moving`, stops, clears and disables the agent and disables itself; editor-only gizmos for the three radii; verify it compiles with no `GetComponent`/`Find` outside `Awake`/`Start`, no allocation in `Update`, and no agent or transform update after `Died` (code review), and that `EnemyDeath` and `EnemyHitFeedback` are unchanged (`git diff` shows no edit to them)

## 6. Animator controllers and prefabs

- [x] 6.1 In `OrcAssassin.controller` and `OrcDestroyer.controller`, add the bool `Moving`, Idle → Move (`Moving` true) and Move → Idle (`Moving` false), both with no exit time and a 0.15 s blend, through an MCP editor script using the `AnimatorController` API, then check the console; verify with a read-only MCP query that each controller has the parameter and exactly these two new transitions, that Death still has no outgoing transition, that the `Die` and `Hit` transitions are unchanged and Idle is still default, and that the console is clean
- [x] 6.2 On the `OrcAssassin` prefab root, add a `NavMeshAgent` (Humanoid, base offset 0, radius and height from the root capsule, Low Quality avoidance, auto braking on, update rotation off) and `EnemyAi` with every reference set explicitly (`OrcAssassinAiConfig`, its `HealthComponent`, the agent, the `Model` animator, parameter `Moving`) through MCP, then check the console; verify with a read-only query that the root holds the capsule, `HealthComponent`, `Hurtbox`, `EnemyDeath`, `EnemyHitFeedback`, `EnemyAi` and one `NavMeshAgent`, no rigidbody and no other navigation component, and the console is clean
- [x] 6.3 Do the same on the `OrcDestroyer` prefab root with `OrcDestroyerAiConfig`; verify the same way
- [x] 6.4 Query the two orc instances in `SampleScene` for overrides on `EnemyAi` and `NavMeshAgent` and for their distance from the Player spawn; report any override that hides a prefab value and fix it through MCP (then check the console and save the scene); verify each instance shows the prefab values, and record whether either orc starts inside its aggro radius

## 7. Play-mode check and docs

- [x] 7.1 In Play mode, through MCP where input cannot be driven (moving the Player through `CharacterController.Move` from an editor script), check and record: no NavMesh error on start; both orcs Idle when the player is far; each switches to Chase at its aggro radius and runs; each stops between its attack range and 0.1 m inside it and idles while facing a player moved around it; moving the player 0.5 m back resumes the chase; moving it past the lose radius makes the orc stop and idle; the Assassin arrives first from equal distance; both orcs chasing from the same side end up not overlapping; a temporary box with a carving `NavMeshObstacle` placed between orc and player is walked around (removed afterwards and never saved into the scene); killing a chasing orc with the debug damage menu stops it at once and it sinks in place and is removed on schedule; turning the surface's NavMesh data off for one run gives one error per orc and idle orcs that can still be killed; the console shows no other errors. Verify each item is listed as passed or failed in `docs/ai-log.md`
- [x] 7.2 Write the exact editor steps for the user to repeat 7.1 with real WASD input (open `SampleScene`, Play, select an orc to see the radius gizmos, walk in, back off, run away, attack it); verify the steps are in the final message and in `docs/ai-log.md`
- [x] 7.3 Add an enemy AI section to `docs/architecture.md` (state table, the split between the agent and our facing and state code, the re-path rule, the death hand-off, `AiTarget` registry, per-orc AI assets, the `Moving` bool, the NavMesh setup and "re-bake when the arena changes", the movement option comparison in short) and add the new test files to the testing table with the new test count; verify the section and the count are present
- [x] 7.4 Append the task entry to `docs/ai-log.md` (what was done, what the user corrected, what is uncertain, the NavMesh and lose-interest decisions); verify the entry is present

## Workflow follow-up

- Archive the change with the OpenSpec archive workflow once the user has run the Play-mode steps and approved them.
- After archiving, check that `openspec/specs/enemy-ai/spec.md` exists and `openspec/specs/enemy-visual/spec.md` carries the modified prefab and animator requirements.
