# Proposal

## Why

The player health bar is a placeholder: a plain stretched rectangle and a "92 / 100" label. It doesn't match the game's dark-fantasy, cel-shaded look. The project owner has supplied designed lifebar art (`docs/art/Lifebar_empty.png`, `docs/art/Lifebar_full.png`, with `UI_lifebar.jpeg` as a 3/4-filled reference) and wants it on screen with no numbers.

## What Changes

- The HUD health bar is drawn with the designed art: an ornate frame with a dark slot, and a glowing red fill inside the slot.
- The red fill covers the slot from its left end in proportion to current HP: empty slot at 0 HP, full slot at max HP, 3/4 of the slot at 75 HP of 100.
- **BREAKING (HUD):** the "<current> / <max>" label is removed. The bar shows no numbers.
- These rules stay as they are:
  - the bar updates on each damage notification and is never polled
  - the bar empties exactly at death
  - the display rules are testable without UI
  - a missing player health is logged once and the bar hides

Out of scope:
- animating the fill (drain trail, flash on hit, low-HP pulse)
- enemy health bars
- a mana or stamina bar
- scaling the bar per resolution beyond the canvas's existing scaler

## Capabilities

### New Capabilities
- None.

### Modified Capabilities
- `player-hud`:
  - the bar shows the designed lifebar art instead of a plain fill
  - the "current / max" label requirement and its scenarios are removed; scenarios now check only the fill

## Impact

- Code:
  - `Game.UI.HealthBarModel`: `Label` removed.
  - `Game.UI.HealthBarView`: drops the TMP label and the anchor-stretched rectangle; drives a filled uGUI `Image` instead.
  - `HealthBarModelTests`: label assertions removed.
- New assets under `Assets/Art/UI/HUD/`:
  - `Lifebar_empty.png` (frame + empty slot)
  - `Lifebar_fill.png` (red fill only, derived from `Lifebar_full.png`)
- Scene `FortArena.unity`: the `HealthBar` UI object is rebuilt, and its label is disabled.
- `docs/assets.md`: new entries. No new packages: uGUI `Image` is already in `com.unity.ugui`.
