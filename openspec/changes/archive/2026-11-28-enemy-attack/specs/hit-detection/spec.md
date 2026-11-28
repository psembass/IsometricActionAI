## ADDED Requirements

### Requirement: Enemy swings use the same hit path as the player's attacks
Every attacker, the player and the enemies alike, SHALL find targets, filter them by team, limit them to one hit per swing and apply damage through the same hit rules in this capability: the hit window gates the check, only objects with a hurtbox can be hit, an attacker never hits itself or its own team, each target is hit at most once per swing, one swing hits every valid target, and a hit carries the attack's damage with the attacker as source and the attacker's team. No attacker MAY have a separate damage rule. The enemy's own timing and tuning are defined in enemy-attack.

#### Scenario: Enemy hit carries its attacker
- **WHEN** an Orc Destroyer's swing hits the player
- **THEN** the player's damage notification reports the swing's damage, the Destroyer as source and the Enemy team

#### Scenario: Same team is never hit
- **WHEN** an enemy's active hitbox overlaps a target on the Enemy team
- **THEN** that target takes no damage

#### Scenario: Dead target
- **WHEN** the player is dead and an enemy's active hitbox overlaps it
- **THEN** its HP stays at 0 and no damage notification is raised

### Requirement: An attack may limit its targets to chosen teams
An attacker's configuration MAY name the teams it may damage. When it does, the attack SHALL damage only targets on those teams, in addition to the rule that an attacker never hits its own team. When it does not, the existing team rule applies unchanged. The player's attacks use the existing rule.

#### Scenario: Enemy limited to the Player team
- **WHEN** an enemy limited to the Player team has a Neutral target and the player inside its active hitbox
- **THEN** only the player takes damage

#### Scenario: Player's attacks unchanged
- **WHEN** the player's active hitbox overlaps a Neutral target
- **THEN** the target takes damage, as before this change
