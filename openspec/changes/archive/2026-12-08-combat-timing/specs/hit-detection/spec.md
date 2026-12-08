# Spec Delta

## MODIFIED Requirements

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
