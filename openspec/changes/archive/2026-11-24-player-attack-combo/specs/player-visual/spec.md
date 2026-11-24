# Spec Delta

## ADDED Requirements

### Requirement: The character plays the combo's attack animations
Each combo state SHALL show a matching animation on the same rig:
- Attack1 plays `Sword_Regular_A`, and its recovery plays `Sword_Regular_A_Rec`.
- Attack2 plays `Sword_Regular_B`, and its recovery plays `Sword_Regular_B_Rec`.
- Attack3 and its recovery play `Sword_Regular_C` through once, without restarting, since that clip includes its own recovery.

Each animation starts when its combo state starts, blended over the configured crossfade time.

#### Scenario: Single attack
- **WHEN** the player presses attack once from idle
- **THEN** `Sword_Regular_A` plays, followed by `Sword_Regular_A_Rec`, with the sword staying in the right hand

#### Scenario: Chained attacks skip recoveries visually
- **WHEN** the player chains all three attacks
- **THEN** `Sword_Regular_A`, then `Sword_Regular_B`, then `Sword_Regular_C` play, and neither `_Rec` clip is shown

#### Scenario: Attack3 recovery does not restart the clip
- **WHEN** Attack3 ends and its recovery starts
- **THEN** `Sword_Regular_C` continues from where it was rather than starting again

#### Scenario: Attack animations stay in place
- **WHEN** any attack or recovery animation plays
- **THEN** the character stays in place relative to the player object, and all movement comes from the lunge

### Requirement: The character returns to idle or run after the combo
When the combo returns to idle, by finishing or by being cancelled, the character SHALL blend back to the idle/run animation over the configured crossfade time. The idle/run animation follows the player's speed as before.

#### Scenario: Back to idle
- **WHEN** a recovery ends with no move input held
- **THEN** the character blends into the sword idle animation

#### Scenario: Back to run
- **WHEN** a recovery ends while the player holds a move direction
- **THEN** the character blends into the run animation as the player starts moving

#### Scenario: Cancel blends out
- **WHEN** the combo is cancelled mid-attack
- **THEN** the character leaves the attack animation in that update and blends toward idle/run instead of finishing the swing
