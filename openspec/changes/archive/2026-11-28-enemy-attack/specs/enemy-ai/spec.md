## RENAMED Requirements

- FROM: `### Requirement: Attack is a placeholder that stands and faces the player`
- TO: `### Requirement: Attack stands, faces the player and swings`

## MODIFIED Requirements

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
