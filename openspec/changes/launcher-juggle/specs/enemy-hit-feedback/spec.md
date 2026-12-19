## MODIFIED Requirements

### Requirement: A non-lethal hit plays the hit animation from its start
When a hit removes HP from an orc and leaves it alive, the orc SHALL play its Hit animator state from the start, unless the orc is airborne or getting up (enemy-airborne). A hit that stuns an orc during a swing cancels that swing, as defined in enemy-stun, and the Hit animation SHALL play from the start. A hit that lands while the Hit state is already playing SHALL restart it. When the Hit state's clip ends, the orc SHALL return to Idle. The flash and the shake of a hit SHALL still show.

#### Scenario: Hit from idle
- **WHEN** an idling Orc Assassin at 60 HP takes a 10-damage hit
- **THEN** it plays its hit clip once from the start and then returns to its idle clip

#### Scenario: Each combo hit restarts the reaction
- **WHEN** an Orc Assassin takes Attack1 and then Attack2 while its hit clip from Attack1 is still playing
- **THEN** the hit clip restarts from its start on Attack2

#### Scenario: Hit during a swing
- **WHEN** an Orc Destroyer takes a non-lethal hit during its wind-up
- **THEN** its Attack animation stops, it plays its hit clip from the start, and it flashes and shakes once

#### Scenario: Hit during the cooldown
- **WHEN** an orc takes a non-lethal hit after its swing ended and before the next swing starts
- **THEN** it plays its Hit animation from the start as before

#### Scenario: Hit in the air
- **WHEN** a launched orc takes a non-lethal hit
- **THEN** it does not play its Hit animation, and it flashes and shakes once
