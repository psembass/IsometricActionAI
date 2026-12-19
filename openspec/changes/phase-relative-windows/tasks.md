# Tasks

## 1. Phase points (plain C#)
- [x] 1.1 `MovePoint` (phase + `at`), with resolution as in D1 and `AtFrame`. `MoveWindow` gets `start`/`end` points (legacy frame fields kept, hidden), plus the `Phase`/`Between` factories.
- [x] 1.2 `MoveTimeline.WindowFrames`; `IsWindowOpen` and `TryGetFirstWindow` resolve through it. `MoveValidator` follows D4.
- [x] 1.3 Consumers: `ComboTimings` (hit windows, chain count), the `AttackStepConfig` seconds properties, `EnemyAttackSettings.Sanitize` (remove `InsertFrames`, D7).
- [x] 1.4 `AttackStepConfig`: `lungeEnd` and `endTurnFrom` points (legacy fields kept, hidden); validation in `ComboTimings` (D3).
- [x] 1.5 Defaults in `ComboConfig`, `ComboTreeConfig` and `EnemyAttackConfig` use points (D5).
- [x] 1.6 EditMode tests: resolution, rounding, boundaries, zero-length phase, `AtFrame` round trip, validation errors, and the "Windows follow phase length changes" and lunge/turn scenarios. Existing tests move to the factories and keep their frame expectations.

## 2. Migration (through MCP)
- [x] 2.1 Record every move asset's resolved frames (windows, lunge, end turn) before migrating.
- [x] 2.2 Fill the points from the legacy frames in the six assets, check each frame is identical, and save (D8). Console check.
- [x] 2.3 Remove the legacy fields, recompile, and compare the frames with 2.1 again. Console check.

## 3. Inspector (editor only)
- [x] 3.1 `MovePoint` drawer: phase popup, 0–1 slider, resolved frame. `MoveWindow` drawer: type, start, end, resolved frames (D9). Both drawers live in `Editor/MovePointDrawer.cs`.

## 4. Verify
- [x] 4.1 Full EditMode suite passes.
- [ ] 4.2 Play mode: the combo tree, air combo and an orc swing give the same hits as before. (Not run in Play mode yet: every resolved frame of the six assets was checked identical to before the migration, and all five configs validate.)
- [ ] 4.3 Owner check: change N1's startup in the Inspector; no validation error, and the Hit and Chain windows follow.
- [x] 4.4 `docs/ai-log.md` entry.
