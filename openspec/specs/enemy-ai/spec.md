# enemy-ai Specification

## Purpose

Defines how an enemy decides what to do about the player (Idle, Chase, Attack, Dead), how it moves and turns toward the player, how it finds its target, how each enemy type is tuned, and which animation it shows in each state. Dealing damage is defined in enemy-attack.

Scenarios below use these example values. Orc Assassin: move speed 4.5 m/s, acceleration 40 m/s², turn speed 540°/s, aggro radius 8 m, lose-aggro radius 12 m, attack range 1.6 m. Orc Destroyer: move speed 3.0 m/s, acceleration 25 m/s², turn speed 300°/s, aggro radius 7 m, lose-aggro radius 11 m, attack range 2.0 m. Both: attack exit margin 0.3 m. The player's top speed is 6 m/s. All distances are horizontal (heights are ignored), measured between the enemy's and the player's ground positions. Enemies move over the scene's baked navigation area.

## Requirements

### Requirement: An enemy is always in exactly one AI state
Each enemy SHALL be in exactly one of the states Idle, Chase, Attack, Stunned and Dead at any time, and SHALL start in Idle. The state SHALL be re-evaluated every frame from the current distance to the player, except in Stunned, which lasts until its stun ends as defined in enemy-stun, and in Dead, which is final.

#### Scenario: Starts idle
- **WHEN** Play mode starts with an Orc Assassin 20 m from the player
- **THEN** the orc is in Idle and does not move

#### Scenario: Stunned holds its state
- **WHEN** an Orc Assassin in Attack is stunned and the player steps 3 m away during the stun
- **THEN** the orc stays in Stunned until the stun ends, and then switches to Chase

### Requirement: An idle enemy notices the player inside its aggro radius
An enemy in Idle SHALL switch to Chase in the first frame the player is at or inside its aggro radius. If the player is already at or inside its attack range in that frame, it SHALL switch straight to Attack. Outside the aggro radius it SHALL stay in Idle.

#### Scenario: Player walks into the aggro radius
- **WHEN** the player walks toward an idle Orc Assassin and reaches 8 m from it
- **THEN** the orc switches to Chase in that frame

#### Scenario: Just outside the aggro radius
- **WHEN** the player stands 8.1 m from an idle Orc Assassin
- **THEN** the orc stays in Idle

#### Scenario: Player appears inside attack range
- **WHEN** the player is 1.0 m from an idle Orc Assassin
- **THEN** the orc switches to Attack without passing through Chase

### Requirement: A chasing enemy moves toward the player
An enemy in Chase SHALL move toward the player over the navigation area, speeding up at its acceleration to its move speed, and SHALL turn toward its direction of travel at no more than its turn speed. Movement and turning SHALL follow game time, so nothing moves or turns while the time scale is 0.

#### Scenario: Chase speed
- **WHEN** an Orc Assassin starts chasing a player standing still 7 m away with nothing in between
- **THEN** it reaches 4.5 m/s within 0.2 s, and over the next 0.5 s it covers 2.25 m toward the player, within 5 percent

#### Scenario: Limited turn rate
- **WHEN** an Orc Destroyer facing away from the player starts chasing
- **THEN** it takes about 0.6 s to turn fully around (180° at 300°/s), and does not snap

#### Scenario: Paused
- **WHEN** the time scale is 0 while an orc is chasing
- **THEN** it neither moves nor turns until time runs again

### Requirement: A chasing enemy stops at its attack range
An enemy in Chase SHALL switch to Attack in the first frame the player is at or inside its attack range, and SHALL then stop. It SHALL come to rest no more than 0.1 m inside its attack range and MUST NOT walk into the player.

#### Scenario: Stops in range
- **WHEN** an Orc Destroyer chases a player standing still
- **THEN** it stops between 1.9 m and 2.0 m from the player and switches to Attack

#### Scenario: Never into the player
- **WHEN** the player walks straight at a chasing Orc Assassin
- **THEN** the orc switches to Attack and stops, and its body does not overlap the player's

