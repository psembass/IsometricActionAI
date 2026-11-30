## MODIFIED Requirements

### Requirement: Each orc's swing is tuned by its own configuration
Each enemy type SHALL take its damage, wind-up time, hit-window time, recovery time, cooldown time, hitbox centre and size, start-facing tolerance and stun on the player from its own designer-editable configuration. Orc Assassin's wind-up, recovery and cooldown MUST be shorter than Orc Destroyer's, and Orc Assassin's damage and stun on the player MUST be lower than Orc Destroyer's. Changing the configuration SHALL need no code change.

#### Scenario: Assassin is quicker and lighter
- **WHEN** both orcs swing at the same player from their own attack range
- **THEN** the Assassin's hit lands sooner, removes less HP and stuns the player for less time than the Destroyer's

#### Scenario: Retune in the asset
- **WHEN** a designer sets the Destroyer's damage to 40
- **THEN** the Destroyer's next hit removes 40 HP, and the Assassin is unchanged

#### Scenario: Retune the stun
- **WHEN** a designer sets the Assassin's stun on the player to 0
- **THEN** the Assassin's hits deal damage and never stun the player, and the Destroyer is unchanged

### Requirement: Swing tuning is validated
A negative or non-number time, damage or stun on the player MUST be reported as an error naming the field and enemy, and that field SHALL be used as 0. A wind-up shorter than the minimum telegraph time, a hit window of 0 or less, or a damage below 1 MUST also be reported as an error naming the field; the field SHALL be raised to the minimum telegraph time, to the smallest positive hit window, or to 1. A hitbox size that is not greater than zero on every axis MUST be reported as an error naming the field, and the enemy SHALL not swing. A missing configuration MUST be reported as an error naming the enemy, which SHALL then never swing.

The minimum telegraph time is 0.25 s.

#### Scenario: Wind-up too short to read
- **WHEN** an orc's wind-up is set to 0.1 s
- **THEN** an error naming the wind-up field is logged and the wind-up is 0.25 s

#### Scenario: Negative stun on the player
- **WHEN** an orc's stun on the player is set to -0.5 s
- **THEN** an error naming the stun field and the orc is logged, and its hits do not stun the player

#### Scenario: Missing configuration
- **WHEN** an orc has no attack configuration and Play mode starts
- **THEN** one error naming the orc is logged, the orc still chases and faces the player, and it never deals damage

### Requirement: A swing is committed once it starts
Once the wind-up has started, the enemy SHALL keep its facing and position until the swing ends, and the swing MUST NOT be cancelled because the player moved or left the attack range. The hitbox keeps the facing the enemy had when the swing started, so a player who has left the hitbox by the time the hit window opens takes no damage. The AI SHALL not switch from Attack to Chase while a swing runs; it SHALL apply its normal rules again as soon as the swing ends. Only a stun, as defined in enemy-stun, or the enemy's death cancels a running swing.

#### Scenario: Player steps out during the wind-up
- **WHEN** the player is in an Orc Destroyer's attack range when its wind-up starts and walks to 3 m before the hit window opens
- **THEN** the Destroyer finishes the whole swing without moving, the player takes no damage, and the Destroyer then switches to Chase

#### Scenario: Player steps aside
- **WHEN** the player moves 1.5 m sideways during an Assassin's wind-up and stays out of the box
- **THEN** the player takes no damage, and the Assassin does not turn toward the player until the swing ends

#### Scenario: Player stays
- **WHEN** the player stays where the swing was aimed
- **THEN** the player takes damage when the hit window opens

### Requirement: A swing cannot be interrupted by the player's hits
Damage taken by the enemy MUST NOT cancel, delay or shorten its swing, except through a stun as defined in enemy-stun. A non-lethal hit that does not stun, for example on an enemy whose stun scale is 0, SHALL leave all four phases running on their own timeline. Only a stun or the enemy's death cancels a swing.

#### Scenario: Hit during the wind-up
- **WHEN** a designer sets the Destroyer's stun scale to 0 and the player hits it with a non-lethal attack during its wind-up
- **THEN** the Destroyer finishes its wind-up on time and its hit window opens at the same time as without the hit

#### Scenario: Three-hit combo on a swinging enemy
- **WHEN** a designer sets the Destroyer's stun scale to 0 and the player lands a full three-attack combo on it during one swing, without killing it
- **THEN** the swing is not cut short and the Destroyer's hit window still opens and closes on schedule

#### Scenario: A stunning hit cancels the swing
- **WHEN** the player hits an Orc Assassin with Attack1 during its wind-up
- **THEN** the swing is cancelled and the Assassin is stunned, as defined in enemy-stun
