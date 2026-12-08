# move-timing Specification

## Purpose

Defines how every player and enemy move is described as frame data: its startup, active and recovery phases, its typed timed windows and what each window type does, how authored frames turn into game time, and which move data is rejected.

## Requirements

### Requirement: Moves are authored in 60 fps frames
Every move timing (phase lengths, window bounds, and the move's lunge, stun and hitstop lengths) SHALL be authored as whole frames at 60 frames per second. At runtime, frame N SHALL correspond to N / 60 seconds of game time. Move timelines SHALL advance with the real frame delta, so they keep the same timing at any render frame rate.

#### Scenario: Frame to time
- **WHEN** a move's startup is 18 frames
- **THEN** its active phase starts 0.3 s of game time after the move starts

#### Scenario: Low frame rate
- **WHEN** the game renders at 30 fps and a move has a 9-frame startup
- **THEN** the active phase starts 0.15 s after the move starts, not 0.3 s

### Requirement: A move has startup, active and recovery phases
Each move SHALL consist of, in order, a startup phase, an active phase and a recovery phase, each with a length in frames. The move SHALL end when its recovery ends. At any moment of a running move, exactly one phase SHALL be current, and the current phase SHALL be readable by other systems.

#### Scenario: Phase sequence
- **WHEN** a move with 14 startup, 3 active and 61 recovery frames runs uninterrupted
- **THEN** it is in startup for frames 0–13, active for frames 14–16, recovery for frames 17–77, and ends at frame 78

#### Scenario: Long frame crosses a phase
- **WHEN** one update advances a move from frame 12 to frame 20 and its active phase is frames 14–16
- **THEN** the active phase counts as having been current during that update, and the move is in recovery at its end

### Requirement: A move carries a list of typed timed windows
Each move SHALL carry a list of windows. Each window has a type, a start frame and an end frame, measured from the move's start: open from its start frame until its end frame, exclusive. The supported types SHALL be Hit, Chain, Cancel, Invulnerability and Armor. Further types, such as Guard and Parry, SHALL be addable without changing existing moves' data.

#### Scenario: Window bounds
- **WHEN** a move has a Chain window from frame 12 to frame 54
- **THEN** the window is open from 0.2 s to 0.9 s after the move starts and closed outside that

#### Scenario: A move without windows
- **WHEN** a move has an empty window list
- **THEN** it runs its phases and never hits, chains, cancels, or grants invulnerability or armor

### Requirement: Hit windows lie inside the active phase
A Hit window SHALL make the move's hitbox active, following the hit-detection rules. Every Hit window SHALL lie inside the move's active phase. When a move has a Hit window, the first one SHALL start on the first active frame. A move may have no Hit window, in which case it never hits.

#### Scenario: Hit on the first active frame
- **WHEN** a move has 14 startup and 3 active frames and a Hit window from frame 14 to 17
- **THEN** its hitbox is checked from 14/60 s to 17/60 s after the move starts

### Requirement: Chain windows accept the next move of a sequence
A Chain window SHALL be the time in which an input for the next move of a sequence (such as the next combo attack) is accepted, as defined by the owning capability. A Chain window MAY extend into the recovery phase.

#### Scenario: Chain during recovery
- **WHEN** a combo attack's Chain window runs from frame 12 to frame 54 and its recovery starts at frame 23
- **THEN** a valid press at frame 30 starts the next attack

### Requirement: Cancel windows allow other actions to end the move
Another action, such as a dash or a jump, SHALL be able to end a move only while one of the move's Cancel windows is open. Outside every Cancel window, the request SHALL be refused and the move continues. Forced endings (death, stun) do not depend on Cancel windows.

#### Scenario: Cancel inside the window
- **WHEN** a move has a Cancel window over its whole length and the player dashes during its startup
- **THEN** the move ends and the dash starts in that update

#### Scenario: Cancel refused outside the window
- **WHEN** a move's only Cancel window starts at its first recovery frame and the player dashes during its startup
- **THEN** the move continues and no dash starts

#### Scenario: Death ignores Cancel windows
- **WHEN** a character with no open Cancel window dies mid-move
- **THEN** the move ends in that frame

### Requirement: Invulnerability windows make the mover ignore damage
While one of a move's Invulnerability windows is open, the character performing the move SHALL ignore damage as the health rules define for invulnerability. The invulnerability SHALL end when the window closes or the move ends, whichever comes first.

#### Scenario: Hit during an invulnerability window
- **WHEN** a move has an Invulnerability window from frame 0 to frame 10 and an enemy hit lands on the mover at frame 5
- **THEN** the mover loses no HP and no damage notification is raised

#### Scenario: Move cut short
- **WHEN** a move with an Invulnerability window from frame 0 to frame 30 is cancelled at frame 8 and a hit lands at frame 12
- **THEN** the hit deals its damage

### Requirement: Armor windows keep a hit from stunning the mover
While one of a move's Armor windows is open, a hit that removes HP from the mover SHALL still deal its damage, hit feedback and hitstop, but MUST NOT stun the mover or cancel its move. A lethal hit still kills.

#### Scenario: Hit through armor
- **WHEN** an enemy swing has an Armor window over its startup and a stunning player hit lands during that startup
- **THEN** the enemy loses HP, flashes and shakes, is not stunned, and its swing continues on schedule

#### Scenario: Hit after armor
- **WHEN** the same swing is hit after its Armor window has closed, during its recovery
- **THEN** the enemy is stunned as defined in enemy-stun

### Requirement: Invalid move data is rejected
A move SHALL be rejected when a phase length is negative, or when the startup or recovery is 0 frames. It SHALL also be rejected when the active phase is 0 frames while the move has a Hit window, when a window starts after its end, ends past the move's last frame or has a negative start, or when a Hit window breaks the Hit window rule. The rejection MUST name the move and the field. What a rejected move disables is defined by the capability that owns it.

#### Scenario: Window past the end
- **WHEN** a move lasts 78 frames and its Chain window ends at frame 80
- **THEN** it is rejected with an error naming the move and its Chain window end

#### Scenario: Hit window outside active
- **WHEN** a move's active phase is frames 14–16 and its Hit window runs from frame 12 to frame 17
- **THEN** it is rejected with an error naming the move and its Hit window start

#### Scenario: Zero-length active without a hit
- **WHEN** a move has 0 active frames and no Hit window
- **THEN** it is accepted

### Requirement: Move timelines pause with game time
A move timeline SHALL advance only with scaled game time. While game time is paused, the phase does not change and no window opens or closes. A move timeline SHALL also hold still during its character's hitstop, as defined in hitstop.

#### Scenario: Paused mid-startup
- **WHEN** game time is paused at frame 8 of a 14-frame startup for 2 seconds and then resumed
- **THEN** the move continues from frame 8 and its active phase starts 6 frames later
