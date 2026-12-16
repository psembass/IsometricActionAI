# Design

## Context

`MoveData` stores the startup, active and recovery frames, plus a list of `MoveWindow { type, startFrame, endFrame }`. `AttackStepConfig` adds `lungeFrames` and `endTurnFromFrame`. All of these frame values are absolute, counted from the move's start.

`MoveAnimationMap` plays each phase's span of the clip in that phase's length, so phase lengths are also the animation speed control. The data analysis in the proposal shows that every shipped window edge sits on a phase boundary or at a fixed place inside one phase.

## Goals / Non-Goals

**Goals:**
- Changing one phase length never invalidates a move.
- Each window edge stays on the same animation pose when a phase changes length.
- Run-time behaviour and the resolved frames of the shipped moves stay identical.

**Non-goals:**
- A speed multiplier.
- Retiming the clip markers. They are in clip frames and already independent of the phase lengths.
- Changing stun, knockback or hitstop.

## Decisions

### D1. A phase point is a phase plus a 0–1 position
```
[Serializable] struct MovePoint { MovePhase phase; [Range(0,1)] float at; }
```
- **Resolution:** the frame is `phaseStart + floor(at × phaseLength + 0.5)`, where `phaseStart` is 0, `startup` or `startup + active`.
- **Boundaries:** the end of startup and the start of active resolve to the same frame. The same holds for the end of active and the start of recovery.
- **Zero-length phase:** a point in a phase of 0 frames resolves to that phase's start.
- **Out of range:** `at` outside [0, 1] or not a number is a validation error. It is never clamped silently.
- **Rejected alternative: per-phase frame offsets.** An offset breaks again when its own phase gets shorter.
- **Rejected alternative: fixed rules with no data,** such as "Hit is always the active phase". This cannot express NS's split active phase, NNNS's two hits inside one active phase, or the fallback config's Hit window, which covers only part of the active phase.

### D2. `MoveWindow` holds two points; frames are derived
- `MoveWindow` becomes `{ type, MovePoint start, MovePoint end }`.
- `MoveTimeline.WindowFrames(move, window)` returns `(startFrame, endFrame)`. Every consumer goes through it, or through `TryGetFirstWindow`, which now returns a resolved `(type, startFrame, endFrame)`. The consumers are `MoveTimeline.IsWindowOpen`, `ComboTimings.SortedHitWindows`, `AttackStepConfig`'s seconds properties and the validator.
- Frames are resolved on each query, without caching. A move has at most a handful of windows, and resolving allocates nothing.
- **Factories** for code and tests:
  - `MoveWindow.Phase(type, phase)` gives the whole phase.
  - `MoveWindow.Between(type, MovePoint, MovePoint)` gives any span.
  - `MovePoint.AtFrame(move, frame)` gives the point for an absolute frame under the move's current lengths. A start frame on a boundary is put at position 0 of the later phase. An end frame on a boundary is put at position 1 of the earlier phase, so a Hit window reads Active 0 → Active 1, and the move's last frame is Recovery 1.

### D3. Lunge and end turn
- **Lunge:** `AttackStepConfig.lungeFrames` becomes `MovePoint lungeEnd`. The lunge spreads from frame 0 to the resolved `lungeEnd`. It must lie in startup or active, or at position 0 of recovery. A lunge distance above 0 needs a resolved length above 0.
- **End turn:** `endTurnFromFrame` becomes `MovePoint endTurnFrom`.
- **Behaviour:** `LungeSeconds` and `EndTurnFromSeconds` keep their meaning, so `ComboStateMachine` and the movement code do not change.

### D4. Validation
`MoveValidator` checks, in order:
1. the phase rules, as today;
2. each point's `at` is a finite number in [0, 1];
3. the existing window rules on the resolved frames: start ≤ end; Hit windows inside the active phase; the first Hit window starts on the first active frame.

"Ends past the move" can no longer happen, because no point resolves past the move's last frame. The errors still name the move and the field, for example `N1.windows[2] (Chain) end.at must be between 0 and 1 (was 1.2).`

### D5. Defaults
`ComboConfig` and `ComboTreeConfig` build their default moves with:
- Hit = `Phase(Hit, Active)`, or split points for NS and NNNS;
- Cancel = Startup 0 → Recovery 1;
- Chain = Active 0 → a recovery point.

A new `MoveData` starts with no windows, as today.

### D6. Chain end is a recovery position, not "N frames after active"
- The Chain window closes at a fixed position in the recovery, so it stays on the same pose of the animation. If the recovery gets faster, the chain closes sooner in absolute time.
- **Shipped values:** N1 closes at 30 of 47 recovery frames (`at` ≈ 0.638). N2 closes at 30 of 40 (0.75). N3 closes at 30 of 36 (0.833).
- **Rejected alternative: frames after the active end.** It mixes two kinds of unit within one window, and it can again point past the move.

### D7. Enemy swing sanitizing
`EnemyAttackSettings.Sanitize` raises the startup or active length and does nothing else: the windows follow it (D2). `InsertFrames` is removed.

The shipped orc swings only have Hit = active, so their behaviour is identical. A hypothetical window inside a raised wind-up now stretches proportionally instead of keeping its frames. The enemy-attack delta states this.

### D8. Migration (through MCP, one time)
1. Code step 1:
   - `MoveWindow` keeps its old `startFrame` and `endFrame` as hidden legacy fields, next to the new points.
   - `AttackStepConfig` keeps `lungeFrames` and `endTurnFromFrame` hidden, next to the new points.
   - New code reads only the points.
2. A `script-execute` run over the six move assets:
   - fill every point with `MovePoint.AtFrame` from the legacy frames;
   - check that each resolved frame equals its legacy frame;
   - save.
   - Any mismatch stops the step, and the assets are left unchanged.
3. Code step 2: remove the legacy fields.
4. Re-run the equality check against the frames recorded in step 2, then run the full EditMode suite.

`AtFrame` stores `at` as `(frame − phaseStart) / phaseLength`. With the D1 rounding this resolves exactly for any phase up to thousands of frames, and step 2 checks it.

### D9. Inspector
A `MovePoint` property drawer in `Game.Editor` draws, on one line, a phase popup, a 0–1 slider, and the resolved frame as greyed text. It reads the sibling phase lengths of the parent `MoveData` through the serialized property path. A `MoveWindow` drawer shows `type | start | end` and the resolved `frames a–b`. This is editor-only, with no run-time cost.

## Risks / Trade-offs

- **Fractions are less exact to type than frames.** The drawer shows the resolved frame next to each slider, so the owner can read the exact result.
- **Tests that state frames** build windows through `MovePoint.AtFrame` or the factories. The behaviour assertions keep their frame values, which proves the resolution matches.
- **Two open changes touch `player-combat`.** This change's MODIFIED "Invalid configuration is rejected" is written from `branching-combo`'s version. Archiving order: `branching-combo`, then `air-combo`, then this change.