### Requirement: Attack stands, faces the player and swings
An enemy in Attack SHALL stay in place and turn to face the player at no more than its turn speed, and SHALL swing at the player as defined in enemy-attack. While a swing runs (wind-up, hit window or recovery), it SHALL not turn or move, so the swing keeps the facing it started with. Outside a swing, including the cooldown, it SHALL keep turning to face the player. Dealing damage, the hitbox and the attack animation belong to enemy-attack.

#### Scenario: Faces a circling player
- **WHEN** the player walks in a circle at 1.5 m around an Orc Assassin in Attack that is between swings
- **THEN** the orc stays in place and keeps turning to face the player

#### Scenario: Does not track during a swing
- **WHEN** the player walks around an Orc Destroyer during its wind-up
- **THEN** the Destroyer does not turn until the swing has ended

#### Scenario: No damage
- **WHEN** the player stands next to an orc in Attack for 10 s
- **THEN** the player's HP drops only through the orc's swings, in the amounts the orc's attack configuration gives

### Requirement: An attacking enemy resumes the chase when the player steps away
An enemy in Attack SHALL switch back to Chase when the player is farther than its attack range plus its attack exit margin, and no swing is running. Between the attack range and that distance it SHALL stay in Attack, so a player standing at the edge does not make it flicker between states. A swing that is running is never cut short by this rule: the switch is evaluated again in the first frame after the swing ends.

#### Scenario: Player backs off
- **WHEN** an Orc Assassin is in Attack between swings and the player moves to 2.0 m from it
- **THEN** it switches to Chase and closes in to 1.6 m again

#### Scenario: Inside the margin
- **WHEN** an Orc Assassin is in Attack and the player stands 1.8 m from it
- **THEN** it stays in Attack and does not move

#### Scenario: Player backs off during a swing
- **WHEN** the player moves to 2.0 m from an Orc Assassin during its wind-up
- **THEN** the Assassin stays in Attack and finishes the swing, and switches to Chase in the first frame after the swing's recovery ends

### Requirement: An enemy loses interest beyond its lose-aggro radius
An enemy in Chase or Attack SHALL switch to Idle when the player is farther than its lose-aggro radius, and SHALL then stop moving. The lose-aggro radius MUST be at least the aggro radius, so the enemy does not flicker at the edge. An idle enemy SHALL notice the player again by the normal aggro rule.

#### Scenario: Player outruns the enemy
- **WHEN** the player runs straight away from a chasing Orc Destroyer until they are 11.1 m apart
- **THEN** the orc switches to Idle and stops where it is

#### Scenario: Between the two radii
- **WHEN** the player stands 10 m from a chasing Orc Destroyer
- **THEN** the orc keeps chasing

#### Scenario: Noticed again
- **WHEN** an Orc Destroyer has lost interest and the player walks back to 7 m from it
- **THEN** it switches to Chase again

### Requirement: An enemy that dies enters Dead and stops acting
When an enemy's health dies, its AI SHALL switch to Dead in the same frame, from any state. Dead SHALL be final: the enemy MUST NOT move, turn, follow a path or change state again, so the death sink and removal run unchanged.

#### Scenario: Killed while chasing
- **WHEN** an Orc Assassin takes a lethal hit while chasing
- **THEN** it stops moving and turning in that frame, plays its death animation, and sinks and is removed on the enemy-death schedule

#### Scenario: Dead ignores the player
- **WHEN** the player walks around a dying orc's body, inside its aggro radius
- **THEN** the body does not turn, move or play its run animation

### Requirement: A chasing enemy walks around obstacles and other enemies
A chasing enemy SHALL follow a path over the navigation area, so it walks around any obstacle that the area excludes and never through it. Chasing enemies SHALL steer around each other and MUST NOT end up standing inside each other. If no path reaches the player, the enemy SHALL move to the closest reachable point and stay in Chase.

#### Scenario: Obstacle in the way
- **WHEN** an obstacle that the navigation area excludes stands between a chasing orc and the player
- **THEN** the orc walks around it and reaches its attack range

#### Scenario: Two orcs chase
- **WHEN** both orcs chase the player from the same side
- **THEN** they steer around each other, and when both have stopped their bodies do not overlap

