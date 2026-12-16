## Context

The plunge already exists in code:
- `MobilityPhase.Plunge` hangs, then dives;
- `PlayerMobility` turns an attack press in Rising or Falling into a plunge;
- landing starts combo step 5, the slam.

`branching-combo` added the two-button tree, but no air moves. The new clips are 74 frames at 24 fps (3.08 s), much slower than gameplay timing. The contact sheets show:
- **A:** wind-up on frames 0–8, then a horizontal sweep from front-right round to the back on frames 8–20. The sword reaches an overhead pose at about frame 52.
- **B:** starts in that overhead pose and lowers the sword on frames 12–28. A fast horizontal sweep from left through front to right runs on frames 29–41, then the sword is held low and behind until it snaps up at the end.

## Goals / Non-Goals

**Goals:**
- Air combo N, N, N: AirAttack1, AirAttack2, plunge. S in the air: the plunge.
- Reuse the combo machine for timing, buffering and hits, and the mobility machine for vertical motion.

**Non-Goals:**
- Launchers, juggling, or air hits on airborne enemies.
- Air dashes.
- Strong air moves other than the plunge.

## Decisions

**D1. The air attacks are combo moves 11 and 12.**
- They are tree moves with Hit and Chain windows, so hit detection, hitstop, the animation map and validation all apply unchanged.
- They are present only when the configuration provides them (`HasStep`). `ComboTreeConfig` always does; `ComboConfig` never does.
- Successors:
  - AirAttack1: N → AirAttack2, S → plunge.
  - AirAttack2: N → plunge, S → plunge.
- No ground opener reaches them. Mobility starts AirAttack1 with `StartAirAttack()`.

**D2. "Successor = plunge" is a request, not a move.**
- When the combo would chain into step 5 from an air move, it raises `PlungeRequested` and goes idle. The slam itself still starts when the dive lands.
- `PlungeRequested` is raised before the idle state change, so mobility is already in Plunge when listeners see the combo go idle.
- Air moves never restart a ground combo. A press after their chain window closes is dropped.

**D3. New mobility phase `AirAttack`.**
- `TryAirAttack()` works from Rising or Falling, once per jump; the flag resets on the next jump.
- The phase imposes a vertical velocity of −`airAttackFallSpeed`. The default is 0, a hang.
- `EndAirAttack()` switches to Falling. `PlayerMobility` calls it when the combo goes idle during the phase, which covers a move ending, a stun and a force end.
- `TryPlunge()` also works from AirAttack.
- If the ground is touched during AirAttack (only possible with a fall speed above 0), the phase ends: Landing, or None when the landing duration is 0. `PlayerMobility` then ends the combo.

**D4. Press routing.**
- In Rising or Falling, the mobility adapter handles both buttons:
  - N starts the air combo when it is available, otherwise the plunge;
  - S starts the plunge, in the tree only.
- In AirAttack, presses pass the attack gate and go to the combo, which applies its chain and buffer rules.
- The press that started AirAttack1 is consumed: the gate blocks presses for the rest of that frame, so `PlayerCombat` does not also buffer it as a chain.

**D5. Animation.**
- Each clip gets one trimmed sub-clip in its importer:
  - `AirAttack_A`: frames 0–52, ending in the overhead pose B starts from;
  - `AirAttack_B`: frames 12–68.
- Two animator states, `Combo_Air1` and `Combo_Air2`, at speed 1.
- `PlayerAnimation` does not crossfade to locomotion when the combo goes idle while the player is in an air phase (AirAttack, Rising, Falling, Plunge or Landing). The mobility phase change blends to the falling or plunge pose instead.

**D6. Placeholder frame data** (60 fps; markers in each sub-clip's own 24 fps frames):

| Move | Startup / Active / Recovery | Hit | Chain | Markers (startup / active / recovery) | Damage |
|---|---|---|---|---|---|
| AirAttack1 | 10 / 9 / 26 | 10–19 | 10–45 | 0 / 8 / 19 | 10 |
| AirAttack2 | 14 / 10 / 28 | 14–24 | 14–52 | 0 / 17 / 29 | 12 |

- Both moves:
  - hitbox center (0, −0.7, 1.1), size (2.2, 2.4, 1.6), reaching down to grounded enemies from the jump's height;
  - lunge 0.2 m over 6 frames;
  - stun 30 frames;
  - knockback 0.3 m over 10 frames;
  - hitstop 4 frames.
- The clips play at about 2–3.5× their authored speed. Tuning that is left to the playtest.
- These are the code defaults. The asset `PlayerComboTreeConfig` now uses retimed clips: all four air clips (the two attacks and their separate `_Rec` recoveries) are retimed to 30 frames at 60 fps (`tools/blender/retime_clip.py`). Each air move plays two segments at speed 1, the attack clip and then its recovery clip (animator states `Combo_Air1_Rec`, `Combo_Air2_Rec`):

| Move | Startup / Active / Recovery | Markers (startup / active / recovery, segment 0) |
|---|---|---|
| AirAttack1 | 15 / 10 / 30 | 0 / 15 / 25 |
| AirAttack2 | 12 / 10 / 30 | 0 / 12 / 22 |

  The attack clips are cut where their pose meets the recovery clip's first frame (A at frame 26, B at 23; the dropped end frames swing away, up to 95° a frame on B). The Hit, Chain and Cancel windows, lunge, hit values and hitbox are unchanged (windows are phase points, so they follow).

## Risks / Trade-offs

- **Floaty feel.** The hang lasts as long as the air combo. The owner can tune it with `airAttackFallSpeed`, the move lengths, or by leaving the chain early.
- **Low air attacks.** An air attack started just after takeoff hangs low. Ground enemies are still hit by the tall hitbox.
- **New animator states.** They need the console checked after the controller changes.

## Migration Plan

1. Add the code and tests.
2. Set up the sub-clips and states, then add the air moves to `PlayerComboTreeConfig.asset`. `ComboConfig` assets are untouched.
3. Rollback: assign `PlayerComboConfig`, and the air behavior is the plunge only.
