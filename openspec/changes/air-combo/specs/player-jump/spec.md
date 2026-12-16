## MODIFIED Requirements

### Requirement: Attack and dash presses are ignored while airborne
While the jump is Rising or Falling, Dash presses SHALL be ignored. They are not remembered and MUST NOT start anything on landing. An attack press in the air MUST NOT start a ground attack, then or on landing. Instead:
- with the combo tree, a normal press starts the air combo (see player-combat) when the jump has not used it yet, and otherwise starts a plunge;
- with the linear fallback combo, a normal press starts a plunge;
- a strong press starts a plunge with the combo tree, and is ignored with the fallback.

#### Scenario: Attack in the air
- **WHEN** the player, using the linear fallback combo, presses attack during Rising
- **THEN** a plunge starts, and no ground attack starts, then or on landing

#### Scenario: Dash in the air
- **WHEN** the player presses Dash during Falling
- **THEN** nothing starts, then or on landing

## ADDED Requirements

### Requirement: The plunge hangs, dives and slams
A plunge SHALL:
- hold the player in place vertically for the configured plunge hang;
- then move straight down at the configured plunge speed, without gravity, until the player is grounded;
- end on that first grounded update and start the combo's plunge slam in the same update. A stunned player lands without a slam.

During a plunge, attack, Dash and Jump presses MUST be ignored. Ground contact during the hang does not end the plunge.

#### Scenario: Plunge from the apex
- **WHEN** the plunge hang is 0.12 s, the plunge speed is 20 m/s, and the player presses attack at the apex of a jump, 1.2 m above the ground
- **THEN** the player stays at that height for 0.12 s, then reaches the ground about 0.06 s later, and the plunge slam starts in that update

#### Scenario: Presses during the dive
- **WHEN** the player presses attack and Dash during the dive
- **THEN** nothing else starts, and the slam still starts on landing

### Requirement: Air attacks hold the player's height
While an air attack runs (the AirAttack phase), the player SHALL move vertically at minus the configured air attack fall speed, 0 by default, without gravity. When the air combo ends without a plunge, by the move ending, a stun or a forced end, the jump SHALL return to Falling from that height. If the player is grounded during an air attack, the attack SHALL end and the jump SHALL land, through Landing as for any jump. Dash and Jump presses during an air attack MUST be ignored.

#### Scenario: Hanging during AirAttack1
- **WHEN** the fall speed is 0 and the player starts AirAttack1 1.0 m above the ground
- **THEN** the player is still 1.0 m above the ground when AirAttack1 ends, and then falls

#### Scenario: Landing during an air attack
- **WHEN** the fall speed is 3 m/s and the player starts AirAttack1 0.1 m above the ground
- **THEN** AirAttack1 ends when the player touches the ground, and the Landing phase starts

### Requirement: Air attack tuning comes from the mobility configuration
The air attack fall speed SHALL be read from the mobility configuration. A negative value MUST be rejected with the jump configuration's error.

#### Scenario: Invalid fall speed
- **WHEN** the air attack fall speed is −1
- **THEN** the mobility configuration is rejected and an error naming the field is logged
