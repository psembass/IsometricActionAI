# Proposal

## Why

The end of a run looks unfinished in two ways:
- the "You died" prompt uses the default font and a plain grey button, which clashes with the new designed lifebar and the dark-fantasy look
- clearing every wave ends the run silently: the player is left in an empty arena with no closure and no way to play again

## What Changes

- **End screen look**, shared by both outcomes:
  - the title and the action use Grenze Gotisch, a gothic font (SIL OFL 1.1)
  - the restart button becomes a plain text label, **Play again**, in the same font, with no button box
  - the label turns red while the mouse is over it
- **BREAKING (UI text):**
  - the death title "You died" becomes **Game Over**
  - the "Restart" button becomes the "Play again" label
  - death timing, inputs and the single-restart rule do not change
- **Victory:** clearing the last wave starts a designer-editable delay. When it ends:
  - the player is frozen (no move, attack, dash or jump)
  - the same end screen shows the title **Thank you for playing**
  - Play again reloads the run with the same inputs and single-restart rule as after death
- Only one end screen is ever shown per run: whichever outcome comes first.

Out of scope:
- score or time summary
- a main menu or quit option
- end-screen animation or fade-in
- music or sound

## Capabilities

### New Capabilities
- `end-screen`: what the run's end screen shows (font, titles per outcome, the Play again label and its hover colour), and that only one shows per run.
- `run-victory`: what happens after the last wave is cleared: the delay, freezing the player, showing the victory end screen, and restarting.

### Modified Capabilities
- `player-death`:
  - the death prompt is the end screen with the "Game Over" title
  - restart is triggered by the Play again label instead of a Restart button

## Impact

- Code:
  - `Game.UI.DeathPromptView`: takes the outcome and the restart handler when shown, and sets the title
  - `Game.Combat.PlayerDeath`: passes the Game Over outcome
  - new plain C# `RunVictorySequence`, thin `PlayerVictory`, `RunVictoryConfig` ScriptableObject
  - `PlayerMovement.Freeze()`
- New assets:
  - `Assets/Art/UI/Fonts/` (Grenze Gotisch TTF, OFL license file, TMP font asset)
  - `Assets/Data/Combat/RunVictoryConfig.asset`
- Scene `FortArena`: the `HUD/DeathPrompt` look, and `PlayerVictory` on the Player.
- `docs/assets.md`: font entry. No new packages.
