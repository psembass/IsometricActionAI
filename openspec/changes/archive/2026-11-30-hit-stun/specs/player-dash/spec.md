## MODIFIED Requirements

### Requirement: A dash press starts a dash in the same update
When the player is alive, grounded, not stunned, not dashing and not on cooldown, a Dash press SHALL start a dash in the same update. A Dash press while the player is stunned, as defined in player-stun, SHALL be ignored and not remembered. Each press counts once, and holding the button MUST NOT start further dashes.

#### Scenario: Dash from idle
- **WHEN** the player stands idle and presses Dash
- **THEN** a dash starts in that update

#### Scenario: Holding does not repeat
- **WHEN** the player presses Dash and holds it for 3 s
- **THEN** exactly one dash plays

#### Scenario: Dash during a stun
- **WHEN** the player is stunned on the ground, the dash is off cooldown, and the player presses Dash
- **THEN** no dash starts, and none starts when the stun ends
