# AI Log

## 2026-11-16: Scope interview and first drafts

**What I did**
- Read AGENTS.md, ran an 8-question scope interview, and drafted `design-doc.md` and `scope.md`.
- Sized the Must list at about 28.5 hrs against the 32 hr budget (4 weeks x 8 hrs).

**What had to be corrected**
- I had put dodge in Should. You meant dodge as a Must, with only block and parry deferred. Moved it to Must (M5) and rebalanced week 2.
- Light/heavy mapping confirmed: light = horizontal sweep, heavy = vertical strike.

**Unsure about**
- The Must list leaves only about 3.5 hrs of buffer, which may be too tight for combat feel tuning.
- Camera angle, combo-cancel rules and the exact enemy numbers are still open.
- Asset and model choices are deferred; the tool comparison is part of the process and will be logged here.

## 2026-11-16: Merge Unity ignore/attribute files to repo root

**What I did**
- Folded `game/.gitignore` (newer upstream Unity template) into the root `.gitignore`, prefixing every `/`-anchored rule with `/game/` so it maps onto the Unity project folder. Unanchored rules (`*.csproj`, `*.log`, `.vs/`, ...) were left as-is since they already match at any depth.
- Folded `game/.gitattributes` into the root `.gitattributes`, keeping `* text=auto` first and remapping the only two path rules (`Assets/Plugins/**`, `Packages/packages-lock.json` -> `game/...`). The `[attr]` macros now live in a top-level file, which is where git requires them.
- Deleted `game/.gitignore` and `game/.gitattributes` after the merge (both untracked, so no history lost).
- Verified with `git check-ignore -v` and `git check-attr --all` that Library/Temp/Logs/UserSettings/Build/ServerData, `.csproj`/`.sln`, JetBrains plugin, StreamingAssets/aa, Addressables, InitTestScene and SceneDependencyCache are ignored under `game/`, while `game/Assets/Scripts/Foo.cs`, `docs/*` and root files stay tracked; attributes resolve to `unity-yaml`/`eol=lf`, `diff=csharp`, and `lfs`.

**What had to be corrected**
- Nothing yet.

**Unsure about**
- The previous root `.gitignore` was the older Unity template applied at repo root, so its paths never matched `/game`. Anything already committed under those paths without `-f` would need `git rm --cached` once it lands; nothing in `game/` is tracked yet.
- `git lfs install` has not been run in this repo (no `.git/hooks/pre-push`), so LFS-tracked binaries will be filtered into pointers but their objects are not guaranteed to upload on push until the hooks are installed.

## 2026-11-16: OpenSpec setup and player-movement proposal

**What I did**
- Found the repo had no OpenSpec root (`openspec context` failed), so `/openspec propose` was not wired up. Initialized OpenSpec 2.0.0 with `openspec init --tools opencode`, which added `openspec/` (config, `spec-driven` schema) and six workflow skills in `.agents/skills/`. It did not touch `AGENTS.md`.
- Created change `player-movement` for scope item M2 and wrote all four artifacts: `proposal.md`, `specs/player-movement/spec.md` (5 ADDED requirements, 12 scenarios), `design.md` (7 decisions with alternatives), `tasks.md` (5 groups).
- Grounded the plan in what actually exists: `InputSystem_Actions.inputactions` already has a `Player/Move` action bound to WASD, arrows and the gamepad left stick, so no new input asset is needed; `game/Assets` has no gameplay code yet, and there is no isometric camera, so movement takes a yaw value plus a fallback.
- `openspec validate player-movement --strict` passes; `openspec status` reports 4/4 artifacts.

**What had to be corrected**
- I first assumed the camera had to exist before movement; changed to an injected yaw with a serialized fallback so the change is not blocked on the camera.
- Nothing corrected by you yet.

