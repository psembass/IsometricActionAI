# Design

## Context

`ComboStateMachine` runs a fixed chain. Steps 1–3 are Attack1–3, and a Chain press always enters `step + 1`. Steps 4 and 5 are the dash attack and plunge, entered from mobility. Every consumer reads step numbers and gets the move from `ComboTimings.GetStep(step)`:

- `PlayerCombat`
- `PlayerHitDetector`
- `PlayerAnimation`
- `PlayerMobility`
- `PlayerMovement` / `MovementSolver`
- `PlayerGuard` / `GuardStateMachine`
- `PlungeImpactFeedback`
- the debug views

The `test-combo-set` change added several timing sets with one active per combo, picked by the button that started it. Each attack reads only its first Hit window and has one `AttackHitConfig`. Hit detection allows one hit per target per swing (`SwingId`).

## Goals / Non-Goals

**Goals:**
- A two-button combo tree, authored as data.
- Multi-hit moves and an end-of-move facing turn.
- The old combo works unchanged when its asset is assigned.
- Small edits in consumers.

**Non-Goals:**
- A generic graph editor.
- Strong attacks for the gamepad.
- Air or dash variants of the strong attack.

## Decisions

### D1. Move ids stay integers; the tree adds ids 6–10
Ids 1–3 stay N1–N3 (Attack1–3), 4 stays the dash attack and 5 the plunge. New ids:

| Id | Move | Clip |
|---|---|---|
| 6 | N4 | `Attack_4` |
| 7 | S | `Attack_1_STR` |
| 8 | NS | `Attack_2_STR` |
| 9 | NNS | `Attack_3_STR` |
| 10 | NNNS | `Attack_4_STR` |

Code that tests for "dash attack" (4) or "plunge" (5) is untouched. Code that tests `step < StepCount` or `step + 1` moves to the tree (D2). `ComboTimings.StepCount` is removed; `LastStep` becomes 10.

Rejected: renumbering everything into one list. It would touch every consumer and test for no gain.

### D2. The tree is a successor table in `ComboTimings`
For each move id, `ComboTimings` holds two successors, one for a normal press and one for a strong press. 0 means "none". It also holds the two moves that start a combo from idle: N1 for a normal press, S for a strong press.

- A move with at least one successor is a **chain move**. It needs exactly one Chain window.
- A move with no successor is an **ender**.

The shipped tree:

| Move | Normal press | Strong press |
|---|---|---|
| N1 | N2 | NS |
| N2 | N3 | NNS |
| N3 | N4 | NNNS |
| N4, S, NS, NNS, NNNS | none (ender) | none (ender) |

`ComboStateMachine.PressAttack(AttackButton button)` replaces `PressAttack(int set)`:
- inside a chain move's Chain window, it enters `successor(current, button)` if there is one;
- a press whose button has no successor is dropped.

`PressAttack()` presses Normal, so existing callers and tests keep working.

### D3. Ender recoveries always play; restarts are buffered
Today a press during Attack3's recovery cuts it. In the tree, a press during an ender's recovery is remembered only when it falls in the last `inputBufferFrames` of the recovery. It then starts the button's opening move (N1 or S) when the recovery ends. Earlier presses are dropped.

The old linear fallback (D5) keeps Attack3's old "press cuts the recovery" rule through a per-config flag, `enderRecoveryCuts`. It is true for the old config and false for the tree, so the old combo plays exactly as before.

Chain-move recoveries keep today's rules: a press in the Chain window chains, a press just before it is buffered, and a press near the recovery end restarts.

**Playtest change: chains never cut the active phase.** A press in the Chain window used to chain at once, even mid-swing, so fast clicking cut each swing's active frames and sped up the combo. Now the chain starts no earlier than the active phase's end: the effective chain start is `max(Chain window start, startup + active)`. A press inside the window during the active phase is remembered (the last button wins) and fires at the active end. The buffer before the window is still measured from the window's own start. The rule is in `ComboStateMachine`, so it holds whatever the window data says, and it applies to every chain move, including the fallback and the air moves.

### D4. A buffered press remembers its button
`_bufferedPress` becomes the button that was buffered, or none. This replaces `_bufferedSet`. A chain buffered with Strong enters the strong successor when the window opens.

