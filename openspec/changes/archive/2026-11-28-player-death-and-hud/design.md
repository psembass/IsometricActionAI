# Design

## Context

What already exists (checked in code, not assumed):

- `Health` (plain C#) latches `IsDead` before it raises events. It ignores all damage once dead and raises `Damaged` and then `Died` exactly once. `HealthComponent` forwards both events as C# events and UnityEvents. The player already has a `HealthComponent` (`PlayerHealthConfig`, 100 HP), a `Hurtbox` (Player team) and a `HealthLogger`.
- Enemies already ignore a dead player. `EnemyAi.cs:139` reads `AiTargetRegistry.CurrentHealth.IsDead` every frame, and `EnemyAttack` cancels its swing when the target is gone. No enemy code changes in this change.
- Execution order in one frame: `PlayerCombat.Update` (-50) → `PlayerMovement`/`EnemyAi` `Update` (0) → `EnemyAttack.Update` (100) → `PlayerHitDetector.LateUpdate` (0) and `PlayerAnimation.LateUpdate` (0) → `EnemyAttack.LateUpdate` (100, where enemy damage is applied). Enemy damage to the player therefore always lands after the player's own hit scan in the same frame.
- `PlayerAnimation` crossfades on every `ComboStateMachine.StateChanged`. A `Cancel()` raises Idle and crossfades to `Locomotion`, and `LateUpdate` writes `Speed`.
- `PlayerMovement.OnDisable` disables the whole `Player` input action map.
- Player death clip: `Death_D` in `Assets/Art/Animations/retargeted_animations.fbx`, frames 0–52, `loopTime: 0`. `Player.controller` has the states Locomotion, Attack1/2/3 and Attack1/2_Recovery, with no transitions, all driven from code. It has no Death state.
- UI: no Canvas, UIDocument or EventSystem in `SampleScene`. `com.unity.ugui` 2.0.0 (with TextMeshPro) is installed. `Game.Runtime.asmdef` references only `Unity.InputSystem`. `InputSystem_Actions` has a `UI` map (Navigate, Submit, Cancel, Click …) but no Restart action. The design doc lists Restart as R / gamepad Start.
- Pattern to follow: enemy death uses `EnemyDeathConfig` → `DeathTimings` (with `Sanitize`) → `DeathSequence` (plain C#, ticked) → `EnemyDeath` (thin adapter). This change mirrors it for the player.

## Goals / Non-Goals

**Goals:**
- All death and restart rules, and all HUD display rules, live in plain C# classes that EditMode tests construct directly.
- No change to `Health`, `HealthComponent`, `ComboStateMachine`, `MovementSolver` or any enemy script.
- The order of hits in a frame stays deterministic and is documented.

**Non-Goals:**
- A general game-state or flow manager. The wave loop (M8) will add one, and it can take over the restart then.
- Pausing time on death, slow motion, a camera reaction, or a fade-out.
- Bar easing or a "recent damage" ghost bar.

## Decisions

### D1: `PlayerDeathSequence`, a plain C# state machine ticked by game time
States: `Alive → Dead → PromptShown → Restarting`. API: `NotifyDied()`, `Tick(float dt)` and `RequestRestart()`, which returns true only the first time it is called while `PromptShown`. Events: `Died` (on entering Dead), `PromptShown` and `RestartRequested`. `NotifyDied` is idempotent. A prompt delay of 0 shows the prompt on the first `Tick` after death, which covers the "next frame at the latest" rule. The class holds the single-restart guard, the before-prompt guard and the delay, so every `player-death` timing scenario is a unit test.
*Alternatives:* a coroutine in the MonoBehaviour, which cannot be tested in EditMode and hides the at-most-once rule. Reusing the enemy `DeathSequence` does not fit, because it models linger and sink rather than a prompt and restart.

### D2: `PlayerDeathTimings` and `PlayerDeathConfig` follow the enemy pattern
`PlayerDeathConfig` (ScriptableObject, `Assets/Data/Combat/PlayerDeathConfig.asset`) holds `promptDelaySeconds` (default 2.0, a little longer than `Death_D`; the exact clip length is measured in the editor and noted in the tooltip) and `deathCrossfadeSeconds` (default 0.1). `ToTimings()` returns an immutable `PlayerDeathTimings` with `Sanitize(out string error)`, which sets negative or NaN fields to 0, as `DeathTimings` does. A missing config falls back to `PlayerDeathTimings.Zero` plus one error. The run must always be restartable, so a bad config never blocks the prompt.

### D3: `PlayerDeath`, the thin adapter that locks the player by switching components off
`PlayerDeath` sits on the Player and has serialized references to `HealthComponent`, `PlayerCombat`, `PlayerMovement`, `PlayerHitDetector`, `PlayerAnimation` and `DeathPromptView`. Each is found on the same object when empty, once in `Awake`. On `HealthComponent.Died` it does the following, in this order:
1. `combat.Cancel()`: this closes the hit window and drops the buffer. `PlayerAnimation` may react by crossfading to Locomotion, which step 4 overrides.
2. It disables `PlayerCombat`, `PlayerHitDetector` and `PlayerMovement`. Disabling `PlayerMovement` also disables the `Player` action map, which locks the input.
3. `playerAnimation.PlayDeath(crossfade)`. This new public method crossfades to the `Death` state, then disables `PlayerAnimation` so neither `StateChanged` nor `Speed` writes can replace the death animation.
4. `sequence.NotifyDied()`.

`Update` only calls `sequence.Tick(Time.deltaTime)`. The event-driven prompt is shown through `DeathPromptView.Show()`.
*Why disable components instead of adding an `IsDead` check to each one:* the existing scripts and their tests stay unchanged, and an off component cannot act by accident. *Alternative:* a shared `IPlayerState` that every script queries. That is more flexible, but it touches every script for a one-way, end-of-run state.
*Gravity:* while `PlayerMovement` is off the `CharacterController` is not moved, so the player stays where it died. It is grounded in all current arenas. This is recorded as a risk.

### D4: Same-frame hits follow the existing order, with no new mechanism
- *Later enemy hits:* `Health` already ignores damage after `IsDead` and raises no event, so the second orc's hit in the same `LateUpdate` pass does nothing. This is tested against `Health` with two `TakeDamage` calls, and the HUD model shows "0 / 100".
- *The player's own hit:* `PlayerHitDetector.LateUpdate` (order 0) runs before `EnemyAttack.LateUpdate` (order 100), so the player's hit for the frame resolves first and stands. From the next frame `PlayerHitDetector` is off and the combo is cancelled. This order is written down in `docs/architecture.md` and in a comment on `PlayerDeath`. No execution-order attribute changes.
- *Death raised from a listener during `Damaged`:* `Health` latches death before events, so `Died` still fires once and `PlayerDeath` runs once.

### D5: `HealthBarModel`, a plain C# view-model with its view separate
`HealthBarModel(int maxHp, int currentHp)` exposes `Fill` (0–1, `current / max`, clamped), `Label` (`"{current} / {max}"`), `IsEmpty` and an event `Changed`. `Apply(DamageResult r)` sets current HP from `r.CurrentHp`, clamped to 0 and max, and raises `Changed` only when the value changed. A `maxHp` below 1 throws, as `Health` does. The model never reads `Health` itself, so the "updates only on damage" rule holds by construction.

`HealthBarView` (MonoBehaviour, uGUI) has a serialized `HealthComponent target`, `RectTransform fill` and `TMP_Text label`. In `Start` (after `HealthComponent.Awake` has built `Health`) it builds the model from `target.CurrentHp`/`MaxHp`, subscribes to `target.Damaged → model.Apply` and renders on `Changed`. Rendering sets `fill.anchorMax.x = Fill` and `label.text = Label`. The anchor approach needs no sprite (`Image.Type.Filled` needs one). It runs in `Start` and on events only and has no `Update`. With a missing target or `MaxHp == 0` it logs one error and calls `gameObject.SetActive(false)`.
*Alternatives:* UI Toolkit (the user chose uGUI), or a `Slider` (interactive by default, more to switch off).

### D6: `DeathPromptView` with uGUI, an EventSystem and a `UI/Restart` action
- The scene gets a `HUD` Canvas (Screen Space Overlay, `CanvasScaler` Scale With Screen Size at 1920×1080) with two children. `HealthBar` sits in the top-left. `DeathPrompt` is a full-screen dim panel with a TMP "You died" title and a `Button` labelled Restart, inactive at start.
- An `EventSystem` with `InputSystemUIInputModule` (from the Input System package) uses the project-wide actions' `UI` map. This gives mouse click and Submit (Enter, gamepad South).
- A new `Restart` action is added to the `UI` map, bound to `<Keyboard>/r` and `<Gamepad>/start`. `DeathPromptView` resolves `UI/Restart` once in `Awake`, as `PlayerCombat` resolves `Player/Attack`, and enables it only while it is shown.
- `DeathPromptView.Show()` activates the panel and selects the button (`EventSystem.current.SetSelectedGameObject`). The button's `onClick` and the Restart action both call one `RequestRestart` callback that `PlayerDeath` provides. `PlayerDeath` asks the sequence and, only on `true`, calls `SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex)`. A synchronous load is WebGL-safe and the scene is small.
- Static registries (`AiTargetRegistry`, `HurtboxRegistry`) unregister in `OnDisable` when the scene unloads, so a reload leaves them clean. Domain-reload-off Play mode starts are already handled by their `SubsystemRegistration` reset.
*Alternative:* putting Restart in the `Player` map. That map is disabled on death (D3), so the action would be dead too.

### D7: The Death state in `Player.controller`
A `Death` state with clip `Death_D`, Write Defaults matching the other states, and no transitions. It is entered only by `PlayerAnimation.PlayDeath` with `CrossFadeInFixedTime`. It is added through MCP tools and followed by a console check. Root motion stays off, as on the scene's Animator today.

### D8: Assembly references and namespace
`Game.Runtime.asmdef` gains `UnityEngine.UI` and `Unity.TextMeshPro`. Both ship with the installed `com.unity.ugui` 2.0.0, so no package is added. New code goes into `Game.Combat` (`PlayerDeathSequence`, `PlayerDeathTimings`, `PlayerDeathConfig`, `PlayerDeath`) and a new `Game.UI` folder and namespace (`HealthBarModel`, `HealthBarView`, `DeathPromptView`). `HealthBarModel` depends only on `DamageResult`.

### D9: Tests (EditMode)
- `PlayerDeathSequenceTests`: Alive until `NotifyDied`; a second `NotifyDied` is a no-op; the prompt stays hidden before the delay (1.9 s) and shows at 2.0 s; a delay of 0 shows on the first tick; a restart before the prompt returns false; the first restart after the prompt returns true and later ones return false; events fire once each.
- `PlayerDeathTimingsTests`: defaults are valid; negative and NaN values are set to 0 and the error names the field; the Zero fallback is valid.
- `HealthBarModelTests`: full at start; 92 after an 8-damage hit; 59 after 8, 25 and 8; overkill gives 0; a result after death keeps 0; no `Changed` event when the value does not change; an invalid max throws; a max of 80 gives "80 / 80".
- `PlayerDeathHitRulesTests`, against `Health`: a second hit in the same frame after the lethal one raises no `Damaged` event, and `Died` is raised once.
- The input lock and the animation cannot be tested in EditMode, so they are covered by the manual Play-mode checks in tasks.md.

## Risks / Trade-offs

- [The player dies in mid-air in a future arena with gaps, and stays floating because movement is off] → No gaps exist today. When jump or falling arrives, `PlayerDeath` can keep the gravity step. This is noted in `docs/architecture.md`.
- [`PlayerAnimation` crossfades to Locomotion on `Cancel()` before `PlayerDeath` crossfades to Death in the same frame] → The second `CrossFadeInFixedTime` in the same frame wins. This is checked manually: death from mid-combo must not flash idle.
- [`Death_D` is longer than 2 s, so the prompt covers the fall] → Measure the clip length when adding the state, set the default delay to clip length + 0.2 s, and state the value in the tooltip.
- [The scene is not at build index 0 or is missing from the build list in a WebGL build] → It is index 0 today. The restart uses the active scene's `buildIndex`, and the WebGL test build checks this.
- [The EventSystem selection is lost when the mouse clicks on empty space, so gamepad Submit stops working] → The R / Start action still restarts, and that is enough for this slice.
- [A future second player-death listener, such as the wave flow, also wants to own the restart] → M8 replaces `PlayerDeath`'s restart call with its own flow. The sequence class stays.

## Migration Plan

This is additive. Rollback means removing `PlayerDeath` and the HUD Canvas from the scene. The other components keep working, because their behaviour is unchanged.
