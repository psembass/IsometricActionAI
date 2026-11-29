# Spec Delta

## ADDED Requirements

### Requirement: The character plays a dash animation for each dash kind
Each dash SHALL show the animation for its kind, on the same rig, with the sword in the right hand: Forward plays `Shield_dash`, Back plays `Dodge_back`, Left plays `Dodge_left`, and Right plays `Dodge_right`. The animation starts when the dash starts, blended over the configured crossfade time, and plays once across the dash and its recovery.

#### Scenario: Forward dash
- **WHEN** the player dashes in its facing direction
- **THEN** `Shield_dash` plays and the sword stays in the right hand

#### Scenario: Side dodge
- **WHEN** the player faces screen-up and dashes toward screen-right
- **THEN** `Dodge_right` plays, not `Dodge_left` or `Shield_dash`

#### Scenario: Dodge without input
- **WHEN** the player dashes with no move input held
- **THEN** `Dodge_back` plays

#### Scenario: Animation fits the dash
- **WHEN** a dash and its recovery play out with nothing cutting them
- **THEN** the dash animation reaches its end as the recovery ends, without freezing early or being cut off

### Requirement: The character plays the dash attack animation
The dash attack and its recovery SHALL play `Sword_Dash_RM` through once on the same rig, without restarting at the recovery, since that clip includes its own recovery. It starts when the dash attack starts, blended over the attack crossfade time.

#### Scenario: Dash attack
- **WHEN** the player presses attack during a forward dash
- **THEN** the character crossfades from `Shield_dash` to `Sword_Dash_RM`, which plays once to its end through the recovery

### Requirement: The character plays a jump animation for each jump phase
Each jump phase SHALL show its animation on the same rig, with the sword in the right hand: Rising plays `Jump_Start`, Falling plays `Jump_air`, and Landing plays `Jump_Land`. Each starts when its phase starts, blended over the configured crossfade time. No phase MUST show a frozen, bind or T pose.

#### Scenario: Full jump
- **WHEN** the player jumps and lands with nothing else pressed
- **THEN** `Jump_Start`, then `Jump_air`, then `Jump_Land` play, followed by idle or run

#### Scenario: Long fall keeps a falling pose
- **WHEN** the Falling phase lasts longer than usual, for example after a high jump height is configured
- **THEN** the character keeps a falling pose from `Jump_air` instead of snapping to another animation

### Requirement: Dash and jump animations stay in place
While any dash, dash attack or jump animation plays, the character SHALL stay in place relative to the player object. All movement comes from the dash, the lunge, the jump and steering, not from the animation.

#### Scenario: Dash attack clip with root motion
- **WHEN** `Sword_Dash_RM` plays
- **THEN** the character model does not drift away from the player object, and the player object moves only by the dash movement the dash attack carries on

### Requirement: The character returns to idle or run after a dash or jump
When a dash's recovery or a jump's landing ends, the character SHALL blend back to the idle/run animation over the configured crossfade time. When another action cuts the recovery or landing, the character SHALL leave the current animation in that update and blend into that action's animation.

#### Scenario: Back to run after a dodge
- **WHEN** a dodge's recovery ends while the player holds a move direction
- **THEN** the character blends into the run animation as the player starts moving

#### Scenario: Attack cuts a landing
- **WHEN** the player presses attack during Landing
- **THEN** the character leaves `Jump_Land` in that update and blends into `Sword_Regular_A`
