# Spec Delta

## MODIFIED Requirements

### Requirement: A non-lethal enemy hit that removes HP stuns the player
When an enemy hit removes HP from the player and leaves it alive, the player SHALL become stunned in that frame for that swing's stun time, unless the player is already stunned or stun-immune, or one of the player's current move's Armor windows is open (see move-timing). A swing with a stun time of 0 SHALL not stun. A hit that removes no HP, for example during a dash's invulnerability window, MUST NOT stun. A lethal hit MUST NOT stun: the player dies as defined in player-death.

#### Scenario: Assassin hit stuns
- **WHEN** an Orc Assassin's swing hits the player at 100 HP
- **THEN** the player takes 8 damage and is stunned for 0.3 s from that frame

#### Scenario: Hit during the dash's invulnerability
- **WHEN** an orc's swing reaches the player 0.1 s into a dash
- **THEN** the player loses no HP and is not stunned

#### Scenario: Lethal hit
- **WHEN** an orc's hit brings the player to 0 HP
- **THEN** the player dies and is not stunned

#### Scenario: Hit during an Armor window
- **WHEN** a designer gives Attack3 an Armor window over its active phase and an orc's swing hits the player during it
- **THEN** the player takes the damage, is not stunned, and Attack3 continues
