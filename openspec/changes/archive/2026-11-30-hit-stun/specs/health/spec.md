## MODIFIED Requirements

### Requirement: Damage describes its amount, source and team
Every damage application SHALL carry the amount, the source that caused it (which may be absent, for example for environmental damage), the team of that source (Neutral, Player or Enemy), and a stun time in seconds, which is 0 when the damage gives none. The stun time MUST NOT change how much HP is removed; what a stun does to the target is defined in enemy-stun and player-stun. Adding descriptive fields later, such as knockback, MUST NOT require existing callers to change.

#### Scenario: Damage without a source
- **WHEN** an entity takes 10 damage with no source and the Neutral team
- **THEN** current HP drops by 10 and the damage notification reports no source, the Neutral team and a stun time of 0

#### Scenario: Stun does not change the HP removed
- **WHEN** an entity at 100 HP takes 10 damage once with a stun time of 0 and once with a stun time of 0.5 s
- **THEN** each hit removes exactly 10 HP, and each damage notification reports its own stun time
