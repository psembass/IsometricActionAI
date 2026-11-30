## MODIFIED Requirements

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
