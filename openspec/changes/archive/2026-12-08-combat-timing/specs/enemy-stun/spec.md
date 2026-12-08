# Spec Delta

## MODIFIED Requirements

### Requirement: A non-lethal player hit that removes HP stuns the enemy
When a hit removes HP from an enemy and leaves it alive, the enemy SHALL become stunned in that frame, for the hit's stun time multiplied by the enemy's stun scale, unless one of the enemy's running swing's Armor windows is open (see move-timing). A stun of 0 s (zero stun time or zero scale) SHALL not stun. A hit that removes no HP, such as damage to a dead or invulnerable enemy, MUST NOT stun. A lethal hit MUST NOT stun: the enemy dies as before.

#### Scenario: Attack1 stuns an Assassin
- **WHEN** Attack1 hits an Orc Assassin at 60 HP
- **THEN** the Assassin is stunned for 0.5 s from that frame

#### Scenario: The Destroyer takes a shorter stun
- **WHEN** Attack3 hits an Orc Destroyer
- **THEN** the Destroyer is stunned for 0.4 s (0.8 s × 0.5)

#### Scenario: Zero scale is never stunned
- **WHEN** a designer sets an enemy's stun scale to 0 and the player hits it
- **THEN** it takes damage, flashes and shakes, and is not stunned

#### Scenario: Lethal hit
- **WHEN** a hit kills an Orc Assassin
- **THEN** it enters Dead and plays its death animation, and is not stunned

#### Scenario: Hit during an Armor window
- **WHEN** an orc's swing has an Armor window open and a non-lethal Attack1 hits it
- **THEN** the orc takes damage, flashes and shakes, and is not stunned
