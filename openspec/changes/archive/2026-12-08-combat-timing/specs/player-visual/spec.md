# Spec Delta

## MODIFIED Requirements

### Requirement: The character plays the combo's attack animations
Each combo attack SHALL show its clip segments on the same rig, fitted to the move's phases by its markers as defined in move-animation:
- Attack1 plays `Sword_Regular_A`, then `Sword_Regular_A_Rec`.
- Attack2 plays `Sword_Regular_B`, then `Sword_Regular_B_Rec`.
- Attack3 plays `Sword_Regular_C` through once, without restarting, since that clip includes its own recovery.

Each attack's animation starts when the attack starts, blended over the configured attack crossfade. Its recovery clip starts when the playback reaches the end of the attack clip, blended over the recovery crossfade.

#### Scenario: Single attack
- **WHEN** the player presses attack once from idle
- **THEN** `Sword_Regular_A` plays, followed by `Sword_Regular_A_Rec`, with the sword staying in the right hand

#### Scenario: Chained attacks skip recoveries visually
- **WHEN** the player chains all three attacks
- **THEN** `Sword_Regular_A`, then `Sword_Regular_B`, then `Sword_Regular_C` play, and neither `_Rec` clip is shown

#### Scenario: Attack3 recovery does not restart the clip
- **WHEN** Attack3's active phase ends and its recovery starts
- **THEN** `Sword_Regular_C` continues from where it was rather than starting again

#### Scenario: Attack animations stay in place
- **WHEN** any attack or recovery animation plays
- **THEN** the character stays in place relative to the player object, and all movement comes from the lunge

#### Scenario: Blade contact on the first active frame
- **WHEN** Attack1 starts with the migrated configuration
- **THEN** `Sword_Regular_A` shows its contact marker pose on Attack1's first active frame (frame 14)

### Requirement: The character plays the dash attack animation
The dash attack and its recovery SHALL play `Sword_Dash_RM` through once on the same rig, without restarting at the recovery, since that clip includes its own recovery. Each phase is fitted to its frames by the dash attack's markers, as defined in move-animation. It starts when the dash attack starts, blended over the attack crossfade.

#### Scenario: Dash attack
- **WHEN** the player presses attack during a forward dash
- **THEN** the character crossfades from `Shield_dash` to `Sword_Dash_RM`, which plays once to its end through the recovery

#### Scenario: Contact on the first active frame
- **WHEN** the dash attack's first active frame is reached
- **THEN** `Sword_Dash_RM` shows its contact marker pose