### D5. Two config assets behind one base type
`ComboConfigBase : ScriptableObject` has `abstract ComboTimings ToTimings()`.

- `ComboConfig`, the old asset type, derives from it and builds a linear tree: 1 → 2 → 3, no strong successors, `enderRecoveryCuts = true`.
- The new `ComboTreeConfig` serializes the moves listed below, then the buffer and the crossfades: N1–N4, S, NS, NNS, NNNS, the dash attack and the plunge.
- `PlayerCombat.config` changes its field type to `ComboConfigBase`. The serialized reference survives, because the asset's type derives from the field type. Assigning `PlayerComboTreeConfig` switches the player to the tree.

The existing `ComboConfig` validation becomes one function: chain moves need exactly one Chain window, and enders' Chain windows are not checked. Both assets use it.

### D6. Extra Hit windows each carry their own hit values
`AttackStepConfig` gets `List<AttackHitConfig> extraHits`:
- `hit` applies to the move's first Hit window, as today;
- `extraHits[i]` applies to Hit window i + 2, in start-frame order.

A move whose Hit window count is not `1 + extraHits.Count` is rejected, naming the move. Stun and knockback stay per move. Old data has an empty list, so it is unchanged.

The state machine walks every Hit window:
- `NextBoundary` takes the next window edge from all of them;
- `HitWindowOpened(step)` / `HitWindowClosed(step)` fire per window;
- a new `HitIndexThisTick` tells the hit detector which `AttackHitConfig` to use.

`SwingId` stays per attack, because the guard's counter bonus is keyed on it. Each window opening instead takes a new `HitWindowIdThisTick`, which `PlayerHitDetector` passes to the scanner. That is what turns "once per swing" into "once per Hit window" (hit-detection delta) with no change to `SwingHitTracker`.

Rejected: a new move type for "double attacks". NNNS is one move with one press. It has one long active phase (frames 19–67) and two Hit windows inside it.

### D7. The end-of-move turn
`AttackStepConfig` gets two fields:
- `endTurnDegrees`: 0 means no turn;
- `endTurnFromFrame`: the move frame from which the turn applies.

The turn happens when the move ends. That is either the end of its recovery, or a forced or cancelled end (dash, jump, stun, death) at or after `endTurnFromFrame`. An end before that frame does not turn. The machine raises `MoveEndTurn(degrees)`. `PlayerMovement` adds the degrees to its facing in that update, as a snap with no turn speed.

When NS reaches the end of its recovery, `PlayerAnimation` goes to idle/run with a crossfade of 0 instead of `exitCrossfadeFrames`. The clip ends on the idle pose facing backward, so with the facing turned 180° the switch is seamless. This relies on the mocap edit's `end_on_idle.py` pass. The second Hit window's hitbox has a negative z offset, so it covers the player's back while the facing has not yet turned.

Rejected: rotating the transform during the swing. The clip already turns the body, so turning the transform too would double the rotation.

### D8. Inputs
- `Player/TestAttack` is renamed `Player/StrongAttack`, still on `<Mouse>/middleButton` only.
- `Player/Attack` keeps left click and gamepad West.
- `PlayerCombat` reads both behind the same attack gate.
- `PlayerMobility` reads both to cut a dash recovery or a landing; a Strong press there starts S.
- During a forward dash only `Player/Attack` starts the dash attack. A Strong press during a dash's movement is ignored.
- During the dash attack's or plunge's recovery either button cuts it, starting N1 or S.

### D9. Frame data from the Blender markers
Each clip was exported starting at Blender frame 1, so a marker at Blender frame f is clip frame f − 1. Every phase plays at speed 1, so frame data matches the clip (move-animation). Each move is one segment on its own animator state (`Combo_N1` … `Combo_NNNS`).

