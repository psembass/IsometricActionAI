# Design

## D1. Bindings
Only the `Keyboard&Mouse` bindings change, in `InputSystem_Actions.inputactions`:

| Action | Before | After |
|---|---|---|
| Attack | `<Mouse>/leftButton` | unchanged |
| StrongAttack | `<Mouse>/middleButton` | `<Mouse>/rightButton` |
| Guard | `<Mouse>/rightButton`, `<Keyboard>/q` | `<Mouse>/middleButton` |
| Dash | `<Keyboard>/leftShift` | unchanged |

Code resolves actions by name (`Player/StrongAttack`, `Player/Guard`), so no code changes for the bindings. The two mouse binding entries swap actions in place, so their ids stay stable; the Q entry is removed. The UI action map's `RightClick`/`MiddleClick` bindings are untouched.

## D2. Plain C# parsing
`MoveListInput.TryParse(string inputs, List<MoveButton> result, out string error)` (namespace `Game.UI`) turns each letter into a `MoveButton` (`Left`, `Middle`, `Right`). The letters are `L`, `M` and `R`, upper or lower case. An empty sequence, or any other character, fails with an error naming the character and its position. It is tested without a scene.

## D3. Config
`MoveListConfig` (ScriptableObject, `Assets/Data/UI/MoveListConfig.asset`) holds the three icon sprites and an ordered list of entries (`inputs`, `name`), with the six moves of the proposal as defaults. The list order is the on-screen order, top to bottom.

## D4. View
`MoveListView` (namespace `Game.UI`) sits on a RectTransform anchored to the bottom-right of the HUD canvas. It has serialized layout values (icon height, icon spacing, gap between icons and name, row spacing, font asset, font size, text colour). In `Start` it builds one row per entry, top to bottom:

- The root gets a `VerticalLayoutGroup` (rows stretched to the widest row, lower-right aligned) and a `ContentSizeFitter`.
- Each row is a `HorizontalLayoutGroup`: an icon column, then a `TMP_Text` name.
- The icon column has the width of the longest sequence, and its icons are right-aligned, so all names start at the same x.
- Each icon keeps its sprite's aspect ratio at the set height.

The list is built once and not updated afterwards. A missing config or icon logs one error naming the view and hides the list. An entry with invalid inputs logs one error naming the move and is skipped; the other rows are still shown.

## Defaults

| Value | Default |
|---|---|
| Icon height | 32 px (reference resolution of the HUD canvas) |
| Icon spacing | 2 px |
| Icons to name gap | 12 px |
| Row spacing | 6 px |
| Font | Grenze Gotisch SDF |
| Font size | 26 |
