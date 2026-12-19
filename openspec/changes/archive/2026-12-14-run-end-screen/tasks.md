# Tasks

## 1. Font

- [x] 1.1 Download Grenze Gotisch TTF and `OFL.txt` from the google/fonts repository into `Assets/Art/UI/Fonts/GrenzeGotisch/`; verify that the files exist and that the license is OFL 1.1
- [x] 1.2 Create the TMP SDF font asset (dynamic) from the TTF; verify that it renders "Game Over", "Thank you for playing" and "Play again" with no missing glyphs
- [x] 1.3 Add the font to `docs/assets.md` (source, OFL 1.1, tool)

## 2. Victory logic

- [x] 2.1 Add `RunVictoryConfig` (delay, Min 0, default 2 s), a sanitize step, and `Data/Combat/RunVictoryConfig.asset`; verify that the asset exists with 2 s
- [x] 2.2 Add plain C# `RunVictorySequence` with `RunVictorySequenceTests`, covering:
  - the delay boundary (1.9 / 2.0 s)
  - zero delay
  - restart only once and only while Shown
  - cancel during Waiting
  - repeated notify keeping the schedule

  Verify that the tests pass.

## 3. View, player and death wiring

- [x] 3.1 `PlayerMovement.Freeze()`, with `EnterDeadMode` calling it; verify that the existing death tests still pass
- [x] 3.2 `DeathPromptView.Show(outcome, handler)` with serialized titles; `PlayerDeath` passes GameOver; verify that it compiles with no console errors
- [x] 3.3 Thin `PlayerVictory` (no `Update` lookups; it ticks the sequence); verify that it compiles

## 4. Scene

- [x] 4.1 Through MCP:
  - the font on `Title` and `Label`, with text "Game Over" / "Play again"
  - the button `Image` at alpha 0
  - `targetGraphic` set to the label, with the colour tints from the design
  - `PlayerVictory` added to the Player, wired to `WaveSpawner`, the prompt and the config

  Verify by checking the console after each change.
- [x] 4.2 Run all EditMode tests; verify they all pass
- [x] 4.3 Play check by script: kill the player, then show Game Over; clear the waves, then show Thank you for playing with the player frozen
- [x] 4.4 Owner check in the editor: the look, the red on hover, and Play again by click, Enter and R on both screens

## Workflow follow-up

- Update the `player-death` main spec's Purpose ("You died" prompt) when archiving.
- Append the AI log entry.
- Archive after the owner's check.
