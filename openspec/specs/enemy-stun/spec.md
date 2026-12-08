# enemy-stun Specification

## Purpose

Defines how a player hit stuns an enemy: when a stun starts, how long it lasts (the attack's stun time scaled by the enemy type), what a stunned enemy does, how further hits extend a stun, how the enemy returns to its normal AI, and how long it waits before it swings again.

Scenarios below use these example values. The player's stun times: Attack1 0.5 s, Attack2 0.5 s, Attack3 0.8 s, the dash attack 0.7 s. Each enemy's stun scale: Orc Assassin 1.0, Orc Destroyer 0.5. Each enemy's post-stun delay: Orc Assassin 0.5 s, Orc Destroyer 0.3 s. The other orc values are those of enemy-ai and enemy-attack.

## Requirements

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

### Requirement: A stun cancels a running swing
When a stun starts while the enemy is in a swing's wind-up, hit window or recovery, that swing SHALL be cancelled in that frame: the hit window closes, the swing deals no damage afterwards, and no cooldown starts from the cancel. This holds even when the stun and the hit window opening fall in the same frame. Between swings, including during the cooldown, a stun SHALL start by the same rules.

#### Scenario: Stunned during the wind-up
- **WHEN** the player hits an Orc Assassin with Attack1 during its wind-up
- **THEN** the swing is cancelled, its hit window never opens and the player takes no damage from it

#### Scenario: Stunned in the frame the window opens
- **WHEN** the player's stunning hit and the enemy's hit window opening fall in the same frame
- **THEN** the enemy deals no damage from that swing

#### Scenario: Stunned during the recovery
- **WHEN** an orc is stunned during its recovery
- **THEN** the recovery stops, and its next swing can start once the stun has ended and its post-stun delay has passed

#### Scenario: Stunned during the cooldown
- **WHEN** an Orc Destroyer is hit during its cooldown
- **THEN** it is stunned for its scaled stun time

### Requirement: A stunned enemy stands still and does not attack
While stunned, an enemy SHALL not move, turn, follow a path or start a swing, and SHALL come to a stop in the frame the stun starts. It MUST NOT walk into or push the player while stunned. Movement and the stun's timer SHALL follow game time, so a stun does not run out while the time scale is 0.

#### Scenario: Stunned while chasing
- **WHEN** a chasing Orc Assassin is hit by Attack1
- **THEN** it stops in that frame and stays in place without turning for 0.5 s

#### Scenario: Player walks around a stunned enemy
- **WHEN** the player walks around a stunned orc inside its attack range
- **THEN** the orc does not turn toward the player and does not start a swing until the stun ends

#### Scenario: Paused while stunned
- **WHEN** the time scale is 0 halfway through an orc's stun
- **THEN** the stun keeps its remaining time until time runs again

### Requirement: A further hit during a stun extends it to the longer remaining time
A hit that stuns an enemy already stunned SHALL set its remaining stun time to the longer of its current remaining time and the new hit's scaled stun time. A stun SHALL never be shortened by a hit.

#### Scenario: Combo keeps the Assassin stunned
- **WHEN** Attack1 stuns an Orc Assassin and Attack2 hits it 0.4 s later
- **THEN** its stun ends 0.5 s after Attack2's hit

#### Scenario: A short hit does not cut a long stun
- **WHEN** an Orc Assassin is stunned by Attack3 and Attack1 hits it 0.1 s later
- **THEN** its stun still ends 0.8 s after Attack3's hit

### Requirement: The enemy resumes its AI when the stun ends
When an enemy's stun ends, it SHALL apply its normal AI rules in that frame from the current distance to the player: Attack inside its attack range, Chase inside its lose-aggro radius, otherwise Idle. A target that has died or gone away during the stun SHALL count as gone, as defined in enemy-ai. Death during a stun SHALL end the stun and enter Dead at once.

#### Scenario: Player still in range
- **WHEN** an Orc Assassin's stun ends with the player 1.2 m in front of it
- **THEN** it is in Attack in that frame and starts a swing once its post-stun delay has passed and it faces the player

#### Scenario: Player has stepped away
- **WHEN** an Orc Destroyer's stun ends with the player 5 m away
- **THEN** it switches to Chase in that frame

#### Scenario: Killed while stunned
- **WHEN** a stunned orc takes a lethal hit
- **THEN** it enters Dead in that frame and plays its death animation

### Requirement: An orc waits a post-stun delay before it swings again
After a stun ends, the enemy SHALL NOT start a swing until its configured post-stun delay has passed, counted from the end of the stun. A swing cooldown that is already running and has more time left MUST NOT be shortened. The enemy's AI SHALL run as normal during the delay, so it can turn and chase, but it starts no swing.

#### Scenario: The Assassin waits before swinging
- **WHEN** an Orc Assassin's stun ends with the player 1.2 m in front of it
- **THEN** it turns toward the player and starts no swing for 0.5 s, and its swing starts after that

#### Scenario: The player can finish a combo
- **WHEN** the player lands Attack1, Attack2 and Attack3 on an Orc Assassin, each hit 0.4 s to 0.6 s after the previous one
- **THEN** the Assassin stays stunned between the hits and starts no swing until 0.5 s after the last stun ends

#### Scenario: A longer cooldown carries on
- **WHEN** an Orc Destroyer has 0.8 s of swing cooldown left when its stun ends
- **THEN** its cooldown is still 0.8 s, not shortened to its 0.3 s delay

#### Scenario: Zero delay
- **WHEN** a designer sets an enemy's post-stun delay to 0
- **THEN** that enemy may start a swing in the frame its stun ends

#### Scenario: Hit again during the delay
- **WHEN** the player hits an Orc Assassin 0.2 s after its stun ended
- **THEN** it is stunned again, and its 0.5 s delay starts again when that stun ends

### Requirement: Each enemy type has its own stun tuning
Each enemy type SHALL take its stun scale and its post-stun delay from its own designer-editable configuration. A negative or non-number scale or delay MUST be reported as an error naming the field and enemy, and SHALL be used as 0. A missing configuration MUST be reported as an error naming the enemy, which SHALL then never be stunned. Changing the configuration SHALL need no code change.

#### Scenario: Retune in the asset
- **WHEN** a designer sets the Destroyer's stun scale to 1.0
- **THEN** Attack3 stuns the Destroyer for 0.8 s, and the Assassin is unchanged

#### Scenario: Negative delay
- **WHEN** an orc's post-stun delay is set to -0.5 s
- **THEN** an error naming the delay field and the orc is logged, and that orc may swing at once after a stun

#### Scenario: Missing configuration
- **WHEN** an orc has no stun configuration and Play mode starts
- **THEN** one error naming the orc is logged, and hits damage it but never stun it
