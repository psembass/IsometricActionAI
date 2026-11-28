# Spec Delta

## ADDED Requirements

### Requirement: Death ends the combo and blocks attacks
When the player dies, its running combo SHALL end in that frame, from any phase, with any open hit window closed and any buffered press dropped. While the player is dead, attack presses MUST be ignored. These rules come from player-death and do not change the combo rules for a living player.

#### Scenario: Death during a hit window
- **WHEN** the player dies while Attack1's hit window is open, after the player's hits for that frame have resolved
- **THEN** the hit window is closed from the next frame, and no later frame deals damage from that swing

#### Scenario: Press while dead
- **WHEN** the player is dead and the attack button is pressed five times
- **THEN** no attack starts
