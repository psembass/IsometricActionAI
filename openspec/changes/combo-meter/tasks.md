# Tasks

## 1. Hit count (plain C#)
- [x] 1.1 `HitstopHit.Apply` returns whether HP was removed; `HitScanner.Scan` returns the count (D1).
- [x] 1.2 `PlayerHitDetector.EnemiesDamaged` event.

## 2. Combo rules (plain C#)
- [x] 2.1 `ComboMeter`: AddHits, Break, Tick, Changed (D2).
- [x] 2.2 EditMode tests: one per scenario that runs without a scene.

## 3. View
- [x] 3.1 `ComboMeterView` (D4).
- [x] 3.2 Through MCP: a top-right TMP label with `ComboMeterView` on the HUD canvas of Dungeon and FortArena, console check after each. SampleScene (old test scene) left without it.

## 4. Verify and document
- [x] 4.1 EditMode tests green.
- [ ] 4.2 Play mode: hits count up, the label reads "Combo N" top-right, breaks on damage and after 3 s. Scripted check done in FortArena (hit event fired from code, stepped frames); the owner's check with real attacks and the look of the label is still open.
- [x] 4.3 `docs/ai-log.md`.