#### Scenario: Player out of reach
- **WHEN** the player stands where the navigation area does not reach, inside an orc's aggro radius
- **THEN** the orc walks to the nearest point it can reach and waits there in Chase, with no error logged

### Requirement: An enemy off the navigation area stays idle
An enemy that is not on a navigation area when Play mode starts, for example because none has been baked, SHALL stay in Idle and log one error naming it. It MUST NOT log further errors each frame.

#### Scenario: Nothing baked
- **WHEN** Play mode starts in a scene with no baked navigation area
- **THEN** each orc logs one error naming it, stays in Idle, and can still be hit and killed

### Requirement: Enemies find the player without searching the scene
An enemy SHALL get its target from a marker on the player that makes itself known when it is enabled, without a scene search. With no target marked, the enemy SHALL stay in Idle and log one warning naming it. When the target goes away, an enemy in Chase or Attack SHALL switch to Idle. A target whose health is dead SHALL count as gone: an enemy in Chase or Attack SHALL switch to Idle in the next frame at the latest, and an idle enemy SHALL not notice it. A running swing is cancelled as defined in enemy-attack.

#### Scenario: Player has the marker
- **WHEN** Play mode starts with the marker on the player
- **THEN** both orcs use the player as their target and no warning is logged

#### Scenario: No player
- **WHEN** Play mode starts with the marker turned off
- **THEN** each orc stays in Idle and one warning naming that orc is logged, not one per frame

#### Scenario: Player dies
- **WHEN** the player's health dies while an orc chases or attacks
- **THEN** the orc goes to Idle in the next frame at the latest, stops moving and does not notice the player again

### Requirement: Each enemy type has its own AI tuning
Each enemy type SHALL take its move speed, acceleration, turn speed, aggro radius, lose-aggro radius, attack range and attack exit margin from its own designer-editable configuration. Orc Assassin's move speed and turn speed MUST be greater than Orc Destroyer's, and Orc Destroyer's attack range MUST be greater than Orc Assassin's. Changing the configuration SHALL need no code change.

#### Scenario: Assassin is faster
- **WHEN** both orcs start chasing the player from 7 m away at the same time
- **THEN** the Assassin reaches its attack range first

#### Scenario: Retune in the asset
- **WHEN** a designer sets the Assassin's aggro radius to 4 m
- **THEN** the Assassin notices the player only at 4 m, and the Destroyer is unchanged

### Requirement: AI tuning is validated
A negative or non-number value MUST be reported as an error naming the field, and that field SHALL be used as 0. A lose-aggro radius smaller than the aggro radius, or an attack range larger than the aggro radius, MUST be reported as an error naming the field, and the field SHALL be raised or lowered to the aggro radius. A missing configuration MUST be reported as an error naming the enemy, which SHALL then stay in Idle.

#### Scenario: Lose radius too small
- **WHEN** an orc's lose-aggro radius is 5 m and its aggro radius 8 m
- **THEN** an error naming the lose-aggro radius is logged, and the orc loses interest at 8 m

#### Scenario: Missing configuration
- **WHEN** an orc's AI has no configuration and Play mode starts
- **THEN** an error naming the orc is logged, and the orc stays in Idle without other errors

### Requirement: The enemy's animation follows its movement
An enemy SHALL play its Move animation while it is moving and its Idle animation while it stands still, including in Attack between swings. During a swing it SHALL play its Attack animation as defined in enemy-attack. Hit and Death animations SHALL play as defined in enemy-hit-feedback and enemy-death, and after a Hit the enemy SHALL return to Move or Idle according to whether it is moving.

#### Scenario: Run while chasing
- **WHEN** an orc switches from Idle to Chase
- **THEN** it blends into its run clip within a fraction of a second

#### Scenario: Idle in attack range
- **WHEN** an orc reaches its attack range and switches to Attack
- **THEN** it blends back to its idle clip and does not slide, until a swing starts

#### Scenario: Hit while chasing
- **WHEN** a chasing orc takes a non-lethal hit
- **THEN** it plays its Hit animation, keeps chasing, and returns to its run clip when the Hit animation ends
