# Tasks

## 1. Bindings
- [x] 1.1 `InputSystem_Actions.inputactions`: StrongAttack and Guard swap mouse buttons, Q binding removed, as in D1.

## 2. Parsing (plain C#)
- [x] 2.1 `MoveButton`, `MoveListInput.TryParse` (D2).
- [x] 2.2 EditMode tests: one per parsing scenario.

## 3. Data and view
- [x] 3.1 `MoveListConfig` with the six default moves (D3).
- [x] 3.2 `MoveListView` (D4).
- [x] 3.3 Through MCP: icons imported as sprites; `Assets/Data/UI/MoveListConfig.asset` with the icons assigned.
- [x] 3.4 Through MCP: a bottom-right `MoveList` with `MoveListView` on the HUD canvas of Dungeon and FortArena, console check after each.

## 4. Verify and document
- [x] 4.1 EditMode tests green.
- [ ] 4.2 Play mode: right click is S, middle click guards and parries, Q and right click no longer guard, the list reads correctly in the bottom-right. Scripted check done (rows built, names aligned, no errors in FortArena and Dungeon); the owner's check of the bindings and the look in the Game view is still open.
- [x] 4.3 `docs/assets.md` (mouse icons), `docs/ai-log.md`.
