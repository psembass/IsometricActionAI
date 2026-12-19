# Proposal

## Why

Each phase's length sets both the move's timing and its animation speed: `MoveAnimationMap` plays each phase's span of the clip over exactly that phase's frames. So the owner changes startup, active or recovery to speed up part of an attack.

Every window edge, the lunge length and the end-turn frame are stored as absolute frames from the move's start. When a phase changes length, they stay where they were. The move then breaks the validation rules ("Hit window must start at the first active frame", "lunge must not exceed startup plus active") until each number is moved by hand. One speed tweak turns into a series of hand edits.

In the shipped data these positions are almost always tied to the phases:
- the Hit window is the active phase;
- the Cancel window is the whole move;
- the Chain window opens at the active start;
- the NS end turn starts at the active end.

## What Changes

- **Window edges become points inside a phase.** Each Hit, Chain, Cancel, Invulnerability and Armor window's start and end becomes a **phase point**: a phase (startup, active or recovery) plus a position from 0 to 1 within that phase. A point is resolved to a whole frame from the current phase lengths. Changing a phase's length therefore moves every point in or after it with it. Because the clip is stretched evenly over each phase, a point stays on the same animation pose.
- **The lunge and end turn become phase points too.**
  - The lunge's spread runs from the move's start to a phase point (`lungeEnd`), instead of being a frame count.
  - A combo move's end turn starts at a phase point (`endTurnFrom`), instead of being a frame.
- **Default windows for new moves:**
  - Hit = the active phase;
  - Cancel = the whole move;
  - Chain = from the active start into the recovery.
- **The resolved frames do not change.** Everything at run time (combo, hit detection, enemy swings, the debug view) still runs on whole frames. Only the authored data changes.
- **Validation changes.**
  - A point's position must be a number from 0 to 1, so a window can no longer end past the move.
  - The existing frame rules are checked on the resolved frames.
- **Enemy swings simplify.** When a too-short wind-up or active phase is raised, the windows follow the new lengths on their own. The frame-insertion code goes away.
- **Inspector.** Each phase point is drawn as a phase dropdown plus a 0–1 slider. Each window shows its resolved frames read-only, so the owner still sees the frame data.
- **One-time migration of every shipped move asset**, keeping each resolved frame identical to today's:
  - `PlayerComboTreeConfig`, `PlayerComboConfig` and `TestComboConfig`;
  - both orc attack configurations;
  - the throwaway `MoveDataProbe`.

## Capabilities

### Modified Capabilities
- `move-timing`: window bounds are authored as phase points and resolved to frames; validation adapted.
- `player-combat`: the lunge length and the end-turn start are phase points; configuration validation adapted.
- `enemy-attack`: a raised wind-up or active phase keeps each window in its phase.

## Impact

- **Code (plain C#):**
  - `Game.Combat.Moves`: `MoveWindow`, a new `MovePoint`, `MoveData`, `MoveTimeline` and `MoveValidator`;
  - `AttackStepConfig`, `ComboTimings`, `ComboConfig` and `ComboTreeConfig` (defaults);
  - `EnemyAttackSettings` and `EnemyAttackConfig`.
- **Editor:** a property drawer and a one-time migration step in `Game.Editor`.
- **Tests:** EditMode tests that build windows from frames move to phase points. Behaviour tests keep their frame expectations.
- **Assets:** the six move assets listed above, migrated through MCP.
- **Order:** this change edits requirements that `branching-combo` and `air-combo` also touch. It is archived after both of them.
- **Out of scope:**
  - stun, knockback and hitstop stay in frames, because they are gameplay lengths, not animation poses;
  - the dash's invulnerability window in `MobilityConfig` is not a move window and is unchanged.
