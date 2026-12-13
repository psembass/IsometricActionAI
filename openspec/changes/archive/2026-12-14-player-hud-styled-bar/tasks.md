# Tasks

## 1. Art assets

- [x] 1.1 Copy `docs/art/Lifebar_empty.png` to `Assets/Art/UI/HUD/Lifebar_empty.png` and import it as a Sprite (Single, no mipmaps, Clamp, Bilinear); verify with rql that `textureType` is Sprite
- [x] 1.2 Generate `Assets/Art/UI/HUD/Lifebar_fill.png` from `docs/art/Lifebar_full.png` (aligned to the empty image, red-only mask, same 1344×275 canvas) and import it with the same settings; verify by viewing a composite at 75% and at both ends at 100% with no seam and no red outside the slot
- [x] 1.3 Add both PNGs (and the source PNGs' origin) to `docs/assets.md`; verify the entries list path, source, license and tool

## 2. Display rules and view

- [x] 2.1 Remove `Label` from `HealthBarModel`; drop the label assertions from `HealthBarModelTests`, keeping every fill, empty and change test; verify the project compiles with no console errors
- [x] 2.2 Change `HealthBarView`:
  - `fill` becomes an `Image`
  - drop the TMP label
  - set `fillAmount` from the model fill remapped through serialized `slotStart` / `slotEnd` (defaults 0.135 / 0.854)

  Verify it compiles and has no `Update`, `Find*` or `GetComponent` calls.

## 3. Scene

- [x] 3.1 Through MCP:
  - set `HUD/HealthBar` to 440×90 with `Lifebar_empty`
  - stretch `Fill` with `Lifebar_fill`, Filled/Horizontal/Left
  - wire `fill`
  - set `Label` inactive

  Verify by checking the console for errors after the change.
- [x] 3.2 Run all EditMode tests; verify they all pass
- [x] 3.3 Play `FortArena` and take hits; verify that:
  - the bar starts full
  - the red shrinks from the right on each hit
  - no numbers are shown
  - the slot is empty at death

  (owner check in the editor)

## Workflow follow-up

- Append the AI log entry.
- Archive the change after the owner confirms the play check.
