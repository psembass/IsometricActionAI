# Proposal

## Why

Enemies can now hit the player (enemy-attack), but at 0 HP nothing happens: the player keeps running and attacking, and the only sign of damage is a console line. The design doc's lose condition ("loses at 0 HP … followed by a restart") and its HUD ("player health") need a player death, a restart and a health bar before the wave loop (M8) can be built on top.

## What Changes

- **Player death state.** When the player's `HealthComponent` raises `Died`, the player enters a final Dead state in that same frame. The running combo is cancelled, attack and move input are ignored, the player's hitbox can no longer deal damage, and the death animation plays once.
- **Death animation.** The clip already exists: `Death_D` in `Assets/Art/Animations/retargeted_animations.fbx` (frames 0–52, Loop Time off). `Player.controller` has no Death state yet, so one is added (no transitions, entered from code, like the attack states). This is an MCP asset edit.
- **Enemies stop targeting the dead player.** This is already required by `enemy-ai` and `enemy-attack`, and `EnemyAi` already treats a dead target as no target. This change adds no new rule for it, only a verification step.
- **Same-frame hits.** These are defined and tested. Once the lethal hit lands, every later hit in that frame and after is ignored, with no extra damage notification and no HUD change. The player's own hit that was resolved earlier in the same frame still counts, and after death the player deals no more damage.
- **Restart.** A configurable delay after death (default about the length of the death clip), a simple "You died" panel appears with a **Restart** button. The button reloads the active scene. It is pre-selected, so mouse click, Enter or gamepad South activate it. The design doc's Restart binding (**R** / gamepad **Start**) also works while the panel is shown. A restart happens at most once per death.
- **Full health every run.** Reloading the scene recreates the player at max HP. Nothing carries over between runs.
- **Health bar HUD (uGUI).** A minimal bar in a screen corner shows current/max HP as a fill and a "72 / 100" label. A plain C# view-model holds the display logic (fill fraction, label, dead flag) and updates only from the `Damaged` event and the initial health state. A thin uGUI view renders it.
- **Death and HUD tuning** go in a new `PlayerDeathConfig` ScriptableObject (prompt delay, death crossfade), which is validated.
- **EditMode tests** cover the death rules (state transitions, prompt timer, single restart, same-frame hits) and the health-bar view-model.

Out of scope: menus, score, checkpoints, save system, healing pickups, enemy health bars, the wave counter, win conditions, the player's hit reaction animation, damage numbers, and bar animation (the bar changes instantly).

## Decisions confirmed by the user

1. **Restart style:** a "You died" prompt with a Restart button, shown after a delay (not an automatic reload).
2. **Starting HP:** the player starts every run at full health. The scene reload provides this.
3. **UI system:** neither system is used in the scene yet. uGUI (`com.unity.ugui` 2.0.0, which includes TextMeshPro) is installed and is used. UI Toolkit is not used.

## Capabilities

### New Capabilities
- `player-death`: what happens when the player's health dies. This covers the Dead state, the input and attack lock, the death animation, same-frame hit handling, the delayed "You died" prompt and the single scene restart.
- `player-hud`: the on-screen player health bar. This covers its view-model rules (fill, label, update on damage, behaviour at death) and the view.

### Modified Capabilities
- `player-combat`: the combo is cancelled on death, attack presses are ignored while dead, and no hit window opens.
- `player-movement`: move input is ignored while dead, and the player does not move or turn.
- `player-visual`: the character plays a one-shot death animation that nothing else replaces.

## Impact

- **Code (`Game.Combat`, `Game.Movement`, new `Game.UI`):** new plain C# classes `PlayerDeathSequence` (death and restart rules), `PlayerDeathSettings` with its `PlayerDeathConfig` ScriptableObject, and `HealthBarModel` (view-model). New thin MonoBehaviours: `PlayerDeath` (adapter), `HealthBarView` (uGUI) and `DeathPromptView` (uGUI panel and restart). `PlayerAnimation` gains a Death crossfade entry point. `PlayerCombat` and `PlayerMovement` are switched off by `PlayerDeath` and keep their own rules unchanged.
- **Assembly:** `Game.Runtime.asmdef` gains references to `UnityEngine.UI` and `Unity.TextMeshPro`. Both are already installed with `com.unity.ugui`, so **no new package** is added.
- **Input:** a `Restart` action is added to the existing `UI` map in `InputSystem_Actions.inputactions`, bound to R and gamepad Start, as listed in the design doc.
- **Assets and scene (MCP only):** a Death state in `Player.controller`. `PlayerDeathConfig.asset` in `Assets/Data/Combat/`. In `SampleScene`: a HUD Canvas with the health bar and the hidden death panel, an EventSystem with `InputSystemUIInputModule`, and `PlayerDeath` on the Player. `SampleScene` must stay in the build list at index 0, as it is today.
- **Docs:** `docs/architecture.md` and `docs/ai-log.md`. No new third-party assets. The death clip is already listed in `docs/assets.md` as part of the Mesh2Motion clip set.
- Existing tests must stay unchanged and green.
