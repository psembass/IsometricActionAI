# hit-detection Specification

## Purpose

Defines how an active attack finds the objects inside its hitbox, which of them it may damage, how often each one can be hit per swing, the damage it applies, and the training dummy and debug drawing used to check it.

Scenarios below use these example values: Attack1, Attack2 and Attack3 deal 10, 10 and 25 damage, and the training dummy has 500 max HP.

## Requirements

### Requirement: An attack checks its hitbox only while its hit window is active
An attack SHALL look for targets only on frames during which its hit window was open, including a frame in which the window opened and closed. Outside the hit window, or while idle, overlapping objects MUST NOT be hit.

#### Scenario: Target in range during the hit window
- **WHEN** the training dummy stands inside Attack1's hitbox while Attack1's hit window opens
- **THEN** the dummy takes 10 damage

#### Scenario: Target in range outside the hit window
- **WHEN** the dummy enters Attack1's hitbox only after Attack1's hit window has closed
- **THEN** the dummy takes no damage from that attack

#### Scenario: Short window inside one long frame
- **WHEN** a single frame starts before Attack1's hit window opens and ends after it closes, with the dummy inside the hitbox
- **THEN** the dummy takes 10 damage

### Requirement: Each attack has its own hitbox placed from the attacker's position and facing
Each attack's hitbox SHALL be a box whose center offset and size come from that attack's configuration. The offset and the box's orientation follow the attacker's current position and facing, so the box is always in front of the attacker however it has turned or moved.

#### Scenario: Box follows facing
- **WHEN** the player faces the dummy and attacks, then turns 180 degrees away from it and attacks again
- **THEN** only the first attack hits the dummy

#### Scenario: Different size per attack
- **WHEN** the dummy stands where only Attack3's larger hitbox reaches it, and the player performs a full three-attack combo
- **THEN** only Attack3 hits the dummy

### Requirement: Only objects with a hurtbox can be hit
An object SHALL be hittable only when one of its colliders belongs to a hurtbox that links it to a health and a team. Colliders without a hurtbox, such as walls and the floor, MUST be ignored. A hurtbox may cover several colliders of the same object.

#### Scenario: Plain collider is ignored
- **WHEN** a cube with a collider but no hurtbox stands inside an active hitbox
- **THEN** nothing happens and no error is logged

#### Scenario: Several colliders, one target
- **WHEN** a dummy whose hurtbox covers two colliders has both inside an active hitbox
- **THEN** the dummy takes the attack's damage once

### Requirement: An attacker never hits itself or its own team
A target SHALL be hit only when its team differs from the attacker's team, or when the attacker is Neutral. An attacker MUST NOT hit its own health, whatever team it is on. The player is on the Player team, and the training dummy is on the Enemy team.

#### Scenario: Player hits an enemy
- **WHEN** the player's active hitbox overlaps a target on the Enemy team
- **THEN** the target takes damage

#### Scenario: Player does not hit an ally
- **WHEN** the player's active hitbox overlaps a target on the Player team
- **THEN** the target takes no damage

#### Scenario: Player hits a Neutral target
- **WHEN** the player's active hitbox overlaps a target on the Neutral team
- **THEN** the target takes damage

#### Scenario: Player does not hit itself
- **WHEN** the player's own hurtbox lies inside its active hitbox
- **THEN** the player takes no damage

### Requirement: Each target is hit at most once per swing
During one attack (one swing), a target SHALL take damage at most once, however many frames or colliders it overlaps. The next attack of the combo, or a new combo, is a new swing and MAY hit the same target again.

#### Scenario: Target stays in the box for the whole window
- **WHEN** the dummy stays inside Attack3's hitbox for every frame of Attack3's hit window
- **THEN** the dummy takes 25 damage exactly once during Attack3

#### Scenario: Three-hit combo hits three times
- **WHEN** the dummy, at 500 of 500 HP, stays inside every hitbox while the player performs a full three-attack combo
- **THEN** the dummy takes 10, then 10, then 25 damage and ends at 455 HP

#### Scenario: A new combo hits again
- **WHEN** a combo hits the dummy with Attack1, ends in idle, and the player starts a new combo
- **THEN** the new Attack1 hits the dummy again

### Requirement: One swing hits every valid target in its hitbox
A swing SHALL damage every valid target inside its hitbox, not only the closest one.

#### Scenario: Two dummies side by side
- **WHEN** two dummies stand inside Attack1's hitbox when its hit window opens
- **THEN** each dummy takes 10 damage

### Requirement: A hit applies the attack's damage with the attacker as source
A hit SHALL apply damage whose amount is the attack's configured damage, whose stun time is the attack's configured stun time, whose source is the attacker, and whose team is the attacker's team. Whether the target loses HP then follows the health rules, so dead or invulnerable targets lose none.

