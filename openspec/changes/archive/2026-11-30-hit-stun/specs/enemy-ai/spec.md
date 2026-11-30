## MODIFIED Requirements

### Requirement: An enemy is always in exactly one AI state
Each enemy SHALL be in exactly one of the states Idle, Chase, Attack, Stunned and Dead at any time, and SHALL start in Idle. The state SHALL be re-evaluated every frame from the current distance to the player, except in Stunned, which lasts until its stun ends as defined in enemy-stun, and in Dead, which is final.

#### Scenario: Starts idle
- **WHEN** Play mode starts with an Orc Assassin 20 m from the player
- **THEN** the orc is in Idle and does not move

#### Scenario: Stunned holds its state
- **WHEN** an Orc Assassin in Attack is stunned and the player steps 3 m away during the stun
- **THEN** the orc stays in Stunned until the stun ends, and then switches to Chase
