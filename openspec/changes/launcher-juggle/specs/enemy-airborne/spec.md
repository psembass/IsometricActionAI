## ADDED Requirements

### Requirement: A launching hit lifts the enemy
A non-lethal player hit with a launch height SHALL lift the enemy to that height times its type's launch scale, measured from the ground. The rise SHALL take the type's rise time and ease out. The enemy then hangs for the type's hang time, which MAY be 0, then falls under the type's gravity. It MUST NOT be launched when its launch scale is 0 or an Armor window of its swing is open. A launch while airborne lifts it again from its current height.

#### Scenario: S launches an orc
- **WHEN** S hits an Assassin with a launch height of 2.0 m, a launch scale of 1, an 18-frame rise and no hang
- **THEN** the Assassin is 2.0 m up 18 frames after the hit's hitstop ends, and falls from there at once, its rise slowing smoothly into the fall

#### Scenario: Hang at the top
- **WHEN** an enemy type has a 10-frame hang and S launches it
- **THEN** it stays at the top for 10 frames before it falls

#### Scenario: Launch scale 0
- **WHEN** an enemy type's launch scale is 0 and S hits it
- **THEN** it stays on the ground and takes the hit's damage, stun and knockback as before

#### Scenario: Armored swing
- **WHEN** S hits an orc while an Armor window of its swing is open
- **THEN** it is not launched

### Requirement: Holding hits keep an airborne enemy up
A player hit with a hold, landing on an airborne enemy, SHALL stop the enemy's fall at its current height for the hold time. A hold MUST NOT shorten a hang already running, and MUST NOT lift the enemy. A hold on a grounded enemy SHALL do nothing.

#### Scenario: Air combo juggle
- **WHEN** a launched enemy is falling and AirAttack1 hits it with a 24-frame hold
- **THEN** it stays at the height where it was hit for 24 frames, then falls again

#### Scenario: Hold on the ground
- **WHEN** an air attack with a hold hits an enemy standing on the ground
- **THEN** the enemy is not lifted

### Requirement: A slamming hit drives an airborne enemy down
A player hit that slams, landing on an airborne enemy, SHALL move it straight down at its type's slam speed until it lands. A slam on a grounded enemy SHALL do nothing more than the hit itself.

#### Scenario: Plunge on a juggled enemy
- **WHEN** a launched enemy hangs 2.0 m up and the plunge's slam hits it with a slam speed of 20 m/s
- **THEN** it reaches the ground 0.1 s later

### Requirement: An airborne enemy is helpless until it lands
While airborne, an enemy SHALL stay stunned: it neither moves on its own nor swings. Its stun SHALL last at least until it lands plus its type's landing stun, whatever stun the hits asked for. Knockback still pushes it along the ground plane, and its hurtbox moves up and down with it.

#### Scenario: Landing stun
- **WHEN** a launched enemy with a 30-frame landing stun lands
- **THEN** it stays stunned for 30 more frames, then resumes its AI

#### Scenario: Hit in the air
- **WHEN** the player jumps and an air attack's hitbox overlaps a launched enemy at 2.0 m
- **THEN** the hit lands, deals its damage, and replays the enemy's hit animation

### Requirement: An enemy killed in the air falls before its death sinks
A lethal hit on an airborne enemy SHALL make it fall under its type's gravity, with no hang or hold, and the hit's hitstop MUST NOT stop the fall. The enemy keeps its flat airborne pose; its death animation MUST NOT restart. The body's sink MUST start from where it lands.

#### Scenario: Killing blow in the air
- **WHEN** an air attack with 4 frames of hitstop kills an enemy hanging 2.0 m up
- **THEN** the body falls to the ground lying flat, and it lingers and sinks from there

### Requirement: An airborne enemy lies flat and gets up after landing
A launch from the ground SHALL crossfade the enemy into its Launched animator state, which plays its death clip forward once and holds its last, lying-flat pose. When the enemy lands alive, it SHALL crossfade into its GetUp state, which plays the same clip backwards, and back to Idle when its stun ends. While airborne or getting up, a hit MUST NOT play the Hit animation; its flash and shake still show.

#### Scenario: Launched orc lies flat
- **WHEN** S launches an Orc Assassin
- **THEN** it falls over into its death pose as it rises, and keeps that pose while it hangs, is held and falls

#### Scenario: Getting up
- **WHEN** a launched orc lands with a 45-frame landing stun
- **THEN** it plays its death clip backwards to stand up, and returns to Idle when the stun ends

#### Scenario: Hit while lying in the air
- **WHEN** AirAttack1 hits a launched orc
- **THEN** it flashes and shakes, and keeps its flat pose

### Requirement: Airborne motion follows game time and hitstop
Airborne motion SHALL advance with game time. It SHALL freeze while the enemy is in hitstop and while the game is paused.

#### Scenario: Hitstop freezes the rise
- **WHEN** S's hit gives the enemy 8 frames of hitstop
- **THEN** the enemy starts rising only when those 8 frames end

### Requirement: Each enemy type has validated airborne tuning
Each enemy type's stun configuration SHALL hold:
- a launch scale;
- a rise time;
- a hang time;
- a fall gravity;
- a slam speed;
- a landing stun.

A negative launch scale, hang or landing stun, or a rise, gravity or slam speed of 0 or less, MUST be reported as an error naming the configuration and the field. Safe defaults are then used.

#### Scenario: Invalid gravity
- **WHEN** the Destroyer's stun configuration has a fall gravity of 0
- **THEN** an error naming the configuration and its fall gravity is logged, and the default gravity is used
