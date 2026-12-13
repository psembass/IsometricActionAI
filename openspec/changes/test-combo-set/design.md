# Design

## Context

`PlayerCombat` builds one `ComboTimings` from `PlayerComboConfig` and drives one `ComboStateMachine`. Every consumer (`PlayerHitDetector`, `PlayerAnimation`, `PlayerMobility`, debug views) reads `PlayerCombat.Timings` and the machine's step number, so they all follow whatever timings are active.

## Decisions

### D1. One machine, several timing sets
`ComboStateMachine` takes a list of `ComboTimings` sets (index 0 is the main set) and exposes the active one as `Timings`. `PressAttack(set)` carries the set of the button pressed; `PressAttack()` presses the main set, so existing callers and tests are unchanged. The active set only changes when a combo starts: from idle, by cutting Attack3's or the dash attack's/plunge's recovery, or by a buffered restart at the end of a recovery (the buffered press remembers its set). A press of the other set that would chain or be buffered for a chain is dropped. `StartDashAttack` and `StartPlunge` switch to the main set.

Rejected: two machines side by side. Every consumer would have to know which machine is running.

### D2. Set selection happens before the state change
The machine switches its active set before it raises `StateChanged`/`AttackStarted`, so a listener that reads `PlayerCombat.Timings` in the handler already sees the new set's step data.

### D3. Animation maps per move, not per step
`PlayerAnimation` caches one `MoveAnimationMap` per step number. With two sets, step 1 has two moves, so the cache is keyed by the step's `MoveData` instance (stable per `ComboTimings` snapshot).

### D4. Test set is a full `ComboConfig`
The state machine stays built around three steps, with Chain windows on Attack1 and Attack2. The test asset is therefore a full configuration: step 1 is the mocap attack, steps 2–3 and the dash attack/plunge are copies of the main asset's. The dash attack and plunge copies are validated but never used (D1).

### D5. Test step 1 frame data
From `Attack 1.blend` (60 fps, range 1–71, markers `startup` 1, `active` 15, `recovery` 25), the exported clip starts at Blender frame 1, so the markers are source frames 0, 14 and 24 of a 70-frame clip. The move is authored to play the clip at speed 1: startup 14, active 10, recovery 46. Windows: Hit 14–17, Chain 23–54, Cancel 0–70. Lunge, damage, hitbox, stun, knockback and hitstop are copied from the main Attack1. One segment, animator state `Attack1_Mocap`, state speed 1.

Retimed after the first test (2026-12-13), using per-phase playback speed (move-animation spec); the clip and its markers are unchanged:
- Step 1: startup 10, active 5, recovery 46 (total 61). Windows: Hit 10–13, Chain 14–45, Cancel 0–61. Startup plays at 1.4×, active at 2×, recovery at 1×.
- Step 2 is now the second mocap attack (`Attack2_Mocap`, markers at source frames 0, 14, 25): startup 10, active 5, recovery 58 (total 73). Windows: Hit 10–13, Chain 15–48, Cancel 0–73. Startup plays at 1.4×, active at 2.2×, recovery at 1×.

### D6. Input
`Player/TestAttack` (Button) bound to `<Mouse>/middleButton` only. `PlayerCombat` reads it like `Player/Attack`, behind the same attack gate. `PlayerMobility` reads it only to cut a dash recovery or a landing; during a dash or in the air the gate drops it (no dash attack or plunge from the test set).

## Risks

- A middle press during a combo started by left click is dropped silently. Intended: the sets never mix within one combo.
- The test set ships in builds while assigned. It is a portfolio slice, so this is accepted; clearing the field turns it off.
