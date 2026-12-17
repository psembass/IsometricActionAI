## ADDED Requirements

### Requirement: The HUD shows a moves list in the bottom-right corner
While the game runs, a list of moves SHALL be visible in the bottom-right corner of the HUD. Each row SHALL show the move's button sequence as mouse icons, followed by the move's name. The rows SHALL be, top to bottom: LLLL Swordplay, LLLR Vortex, LLR Severance, LR Backslash, R Rising Strike, M Block/Parry. The list MUST NOT change during play.

#### Scenario: Default list
- **WHEN** a run starts in a scene with the moves list
- **THEN** six rows are shown in the bottom-right, in the order above, and the first reads four left-mouse icons then "Swordplay"

#### Scenario: Static during play
- **WHEN** the player performs LLR
- **THEN** the list looks the same as before

### Requirement: Each letter is shown as its mouse icon
In a button sequence, `L` SHALL be shown as the left-mouse icon, `M` as the middle-mouse icon and `R` as the right-mouse icon, one icon per letter, in order. Lower-case letters SHALL mean the same as upper case.

#### Scenario: Mixed sequence
- **WHEN** a row's sequence is "LLR"
- **THEN** it shows left, left, right icons in that order

#### Scenario: Lower case
- **WHEN** a row's sequence is "lr"
- **THEN** it shows left, right icons

### Requirement: Names line up
The names of all rows SHALL start at the same horizontal position, and each row's icons SHALL end just before its name, so short sequences are right-aligned against their names. Icons SHALL keep their image's aspect ratio.

#### Scenario: Short and long sequences
- **WHEN** the list shows "LLLL Swordplay" and "R Rising Strike"
- **THEN** "Swordplay" and "Rising Strike" start at the same x, and the single R icon sits just left of "Rising Strike"

### Requirement: Moves and icons are data
The moves (sequence and name, in display order) and the three icons SHALL live in a ScriptableObject, so they change without code. Icon size, spacing, font and font size SHALL be tunable in the Inspector.

#### Scenario: Renaming a move
- **WHEN** the owner changes "Vortex" to another name in the config asset
- **THEN** the next run shows the new name

### Requirement: Bad moves-list data is reported, not crashed on
A sequence that is empty or holds any character other than L, M or R (in either case) SHALL log one error naming the move and the bad character, and that row SHALL be skipped while the others are shown. A missing config or a missing icon SHALL log one error naming the moves list and hide the list. Neither MUST log again each frame.

#### Scenario: Typo in a sequence
- **WHEN** a row's sequence is "LXR"
- **THEN** one error names the move and "X" at position 2, that row is not shown, and the other rows are

#### Scenario: Missing icon
- **WHEN** the middle-mouse icon is not assigned
- **THEN** one error is logged and the list is hidden

### Requirement: The parsing rules are independent of the UI
The rules that turn a sequence into icons SHALL be testable without a scene, a canvas or a running game.

#### Scenario: Parsing in an EditMode test
- **WHEN** an EditMode test parses "LLR" with no scene loaded
- **THEN** it gets left, left, right
