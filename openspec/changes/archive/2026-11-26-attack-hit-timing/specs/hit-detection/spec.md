# Spec Delta

## ADDED Requirements

### Requirement: An attack's hit window matches the blade's visible contact
Each attack's hit window SHALL open when its animation's blade reaches the area in front of the player where targets stand, and close when the blade has left it. A target in reach MUST NOT take damage while the blade is still being drawn back or raised, so damage and its reactions happen when the sword reaches the target, not when the button is pressed. Example windows from the attack's start: Attack1 0.23 to 0.29 s, Attack2 0.24 to 0.29 s, Attack3 0.655 to 0.74 s.

#### Scenario: Attack1 does not hit during the wind-up
- **WHEN** an orc stands 1.5 m in front of the player and the player starts Attack1
- **THEN** the orc takes no damage during the first 0.23 s of the attack, and takes 10 damage once, when the hit window opens

#### Scenario: Attack3 hits at the end of its wind-up
- **WHEN** an orc stands 1.5 m in front of the player and the player performs Attack3
- **THEN** the orc takes 25 damage once, between 0.655 s and 0.74 s after Attack3 starts, and not before

#### Scenario: Each window opens as the blade arrives
- **WHEN** the three attacks' hit windows are compared with the blade's measured path
- **THEN** each window opens no more than 0.03 s before the blade tip first passes 1.0 m in front of the player, and closes no later than the attack's duration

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