**Unsure about**
- Turn model: you picked a constant 1800 deg/s rate, so a 180 degree reversal takes exactly 0.1 s and smaller turns are faster. The spec states the 0.1 s bound and keeps the rate configurable.
- Assumed facing is held while idle (no snap to default). Flagged in the spec as its own scenario and easy to change.
- Assumed partial stick deflection scales speed, from the "analog-ready" line in the design doc. Straight input reaches max speed, diagonals are clamped to it.
- The tasks create `Game.Runtime.asmdef` and a test asmdef. EditMode tests need test assemblies, but a full assembly layout is M1's job, so this is the minimum needed for this change and may need revisiting when M1 lands.
- `.agents/skills/` is new and untracked. Committing it would keep the workflow reproducible for the portfolio; not committed yet.

## 2026-11-17: Apply player-movement (solver, component, tests)

**What I did**
- Created `Game.Runtime` and `Game.Tests.EditMode` assembly definitions. `Game.Runtime` references `Unity.InputSystem`; the test assembly is Editor-only, auto-referenced off, gated by `UNITY_INCLUDE_TESTS`, and references `Game.Runtime` plus the Unity test runners.
- Wrote the movement code as designed: `MovementSettings` (tunables plus the 6 / 1800 constants, so the serialized defaults and the tests read one source), `MovementState`, `MovementSolver` (plain C#, no `MonoBehaviour`), and `PlayerMovement` (thin adapter: reads `Player/Move`, resolves camera yaw with a fallback, applies through `CharacterController.Move`).
- Wrote `MovementSolverTests` with 15 EditMode tests covering the four movement requirements, all driven at a fixed 1/60 s step.
- Ran the suite in batch mode: `Unity.exe -batchmode -nographics -projectPath game -runTests -testPlatform EditMode`. Result 15/15 passed, exit code 0, zero `CS` warnings or errors in the log.
- Ran a mutation check for task 2.4: set `MovementSettings.DefaultMaxSpeed` to 1, re-ran, got 8 of 15 failures (exit code 2), then reverted to 6 and re-ran to confirm 15/15 again. The suite is not vacuous.
- Ticked 10 of 13 tasks. Left 4.1, 4.2 and 5.2 open because their own verification is a Play-mode check in the editor.

**What had to be corrected**
- Nothing corrected by you. Task 2.4's "fails if the default is changed to 1" was interpreted literally and done as a real mutation run rather than assumed.

**Unsure about**
- Scene wiring (4.2) and the Play-mode checks (4.1, 5.2) are still outstanding - they need the editor open, and the scene must be built by hand since scene YAML is off limits. Exact steps are in the handover message.
- `PlayerMovement` falls back to `InputSystem.actions` when no actions asset is assigned, but this project has no project-wide actions configured yet, so the asset must be assigned in the Inspector for the component to work.
- The two asmdefs are the minimum needed to run EditMode tests. A project-wide assembly layout is M1's job and may rename `Game.Runtime`.
- `CharacterController.Move` responses (wall sliding, step offset) are unverified because there is no arena geometry yet.
- Opening the project in batch mode changed a tracked file: `game/ProjectSettings/ProjectSettings.asset` lost `SENTIS_ANALYTICS_ENABLED` from its WebGL scripting defines. Unity did this on load, not me. You chose to revert it, so the committed value is back.

## 2026-11-21: Sync player-movement specs, archive held

**What I did**
- Ran the archive checks: all 4 artifacts done, 10/13 tasks complete, `existingOutputPaths` has one delta.
- Synced the delta into a new main spec at `openspec/specs/player-movement/spec.md` (title, `## Purpose` copied verbatim, one `## Requirements` section, 5 requirements, no delta headers). `openspec validate --specs --strict` passes.
- Inspected the live editor through the Unity MCP bridge instead of guessing: `SampleScene` is dirty-free and holds Main Camera, Directional Light, Player, Plane. `Player` has Transform, MeshFilter, MeshRenderer, CapsuleCollider, CharacterController and PlayerMovement with maxSpeed 6, turnDegreesPerSecond 1800, fallbackYawDegrees 0, gravity -25, cameraTransform = Main Camera, inputActions = null.
- Confirmed `InputSystem.actions` resolves to `InputSystem_Actions`, so the null `inputActions` field is covered by the project-wide actions fallback and Awake will not log an error.
- Held the archive because 4.1, 4.2 and 5.2 are Play-mode checks and you chose to run them yourself.

**What had to be corrected**
- Task 5.2 is stale: it asks for a Play-mode pass with `fallbackYawDegrees` 0 and 90, but the camera is now wired, so the fallback is never read. The check has to move the camera yaw instead, or clear the camera reference first.
- Found a redundant `CapsuleCollider` on `Player` next to the `CharacterController`, which is itself a collider; both will resolve collisions.

**Unsure about**
- Console shows AI Game Dev hub authorization failures from earlier sessions. Unrelated to `Game.*` code, but it means a Console error check needs filtering by source.
- The main spec now exists while the change is still active. Archiving later will report it already synced, which is the expected state.

## 2026-11-21: player-movement archived

**What I did**
- You ran the Play-mode pass and reported it passing: WASD and left stick move the character, release stops it in the same frame, W+D does not outrun W, W+S does not move, and forward followed the camera at yaw 0 and 90.
- Reworded task 5.2 from `fallbackYawDegrees` to camera yaw, since the camera `Transform` is wired and the fallback is never read. Ticked 4.1, 4.2 and 5.2, so the change reads 13/13 tasks and 4/4 artifacts.
- Moved `openspec/changes/player-movement/` to `openspec/changes/archive/2026-11-21-player-movement/`. The main spec was already synced, so no second sync was needed. `openspec validate --specs --strict` still passes.

**What had to be corrected**
- Task 5.2 was stale as written. Fixed in place before archiving rather than leaving a task whose steps cannot be followed.
- Play-mode verification was yours, not mine. I checked the wiring through MCP and the math through EditMode tests, but did not press keys.

**Unsure about**
- `Player` still carries a redundant `CapsuleCollider` next to its `CharacterController`. Both resolve collisions, so it should be removed; not touched because it is a scene change nobody approved.
- A new active change, `player-character-visual` (0/10 tasks), appeared in `openspec list`. Not started by me.

## 2026-11-19: Asset folder layout

**What I did**
- Created the asset folder tree under `game/Assets`: `Art/` (Models with Characters/Environment/Props, Animations, Animators, Materials, Textures, VFX), `Audio/` (Music, SFX), `Data/`, `Prefabs/` (Characters, Enemies, Environment), `UI/` (Fonts, Icons). Existing `Scenes`, `Scripts`, `Settings`, `Tests`, `TutorialInfo` untouched.
- Added a `.gitkeep` to each leaf folder so the layout is tracked before any real asset exists; git does not store empty directories and I did not hand-write `.meta` files.
- Wrote the convention into `docs/design-doc.md` as section 9.1, including the rule that imported assets go in the folder for their kind and that ScriptableObject data lives in `Data/`.
- Checked `git status` and `git check-ignore`: all 16 `.gitkeep` files are untracked-but-not-ignored, so nothing in the new tree falls under the Unity ignore rules.

**What had to be corrected**
- Nothing corrected by you. You chose the full tree, `.gitkeep` tracking, and the design-doc section when asked.

**Unsure about**
- `.gitkeep` files import into Unity as `DefaultAsset` and will show in the Project window until real assets replace them. They should be deleted folder by folder as content lands.
- Unity will generate `.meta` files for the new folders on next import; those should be committed with the first real asset change.
- `Data/` has no per-area subfolders yet (movement, combat, enemies). I left it flat rather than guessing the naming; worth adding subfolders when the first ScriptableObject is authored.
- No OpenSpec spec covers asset layout; it is documented in the design doc only, since it is an M1 folder-structure convention rather than a gameplay behavior.
