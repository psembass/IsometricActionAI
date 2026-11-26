# Proposal

## Why

Damage, the orc's Hit clip, flash and shake all fire the moment an attack's hit window opens, but the windows in `PlayerComboConfig` were placeholder numbers never matched to the sword animations. Measured on the real clips, the blade is still behind or beside the player when the window opens, so the orc reacts before the sword reaches it. It is worst on Attack3, whose strike comes late in a long wind-up. The hitboxes also sit about a metre too high, so they cover the orcs' heads instead of the height the blade travels at.

## What Changes

- Each of the three attacks gets a hit window that opens when the blade enters the hit zone and closes when it leaves it, taken from the measured clips (the blade tip's path in the player's local space, sampled at 60 Hz).
- Each hitbox is moved and resized to the volume the blade passes through during its window: lower (centred about 0.35 to 0.5 m below the player's origin, which is the middle of its body capsule), and no deeper than the blade's reach.
- A new EditMode test pins the windows to the measured contact intervals and checks the configuration still validates, so a later retune cannot silently move damage back to the wind-up.
- A Play-mode check by the user: the hit lands when the sword visibly touches the orc, on all three attacks.
- Values are starting points from the measurement. The user adjusts them in Play mode if a swing still feels early or late (the config is the one place to tune).

Out of scope: a hitbox that follows the weapon bone or sweeps along the blade (kept as a later option if box timing cannot look right), changes to attack durations, chain windows, lunge or damage, the orc's feedback code, and the animations themselves.

## Capabilities

### New Capabilities
- None.

### Modified Capabilities
- `hit-detection`: adds the requirement that an attack's hit window and hitbox match the blade's visible contact with a target, so damage and its feedback land when the sword reaches the target.

## Impact

- **Config:** `game/Assets/Data/Combat/PlayerComboConfig.asset` (hit window start and end, hitbox centre and size of the three attacks; damage, durations, chain windows and lunge unchanged).
- **Tests:** one new EditMode test file for the combo configuration.
- **Code:** none in game scripts. The measurement is an editor script run through MCP and not committed.
- **Docs:** `docs/architecture.md` (hit-detection section: how the windows were derived), `docs/ai-log.md`.
- **Scene and prefabs:** none.
- **Related change:** `enemy-health-death` still has its Play-mode section open. Its checks are best run after this retune, in one pass.
