# Spec Delta

## ADDED Requirements

### Requirement: The character plays its death animation once
When the player dies, the character SHALL crossfade into its death animation, from any animation, using the pack's own death clip. The animation SHALL play once and hold its last pose. No other animation (locomotion, attack, recovery) MUST replace it during that run.

#### Scenario: Death from idle
- **WHEN** the standing player takes a lethal hit
- **THEN** the character plays the death animation once and stays in its final pose

#### Scenario: Death from an attack
- **WHEN** the player dies during Attack3
- **THEN** the character crossfades from Attack3 into the death animation, and does not return to idle or run

#### Scenario: Movement input after death
- **WHEN** the player is dead and a move direction is held
- **THEN** the character does not play its run animation
