# enemy-death Specification

## Purpose

Defines what happens when an enemy runs out of HP: its death animation, how it stops being a hit target and an obstacle, how it treats further hits, and when and how its body is removed from the scene.

Scenarios below use these example values: Attack1, Attack2 and Attack3 deal 10, 10 and 25 damage; Orc Assassin has 60 max HP and Orc Destroyer 120; the death configuration has a linger time of 2.5 s, a sink time of 1.0 s and a sink distance of 0.6 m.

## Requirements

### Requirement: Each orc type has its own max HP, and the Destroyer is tougher
Each orc type SHALL take its max HP from its own designer-editable health configuration. Orc Destroyer's max HP MUST be greater than Orc Assassin's. Every instance of a type SHALL start at that type's max HP.

#### Scenario: Each orc starts at its type's max HP
- **WHEN** Play mode starts with one Orc Assassin and one Orc Destroyer in the scene
- **THEN** the Assassin is at 60 of 60 HP and the Destroyer is at 120 of 120 HP

#### Scenario: Destroyer is tougher
- **WHEN** the two orc types' health configurations are compared
- **THEN** the Destroyer's max HP is greater than the Assassin's

### Requirement: Orcs are hittable enemies
Each orc SHALL be on the Enemy team and SHALL be hittable by the player's attacks through its body collider, following the hit-detection rules.

#### Scenario: Combo damages an orc
- **WHEN** an Orc Assassin at 60 HP stays inside every hitbox while the player performs a full three-attack combo
- **THEN** it takes 10, 10 and 25 damage and ends at 15 HP, still alive

#### Scenario: Other enemies are not affected
- **WHEN** the player hits an Orc Assassin while an Orc Destroyer stands outside the hitbox
- **THEN** the Destroyer's HP is unchanged

### Requirement: An orc dies when its HP reaches zero
An orc SHALL start dying on the hit that brings its HP to 0, in the same frame. Its death SHALL start exactly once.

#### Scenario: Assassin dies on the second combo
- **WHEN** an Orc Assassin at 60 HP stays in range while the player performs a full combo and then a second combo
- **THEN** it dies on the second combo's Attack2, and the second combo's Attack3 deals it no damage

#### Scenario: Destroyer dies on the third combo
- **WHEN** an Orc Destroyer at 120 HP stays in range for three full combos
- **THEN** it dies on the third combo's Attack3

### Requirement: A dying orc plays its death animation once
When an orc starts dying, it SHALL leave whatever animator state it is in and play its Death state once. The clip MUST NOT restart, and the body SHALL rest on the clip's last frame until it is removed.

#### Scenario: Death plays from idle
- **WHEN** an idling orc takes a lethal hit
- **THEN** it plays its death clip once and then holds the clip's last pose

#### Scenario: Missing animator does not block death
- **WHEN** an orc whose death behaviour has no animator to drive takes a lethal hit
- **THEN** a warning naming the orc is logged, and the orc still stops being a target and is removed on time

### Requirement: A dying orc is no longer a hit target or an obstacle
When an orc starts dying, its hurtbox and its colliders SHALL be turned off in the same frame. From then on, attacks MUST NOT find it, and the player SHALL be able to walk through its body.

#### Scenario: Body is not hit
- **WHEN** the player's active hitbox overlaps a dying orc
- **THEN** no damage notification is raised and no error or warning is logged

#### Scenario: Walk through the body
- **WHEN** the player walks into a dying orc's body
- **THEN** the player passes through it instead of being blocked

### Requirement: Hits on a dying orc change nothing
Damage that reaches an orc after its lethal hit, from the same swing, a later swing or any other source, SHALL have no effect: HP stays at 0, no damage or death notification is raised, the death animation does not restart, and the removal time does not change.

#### Scenario: Later hits in the same swing
- **WHEN** a swing's hit kills an orc and the same swing, or a script, deals it more damage in that frame
- **THEN** its HP stays at 0, one death notification has been raised in total, and the death animation is not restarted

#### Scenario: Hit during the linger
- **WHEN** an orc died 1.0 s ago and receives 25 damage from a debug or script call
- **THEN** its HP stays at 0, no notification is raised, and it is still removed 2.5 s plus 1.0 s after it died

### Requirement: The body lingers, sinks, and is then removed
After an orc starts dying, its body SHALL stay in place for the linger time, then move straight down by the sink distance over the sink time, and then be removed from the scene. With a sink time or sink distance of 0, it SHALL be removed right after the linger with no sinking.

#### Scenario: Default timing
- **WHEN** an orc dies at time T
- **THEN** it stays in place until T + 2.5 s, has moved 0.3 m down at T + 3.0 s, is 0.6 m down at T + 3.5 s, and is gone right after T + 3.5 s

#### Scenario: Sinking turned off
- **WHEN** the sink distance is 0 and an orc dies at time T
- **THEN** it does not move and is removed at T + 2.5 s

#### Scenario: Removal follows game time
- **WHEN** the game's time scale is 0 while an orc is lingering
- **THEN** the orc is not removed and does not sink until time runs again

### Requirement: Death timing is designer-editable and validated
The linger time, sink time and sink distance SHALL come from a designer-editable configuration shared by the orcs, and the death trigger SHALL be designer-editable per orc. A negative value MUST be reported as an error naming the field, and the orc SHALL then use 0 for that field. A missing configuration MUST be reported as an error naming the orc, and the orc SHALL then be removed right after it dies.

#### Scenario: Change the linger in the asset
- **WHEN** a designer sets the linger time to 5 s and kills an orc in Play mode
- **THEN** the body stays for 5 s before it starts to sink

#### Scenario: Negative value
- **WHEN** the sink time is set to -1 and an orc enters Play mode
- **THEN** an error naming the sink time is logged, and that orc dies with no sinking

#### Scenario: Missing configuration
- **WHEN** an orc's death behaviour has no configuration and the orc dies
- **THEN** an error naming the orc was logged, and the orc plays no linger and is removed right after it dies

### Requirement: Removing a dead orc frees it from the scene
A removed orc SHALL no longer exist in the scene and MUST leave no hurtbox behind, so no later attack or lookup can find it. Removing one orc MUST NOT affect other orcs, the player or any other hittable object in the scene, such as the training dummy.

#### Scenario: Gone after removal
- **WHEN** an orc has been removed and the player swings where it stood
- **THEN** nothing is hit and no error or warning is logged

#### Scenario: Two orcs die apart
- **WHEN** the Assassin dies at time T and the Destroyer dies at T + 1 s
- **THEN** each is removed on its own schedule, and the Destroyer's removal is not moved by the Assassin's
