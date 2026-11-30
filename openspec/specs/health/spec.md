# health Specification

## Purpose

Defines how any damageable entity (player, enemy or training dummy) tracks whole-number hit points, how damage and healing change them, when the entity dies, and which notifications other systems receive.

## Requirements

### Requirement: Health starts full with a configured integer maximum
An entity's health SHALL be tracked as whole numbers. Its maximum HP comes from a designer-editable configuration and MUST be at least 1. Current HP SHALL start equal to the maximum, and the entity SHALL start alive.

#### Scenario: New health starts at max
- **WHEN** health is created with a max HP of 100
- **THEN** current HP is 100, max HP is 100, and the entity is not dead

#### Scenario: Invalid max HP is rejected
- **WHEN** health is created with a max HP of 0 or less
- **THEN** creation fails with an error that names the invalid value, and no health is created

### Requirement: Damage reduces current HP and never goes below zero
Taking damage with a positive amount SHALL reduce current HP by that amount, clamped so current HP never drops below 0. The source and team on the damage MUST NOT change how much HP is removed.

#### Scenario: Normal hit
- **WHEN** an entity at 100 of 100 HP takes 30 damage
- **THEN** current HP is 70

#### Scenario: Overkill clamps at zero
- **WHEN** an entity at 20 HP takes 50 damage
- **THEN** current HP is 0, not -30

#### Scenario: Team does not change the result
- **WHEN** an entity takes 10 damage once from the Player team and once from the Enemy team
- **THEN** each hit removes exactly 10 HP

### Requirement: Damage describes its amount, source and team
Every damage application SHALL carry the amount, the source that caused it (which may be absent, for example for environmental damage), the team of that source (Neutral, Player or Enemy), and a stun time in seconds, which is 0 when the damage gives none. The stun time MUST NOT change how much HP is removed; what a stun does to the target is defined in enemy-stun and player-stun. Adding descriptive fields later, such as knockback, MUST NOT require existing callers to change.

#### Scenario: Damage without a source
- **WHEN** an entity takes 10 damage with no source and the Neutral team
- **THEN** current HP drops by 10 and the damage notification reports no source, the Neutral team and a stun time of 0

#### Scenario: Stun does not change the HP removed
- **WHEN** an entity at 100 HP takes 10 damage once with a stun time of 0 and once with a stun time of 0.5 s
- **THEN** each hit removes exactly 10 HP, and each damage notification reports its own stun time

### Requirement: Healing raises current HP and never exceeds the maximum
Healing with a positive amount SHALL raise current HP by that amount, clamped so current HP never exceeds max HP.

#### Scenario: Normal heal
- **WHEN** an entity at 40 of 100 HP is healed by 25
- **THEN** current HP is 65

#### Scenario: Overheal clamps at max
- **WHEN** an entity at 90 of 100 HP is healed by 50
- **THEN** current HP is 100

#### Scenario: Heal at full HP
- **WHEN** an entity at 100 of 100 HP is healed by 10
- **THEN** current HP stays at 100

### Requirement: Zero and negative amounts are ignored
Damage or healing with an amount of 0 or less SHALL leave current HP unchanged and MUST NOT raise any notification. Negative damage MUST NOT heal and negative healing MUST NOT damage.

#### Scenario: Zero damage
- **WHEN** an entity at 50 HP takes 0 damage
- **THEN** current HP stays at 50 and no damage notification is raised

#### Scenario: Negative damage does not heal
- **WHEN** an entity at 50 of 100 HP takes -20 damage
- **THEN** current HP stays at 50 and no damage notification is raised

#### Scenario: Negative healing does not damage
- **WHEN** an entity at 50 HP is healed by -20
- **THEN** current HP stays at 50 and no notification is raised

### Requirement: A damage notification is raised for each hit that lands
Each damage application that reduces current HP SHALL raise exactly one damage notification. It reports the damage as given and the HP actually removed after clamping, and is raised after current HP is updated.

#### Scenario: Notification after a hit
- **WHEN** an entity at 100 HP takes 30 damage from the Enemy team
- **THEN** one damage notification is raised, reporting the Enemy team, 30 HP removed, and current HP already at 70

#### Scenario: Overkill reports the HP actually removed
- **WHEN** an entity at 20 HP takes 50 damage
- **THEN** the damage notification reports a damage amount of 50 and 20 HP removed

### Requirement: The entity dies when current HP reaches zero
When damage brings current HP to 0, the entity SHALL become dead and SHALL raise exactly one death notification. The death notification is raised after the damage notification of the lethal hit.

#### Scenario: Lethal hit
- **WHEN** an entity at 10 HP takes 10 damage
- **THEN** current HP is 0, the entity is dead, and a damage notification is raised followed by one death notification

#### Scenario: Death fires exactly once
- **WHEN** an entity dies and then takes further damage several times
- **THEN** only one death notification has been raised in total

#### Scenario: Death fires once even if a listener deals damage
- **WHEN** a listener of the damage notification deals more damage to the same entity during the lethal hit
- **THEN** only one death notification is raised and current HP stays at 0

### Requirement: Dead entities ignore damage and healing
Once dead, an entity SHALL ignore all further damage and healing. Current HP stays at 0, the entity stays dead, and no notifications are raised.

#### Scenario: Damage after death
- **WHEN** a dead entity takes 10 damage
- **THEN** current HP stays at 0 and no damage notification is raised

#### Scenario: Healing after death
- **WHEN** a dead entity is healed by 50
- **THEN** current HP stays at 0, the entity is still dead, and no notification is raised

### Requirement: Invulnerable entities ignore damage
While an entity is marked invulnerable, damage SHALL leave current HP unchanged and MUST NOT raise a damage or death notification. Healing SHALL still apply. An entity SHALL start not invulnerable, and invulnerability has no duration of its own: it lasts until it is turned off.

#### Scenario: Hit while invulnerable
- **WHEN** an invulnerable entity at 50 HP takes 30 damage
- **THEN** current HP stays at 50 and no damage notification is raised

#### Scenario: Lethal hit while invulnerable
- **WHEN** an invulnerable entity at 5 HP takes 30 damage
- **THEN** current HP stays at 5 and the entity does not die

#### Scenario: Healing while invulnerable
- **WHEN** an invulnerable entity at 50 of 100 HP is healed by 20
- **THEN** current HP is 70

#### Scenario: Damage applies again after invulnerability ends
- **WHEN** invulnerability is turned off and the entity at 50 HP takes 30 damage
- **THEN** current HP is 30 and a damage notification is raised

### Requirement: Scene objects expose health and its notifications
A health component on a scene object SHALL create that object's health from its configuration when the object initialises. It SHALL make current HP, max HP, dead and invulnerable state, and the damage and death notifications available to other scripts and to designer-wired Inspector responses. A missing configuration MUST be reported as an error in the console.

#### Scenario: Component reads its configuration
- **WHEN** a scene object with a health component whose configuration says 80 max HP enters Play mode
- **THEN** its current HP and max HP are both 80

#### Scenario: Inspector-wired response runs on death
- **WHEN** a designer wires a response to the death notification in the Inspector and the object takes lethal damage
- **THEN** that response runs once

#### Scenario: Missing configuration
- **WHEN** a scene object has a health component with no configuration assigned and enters Play mode
- **THEN** an error naming the object is logged to the console and the component takes no damage