#### Scenario: Damage carries the attacker
- **WHEN** Attack2 hits the dummy
- **THEN** the dummy's damage notification reports 10 damage, the player as source and the Player team

#### Scenario: Damage carries the stun time
- **WHEN** Attack3, configured with a 0.8 s stun time, hits the dummy
- **THEN** the dummy's damage notification reports a stun time of 0.8 s

#### Scenario: Dead target
- **WHEN** the dummy is dead and Attack1's active hitbox overlaps it
- **THEN** its HP stays at 0 and no damage notification is raised

### Requirement: Hit detection reports a missing setup
When the attacker's hit detection has no combo to follow, it MUST log an error naming the object to the console and stay inactive. A health-less hurtbox MUST also log an error naming its object and never be hit.

#### Scenario: Missing combo
- **WHEN** the player's hit detection has no combo assigned and none can be found on the object, and Play mode starts
- **THEN** an error naming the player object is logged and no attack hits anything

#### Scenario: Hurtbox without health
- **WHEN** a hurtbox with no health on its object or its parents enters Play mode
- **THEN** an error naming that object is logged, and attacks pass through it

### Requirement: A static training dummy is available as a test target
The project SHALL provide a static training dummy: a capsule on the Enemy team with health from its own configuration, 500 max HP by default, and a hurtbox. It does not move or react. Each hit it takes SHALL be logged to the console with the damage, the attacker and the HP left.

#### Scenario: Hit is logged
- **WHEN** the dummy at 500 of 500 HP takes a 10-damage hit from the player
- **THEN** one console line reports 10 damage from the player and 490 of 500 HP left

#### Scenario: Dummy stays in place
- **WHEN** the player walks into the dummy and attacks it
- **THEN** the dummy does not move

### Requirement: Hitboxes can be drawn for debugging in the editor
In the editor, selecting the attacker SHALL draw the outline of each attack's hitbox. In Play mode, the hitbox of the attack whose hit window is open SHALL be drawn filled, whether or not the attacker is selected. This drawing MUST NOT exist in builds.

#### Scenario: Outlines when selected
- **WHEN** the player is selected in the editor outside Play mode
- **THEN** the outlines of the three attack hitboxes are drawn in front of the player

#### Scenario: Active hitbox in Play mode
- **WHEN** Attack1's hit window is open in Play mode with Gizmos enabled
- **THEN** Attack1's hitbox is drawn filled for that time and not drawn filled afterwards

### Requirement: An attack's hit window matches the blade's visible contact
Each attack's hit window SHALL open on its move's first active frame, which its animation's contact marker is fitted to as defined in move-animation. That marker SHALL be set where the blade reaches the area in front of the player where targets stand, and the window SHALL close by the time the blade has left it. A target in reach MUST NOT take damage while the blade is still being drawn back or raised, so damage and its reactions happen when the sword reaches the target, not when the button is pressed. Example Hit windows in frames from the attack's start: Attack1 14–17, Attack2 14–17, Attack3 39–44.

#### Scenario: Attack1 does not hit during the wind-up
- **WHEN** an orc stands 1.5 m in front of the player and the player starts Attack1
- **THEN** the orc takes no damage during the first 14 frames of the attack, and takes 10 damage once, when the hit window opens

#### Scenario: Attack3 hits at the end of its wind-up
- **WHEN** an orc stands 1.5 m in front of the player and the player performs Attack3
- **THEN** the orc takes 25 damage once, between frames 39 and 44 after Attack3 starts, and not before

#### Scenario: Each window opens as the blade arrives
- **WHEN** the three attacks' hit windows are compared with the blade's measured path, as played by the fitted animation
- **THEN** each window opens no more than 2 frames before the blade tip first passes 1.0 m in front of the player, and closes no later than the end of the attack's active phase

### Requirement: An attack's hitbox covers the volume the blade passes through
Each attack's hitbox SHALL cover the height, width and depth through which that attack's blade travels during its hit window, measured from the player. It MUST reach down to the floor-level strike of the attack and MUST NOT extend past the blade's furthest reach, so a target beyond the sword's reach is not hit. A standing orc whose body overlaps the blade's path is hit, whatever part of the body it overlaps.

#### Scenario: Low strike hits a standing orc
- **WHEN** an orc stands 1.5 m in front of the player and Attack1 hits it
- **THEN** the hit is registered although only the orc's lower body overlaps the swing

#### Scenario: Target out of reach
- **WHEN** an orc stands 3.0 m in front of the player and the player performs Attack1
- **THEN** the orc takes no damage

#### Scenario: Retuning is caught by a test
- **WHEN** a designer moves an attack's hit window outside its measured contact interval and runs the EditMode tests
- **THEN** a test fails naming that attack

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
