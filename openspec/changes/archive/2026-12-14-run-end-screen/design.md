# Design

## Context

`HUD/DeathPrompt` (`DeathPromptView`) has:
- an always-active root
- a `Panel` with a TMP `Title` and a `RestartButton` (uGUI `Button` with an `Image` box and a TMP `Label`)

`PlayerDeath` wires the prompt's restart handler in `Awake` and calls `Show()` when its plain-C# `PlayerDeathSequence` reaches PromptShown. `PlayerDeathSequence` also owns the death's single-restart rule.

`WaveSpawner` raises `AllWavesCleared` once.

`PlayerMovement.EnterDeadMode()` disables the Player input map and holds position. The other player components are stopped and disabled by `PlayerDeath.OnDied`.

## Goals / Non-Goals

**Goals:**
- one view for both outcomes
- victory logic testable without Unity
- no new packages

**Non-Goals:**
- renaming `DeathPromptView` or the scene object. A rename would break the serialized references for a cosmetic gain; it can be done later on its own.

## Decisions

1. **The view gets the outcome and handler at show time.** `DeathPromptView.Show(EndScreenOutcome outcome, Action restartHandler)`:
   - it sets the title from serialized `gameOverTitle` / `victoryTitle` strings (defaults "Game Over" / "Thank you for playing")
   - it stores the handler
   - the existing `_shown` guard makes a second `Show` a no-op, which gives "one end screen per run" in one place
   - `SetRestartHandler` is removed
   - *Alternative considered:* two prompt objects. That duplicates the input wiring, and both could show at once. Rejected.

2. **Play again stays a `Button`.** Its `Image` stays as the raycast target but with alpha 0, so there is no visible box. `targetGraphic` becomes the TMP label, with a ColorTint transition:
   - normal: light parchment, `#E8DCC0`
   - highlighted: red, `#D02020`
   - pressed: darker red
   - selected: the normal colour, so the selection that Submit needs does not keep it red without a hover
   - disabled: grey

   This needs no hover code and keeps click and Submit for free.

3. **Victory logic in plain C#.** `RunVictorySequence` has the phases Playing, Waiting, Shown and Restarting:
   - `NotifyAllCleared()` starts Waiting
   - `Tick(dt)` moves to Shown after the delay and raises `Shown`
   - `RequestRestart()` returns true once, only while Shown
   - `Cancel()` (the player died) returns from Waiting to a terminal Cancelled phase, so Shown never fires

   It mirrors `PlayerDeathSequence` on purpose, so both are tested the same way.

4. **`PlayerVictory` (thin MonoBehaviour on the Player):**
   - it caches `WaveSpawner`, `HealthComponent`, `PlayerCombat`, `PlayerMobility`, `PlayerStun`, `PlayerMovement` and the prompt via serialized fields, with `GetComponent` fallbacks in `Awake` only
   - on `AllWavesCleared`: if the player is already dead it ignores the event, otherwise it notifies the sequence
   - on `health.Died` during Waiting: it cancels
   - on Shown it freezes the player, the same way as `PlayerDeath.OnDied` minus the death animation and the hit detector (no enemies remain): stun stop, mobility stop/off, combat ForceEnd/off, `movement.Freeze()`
   - it then calls `prompt.Show(Victory, RequestRestart)`; a restart reloads the active scene

5. **`PlayerMovement.Freeze()`.** It holds position and disables the Player input map, the same body as today's `EnterDeadMode`. `EnterDeadMode` calls `Freeze()`, so death behaves exactly as before. With speed 0 the animator stays in idle locomotion.

6. **Font.**
   - `GrenzeGotisch` TTF from the google/fonts repository (`ofl/grenzegotisch`), with its `OFL.txt`
   - a TMP font asset generated in the editor from the TTF: SDF, dynamic atlas, so WebGL gets glyphs on demand without a big static atlas

   If the repository only has the variable font (`[wght]`), TMP uses its default instance. A heavier look can be faked with the TMP material's dilate if needed.

7. **`RunVictoryConfig` ScriptableObject** with `delaySeconds` (Min 0, default 2). It is validated like `PlayerDeathTimings.Sanitize`: negative or NaN gives an error and 0 is used.

## Risks / Trade-offs

- [Dynamic TMP atlas on WebGL adds glyphs at runtime, a small hitch the first time the text appears] → the end screen's few glyphs are added at scene load by the title/label already existing in the scene (inactive objects still need a rebuild). Acceptable for a vertical slice.
- [Mouse click on "Play again" may also register as an attack click] → the player is frozen or dead when the screen shows, and the scene reloads at once.
- [`DeathPromptView` name no longer matches its role] → kept for scene-reference stability; noted as possible later cleanup.