| Move | Clip | Frames | Startup | Active | Recovery | Hit windows | Chain window |
|---|---|---|---|---|---|---|---|
| N1 | Attack_1 | 70 | 12 | 11 | 47 | 12–23 | 12–53 |
| N2 | Attack_2 | 64 | 13 | 11 | 40 | 13–24 | 13–54 |
| N3 | Attack_3 | 50 | 9 | 5 | 36 | 9–14 | 9–44 |
| N4 | Attack_4 | 50 | 9 | 5 | 36 | 9–14 | — |
| S | Attack_1_STR | 115 | 39 | 15 | 61 | 39–54 | — |
| NS | Attack_2_STR | 104 | 34 | 15 | 55 | 34–41 front, 41–49 back | — |
| NNS | Attack_3_STR | 117 | 39 | 10 | 68 | 39–49 | — |
| NNNS | Attack_4_STR | 102 | 19 | 48 | 35 | 19–29, 58–67 | — |

Notes on the table:
- **Hit windows.** Each is the marked active span. NS has only one marked span, so the front/back split at frame 41 is a placeholder to tune against the blade.
- **Chain windows.** Each opens at the active start and closes 30 frames after the recovery start, capped at the move's end. These are placeholders to tune.
- **Every move** has a Cancel window over its whole length.
- **`Attack_4_STR`.** It is `Attack LR Sweep` renamed by the owner, so its frame data comes from `Attack LR Sweep.blend` (range 1–103). The length is confirmed after import.
- **N3 and N4.** `Attack_3` and `Attack_4` share marker positions, but the owner confirmed they are different animations.
- **NS turn.** NS has `endTurnDegrees` 180 and `endTurnFromFrame` 49, its recovery start.

Placeholder hit values. The player's pivot is at mid-body, so they follow the tuned `PlayerComboConfig` rather than the code defaults of the old asset type: normal moves copy Attack1 (box centre y −0.35, hitstop 4 frames), heavy ones Attack3 (y −0.5, hitstop 8 frames). Changed during apply, after the first values (y +1) were found to sit above the head:

| Move | Damage | Hitbox center / size | Lunge | Stun | Knockback | Hitstop |
|---|---|---|---|---|---|---|
| N1–N4 | 10 | (0, −0.35, 1.1) / (1.8, 1.5, 1.4) | 0.3 m / 6 f | 30 f | 0.4 m / 10 f | 4 f |
| S | 25 | (0, −0.5, 1.3) / (2.4, 1.2, 1.8) | 0.5 m / 9 f | 48 f | 1.5 m / 20 f | 8 f |
| NS | 15 + 15 | front (0, −0.35, 1.1), back (0, −0.35, −1.1) / (2.4, 1.5, 1.6) | 0.3 m / 6 f | 30 f | 0.4 m / 10 f | 4 f |
| NNS | 40 | (0, −0.5, 1.3) / (2.4, 1.2, 1.8) | 0.5 m / 9 f | 60 f | 2.5 m / 20 f | 8 f |
| NNNS | 20 + 20 | (0, −0.35, 1.1) / (2.4, 1.5, 1.6), both | 0.3 m / 6 f | 30 f | 2.0 m / 20 f, on both hits (knockback is per move, D6) | 4 f |

The dash attack, plunge, buffer and crossfades of `PlayerComboTreeConfig.asset` are copied from the tuned `PlayerComboConfig.asset`.

## Risks / Trade-offs

- **NNNS's active phase includes frames 30–57, between its two hits.** The phase debug view shows it as active, and anything keyed on the active phase treats it as such. Accepted: no window is open there.
- **The NS turn snap depends on the clip.** If a cancel lands after frame 49 but before the clip's final pose, the facing snaps while the body is mid-turn, and the next animation pops. Accepted for a cancel; checked in Play mode.
- **Two Hit windows mean two hit-window ids per move.** Only the hit scanner uses them. `SwingId` (the guard's counter bonus) stays one per attack, so a counter boosts both hits of NNNS.
- **Leftover test-set files.** `TestComboConfig.asset` stays until the owner agrees to delete it. `ComboTestSetTests.cs` was renamed to `ComboTreeStateMachineTests.cs` (with its .meta) and rewritten for the tree.

## Migration Plan

1. `test-combo-set` is archived (2026-12-16), so its requirements are in the main spec that this delta removes.
2. Land the code with the old `PlayerComboConfig` still assigned. All existing tests stay green, and the game plays as before.
3. Create `PlayerComboTreeConfig.asset` and the animator states, then assign the asset on the player.
4. Rollback is to assign `PlayerComboConfig` again.
