# combat-timing-rules Specification

## Purpose

Defines the designer-facing timing rules that every move in the project must satisfy, together with the tuning values they use. These rules are checked by automated EditMode tests against the real configuration assets, so a retune that breaks one is caught before Play mode.

## Requirements

### Requirement: Timing rule values live in one configuration asset
The values used by the timing rules SHALL be read from a designer-editable timing-rules configuration: the player's reaction time in frames (default 18) and a safety margin in frames (default 4). Neither value MUST be hard-coded in a rule, and negative values MUST be rejected by name.

#### Scenario: Stricter reaction time
- **WHEN** a designer raises the reaction time to 26 frames and runs the EditMode tests
- **THEN** the enemy-telegraph rule is checked against 26 frames

#### Scenario: Negative margin
- **WHEN** the margin is set to -1
- **THEN** a test fails naming the margin field

### Requirement: Every enemy attack can be dodged on reaction
Every enemy attack's startup SHALL be at least the reaction time, plus the player's dodge startup, plus the margin. The dodge startup is the frames from the dodge press until the dodge's invulnerability starts, read from the dash configuration and rounded up to whole frames. A breach MUST fail an EditMode test that names the enemy and both sides.

#### Scenario: Current orcs pass
- **WHEN** the tests run with the migrated Orc Assassin (29-frame startup), Orc Destroyer (48-frame startup), an 18-frame reaction, a 0-frame dodge startup and a 4-frame margin
- **THEN** the rule passes for both orcs

#### Scenario: Too-fast telegraph is caught
- **WHEN** a designer shortens the Assassin's startup to 20 frames and runs the EditMode tests
- **THEN** a test fails naming the Orc Assassin, its 20-frame startup and the required 22 frames

#### Scenario: Slower dodge raises the bar
- **WHEN** the dash's invulnerability start is changed to 0.1 s (6 frames)
- **THEN** the rule requires every enemy startup to be at least 28 frames

### Requirement: Every move asset passes move validation
Every move configured in the project's player combo and enemy attack assets SHALL pass the move-timing validation rules. Any failure MUST fail an EditMode test that names the asset, the move and the field.

#### Scenario: Broken asset caught
- **WHEN** a designer sets Attack2's Hit window to end after its active phase and runs the EditMode tests
- **THEN** a test fails naming PlayerComboConfig, Attack2 and its Hit window end

### Requirement: Every enemy move telegraphs for at least the minimum time
Every enemy attack's startup SHALL be at least the minimum telegraph of 15 frames, checked by an EditMode test over the real assets that names the enemy on failure.

#### Scenario: Minimum telegraph
- **WHEN** the tests run on the migrated orc assets
- **THEN** both orcs' startups are at least 15 frames
