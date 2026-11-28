# Tasks

Rules for every group: scene, prefab, animator-controller and input-actions edits go through the Unity MCP tools only (never YAML), and each edit is followed by a console check. If a step is not possible that way, stop and tell the user what to change in the editor. After each code group, run the EditMode tests through the tests-run tool. Before apply starts, show the user the list of files to create or change and wait for approval (AGENTS.md).

## 1. Death rules (plain C#)

- [x] 1.1 Add `PlayerDeathTimings` (prompt delay, death crossfade, `Sanitize(out error)`, `Zero`) and `PlayerDeathTimingsTests`. Verify: the tests show that defaults are valid, that negative and NaN fields become 0 with an error naming the field, and that `Zero` is valid.
- [x] 1.2 Add `PlayerDeathSequence` (`Alive → Dead → PromptShown → Restarting`, `NotifyDied`, `Tick`, `RequestRestart`, events) and `PlayerDeathSequenceTests`. Verify: the tests cover a second `NotifyDied` doing nothing, the prompt hidden at 1.9 s and shown at 2.0 s for a 2 s delay, a 0 s delay showing on the first tick, a restart before the prompt returning false, exactly one successful restart across repeated requests in the same and later ticks, and each event firing once.
- [x] 1.3 Add `PlayerDeathHitRulesTests` against `Health`. Verify: after a lethal hit, a second `TakeDamage` in the same frame raises no `Damaged` event, `Died` fires once in total, HP stays 0, and a `Damaged` listener that deals extra damage still produces one `Died`.

## 2. Health bar view-model (plain C#)

- [x] 2.1 Add `HealthBarModel` in a new `Game.UI` folder and namespace (`Fill`, `Label`, `IsEmpty`, `Changed`, `Apply(DamageResult)`, a constructor that throws for max < 1) and `HealthBarModelTests`. Verify: the tests show full and "100 / 100" at start, 0.92 and "92 / 100" after 8 damage, 0.59 and "59 / 100" after 8, 25 and 8, 0 and "0 / 100" on overkill, no change for a result after death, no `Changed` event when the value is unchanged, an exception for max 0, and "80 / 80" for max 80.

## 3. Config, assembly and input

- [x] 3.1 Add `PlayerDeathConfig` (ScriptableObject, tooltips, `[Min(0)]`, `ToTimings`) and create `Assets/Data/Combat/PlayerDeathConfig.asset`. Verify: it compiles, and the asset shows the defaults in the Inspector.
- [x] 3.2 Add the `UnityEngine.UI` and `Unity.TextMeshPro` references to `Game.Runtime.asmdef`, with no package added. Verify: the project compiles with no console errors, and `Packages/manifest.json` is unchanged.
- [x] 3.3 Through the MCP tools, add the `Restart` action to the `UI` map of `InputSystem_Actions` (button, `<Keyboard>/r`, `<Gamepad>/start`). Verify: the action appears in the actions editor with both bindings, and the `Player` map is unchanged.

## 4. Player death adapter and animation

- [x] 4.1 Through the MCP tools, add a `Death` state with the `Death_D` clip to `Player.controller` (no transitions, Write Defaults like the other states). Measure `Death_D`'s length with `script-execute`, set the config's default prompt delay to clip length + 0.2 s, and record the length in the config tooltip and in `docs/ai-log.md`. Verify: the state is listed in the controller, and the console is clean.
- [x] 4.2 Add `PlayerAnimation.PlayDeath(float crossfade)` (crossfade to `Death`, then disable the component). Verify: the existing EditMode suite still passes, and in Play mode, calling it from a temporary context menu or MCP script plays the death animation once and holds the last pose.
- [x] 4.3 Add the `PlayerDeath` adapter (cached references found in `Awake`; on `Died`: cancel combo, disable `PlayerCombat`, `PlayerHitDetector` and `PlayerMovement`, call `PlayDeath`, `NotifyDied`; `Update` ticks the sequence; one error and the `Zero` timings for a missing or invalid config; a comment documenting the frame order from design D4). Verify: it compiles, and the missing-config case logs exactly one error naming the Player.
- [x] 4.4 Through the MCP tools, add `PlayerDeath` to the Player in `SampleScene` with `PlayerDeathConfig` assigned. Verify: no console errors on Play start. Use the `HealthComponent` context menu "Debug: Take Damage" (set the debug amount to 100) on the Player and check that the player stops, plays the death animation, and ignores WASD, mouse and gamepad, and that both orcs go to Idle.

## 5. HUD view and death prompt (uGUI)

- [x] 5.1 Add `HealthBarView` (`Start` builds the model, subscribes to `Damaged`, renders `fill.anchorMax.x` and the TMP label, no `Update`, one error and hide when the target is missing). Verify: it compiles, and the existing suite passes.
- [x] 5.2 Add `DeathPromptView` (`Show()` activates the panel and selects the button; the button `onClick` and the `UI/Restart` action call the restart callback; the action is enabled only while shown). Wire `PlayerDeath` so that `PromptShown` calls `Show` and a successful `RequestRestart` reloads the active scene by build index. Verify: it compiles, and the existing suite passes.
- [x] 5.3 Through the MCP tools, create in `SampleScene` the `HUD` Canvas (Screen Space Overlay, `CanvasScaler` 1920×1080), the `HealthBar` (background, fill and label, top-left) with `HealthBarView` targeting the Player's `HealthComponent`, the inactive `DeathPrompt` panel ("You died" title and a Restart button) with `DeathPromptView`, and an `EventSystem` with `InputSystemUIInputModule`. Link `DeathPromptView` on `PlayerDeath`. Verify: the console is clean on Play start, the bar shows full with "100 / 100", and the prompt is hidden.

## 6. Integration checks in Play mode and docs

- [x] 6.1 Play-mode check of the hit flow: let an Orc Assassin hit the player and confirm that the bar and label drop by 8 in the same frame as the console log line. Then let the orcs kill the player and confirm that the bar shows "0 / 100", only one death line is logged, no further hit lines appear while the orcs stand by the body, and there is no idle flash between the combo and the death animation when the player dies mid-combo.
- [x] 6.2 Play-mode check of the restart flow: the prompt appears after the configured delay, not before. R before the prompt does nothing. Then each of click, Enter, R and gamepad Start (if a pad is available) reloads the scene once, with the player at 100 / 100, the orcs back at their start and the prompt hidden. Pressing Enter and R together reloads only once (no double load in the console).
- [x] 6.3 Missing-setup check: clear `HealthBarView`'s target and confirm one error and a hidden bar. Clear `PlayerDeath`'s config and confirm one error, and that after death the prompt appears in the next frame. Restore both afterwards, and confirm the scene has no leftover changes.
- [x] 6.4 Update `docs/architecture.md` (the player death flow, the frame order of same-frame hits, the HUD model/view split, the Restart action in the `UI` map, the mid-air gravity note) and append the task entry to `docs/ai-log.md`. Verify: both files describe the shipped behaviour and name the clip length measured in 4.1.

## Workflow follow-up

- Run the full EditMode suite once more, then archive the change with the `openspec-archive-change` skill after review.
