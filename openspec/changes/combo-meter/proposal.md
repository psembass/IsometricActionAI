# Proposal

## Why

The owner wants a simple combo meter: a count of the player's successful attacks, shown in the top-right corner as "COMBO 6" (later changed by the owner to "Combo 6"). It rewards keeping up the pressure and not getting hit.

## What Changes

- **Count.** Each enemy the player's attack damages adds 1 to the combo. One swing that damages three enemies adds 3. A hit that removes no HP (dead or invulnerable target) adds nothing.
- **Break on damage.** The combo goes back to 0 when the player loses HP, guarded chip damage included.
- **Break on timeout.** The combo goes back to 0 when the player has damaged no enemy for the timeout, 3 seconds by default, tunable in the Inspector.
- **HUD.** A "Combo N" label in the top-right corner, shown from 2 hits (tunable), hidden otherwise.

Out of scope: a best-combo record, ranks or grades, score, animation or sound of the label.

## Capabilities

### New Capabilities
- `combo-meter`: how the combo counts, breaks and is shown.

## Impact

- Code:
  - `HitstopHit.Apply` returns whether HP was removed; `HitScanner.Scan` returns how many targets lost HP.
  - `PlayerHitDetector` raises an `EnemiesDamaged` event with that count.
  - New plain C# `ComboMeter` (count, break, timeout) and a thin `ComboMeterView` (uGUI/TextMeshPro).
- Scenes: a combo label on the HUD canvas of the scenes that have the player health bar, added through MCP.
- No new packages, no new assets.
