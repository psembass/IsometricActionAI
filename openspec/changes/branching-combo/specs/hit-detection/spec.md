## MODIFIED Requirements

### Requirement: Each attack has its own hitbox placed from the attacker's position and facing
Each attack's hitbox SHALL be a box whose center offset and size come from that attack's configuration. An attack with several Hit windows has one configured hitbox per window, and only the box of the open window is checked. The offset and the box's orientation follow the attacker's current position and facing. A box therefore keeps its place relative to the attacker however it has turned or moved: in front for a positive forward offset, behind for a negative one.

#### Scenario: Box follows facing
- **WHEN** the player faces the dummy and attacks, then turns 180 degrees away from it and attacks again
- **THEN** only the first attack hits the dummy

#### Scenario: Different size per attack
- **WHEN** the dummy stands where only Attack3's larger hitbox reaches it, and the player performs a full three-attack combo
- **THEN** only Attack3 hits the dummy

#### Scenario: Hitbox behind the attacker
- **WHEN** an attack's second Hit window has a hitbox centred 1 m behind the attacker, and the dummy stands 1 m behind the player
- **THEN** the dummy is hit during that window and not during the first window, whose box is in front

### Requirement: Each target is hit at most once per swing
Each Hit window of an attack is one swing. During one swing, a target SHALL take damage at most once, however many frames or colliders it overlaps. The next Hit window of the same attack, the next attack of the combo, or a new combo is a new swing and MAY hit the same target again.

#### Scenario: Target stays in the box for the whole window
- **WHEN** the dummy stays inside Attack3's hitbox for every frame of Attack3's hit window
- **THEN** the dummy takes 25 damage exactly once during Attack3

#### Scenario: Three-hit combo hits three times
- **WHEN** the dummy, at 500 of 500 HP, stays inside every hitbox while the player performs Attack1, Attack2 and Attack3 dealing 10, 10 and 25 damage
- **THEN** the dummy takes 10, then 10, then 25 damage and ends at 455 HP

#### Scenario: Two Hit windows hit twice
- **WHEN** an attack has two Hit windows dealing 20 damage each, and the dummy stays inside both hitboxes throughout the attack
- **THEN** the dummy takes 20 damage in each window, 40 in total

#### Scenario: A new combo hits again
- **WHEN** a combo hits the dummy with Attack1, ends in idle, and the player starts a new combo
- **THEN** the new Attack1 hits the dummy again
