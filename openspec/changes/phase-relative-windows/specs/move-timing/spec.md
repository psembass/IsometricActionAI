## MODIFIED Requirements

### Requirement: Moves are authored in 60 fps frames
A move's phase lengths and its stun and hitstop lengths SHALL be authored as whole frames at 60 frames per second. Window bounds and other positions inside a move SHALL be authored as phase points and resolved to whole frames. At runtime, frame N SHALL correspond to N / 60 seconds of game time. Move timelines SHALL advance with the real frame delta, so they keep the same timing at any render frame rate.

#### Scenario: Frame to time
- **WHEN** a move's startup is 18 frames
- **THEN** its active phase starts 0.3 s of game time after the move starts

#### Scenario: Low frame rate
- **WHEN** the game renders at 30 fps and a move has a 9-frame startup
- **THEN** the active phase starts 0.15 s after the move starts, not 0.3 s

### Requirement: A move carries a list of typed timed windows
Each move SHALL carry a list of windows. Each window has a type, a start point and an end point. Each point is a phase (startup, active or recovery) and a position from 0 to 1 inside it. It resolves to the frame phase start + round(position × phase length), with halves rounded up. A window is open from its start frame until its end frame, exclusive. The types SHALL be Hit, Chain, Cancel, Invulnerability and Armor, and new types SHALL be addable without changing existing moves' data.

#### Scenario: Window bounds
- **WHEN** a move has 12 startup, 10 active and 40 recovery frames, and a Chain window from active position 0 to recovery position 0.5
- **THEN** the window resolves to frames 12–42 and is open from 0.2 s to 0.7 s after the move starts, and closed outside that

#### Scenario: A move without windows
- **WHEN** a move has an empty window list
- **THEN** it runs its phases and never hits, chains, cancels, or grants invulnerability or armor

### Requirement: Invalid move data is rejected
A move SHALL be rejected when a phase length is negative, or when the startup or recovery is 0 frames. It SHALL also be rejected when:
- the active phase is 0 frames while the move has a Hit window;
- a point's position is not a number from 0 to 1;
- a window's resolved start is after its resolved end;
- a Hit window breaks the Hit window rule on its resolved frames.

The rejection MUST name the move and the field. What a rejected move disables is defined by the capability that owns it.

#### Scenario: Window past the end
- **WHEN** a move's Chain window ends at recovery position 1.2
- **THEN** it is rejected with an error naming the move and its Chain window end

#### Scenario: Hit window outside active
- **WHEN** a move has 14 startup and 3 active frames, and its Hit window starts at startup position 0.5
- **THEN** it is rejected with an error naming the move and its Hit window start

#### Scenario: Zero-length active without a hit
- **WHEN** a move has 0 active frames and no Hit window
- **THEN** it is accepted

## ADDED Requirements

### Requirement: Windows follow phase length changes
When a phase's length changes, every point in that phase SHALL keep its position inside the phase, and every point in a later phase SHALL keep its position inside its own phase. A window therefore stays on the same part of the move's animation, and a move that was valid stays valid. This holds for windows and for the other positions that a capability authors as phase points.

#### Scenario: Faster startup
- **WHEN** a move with 12 startup and 11 active frames has a Hit window over its whole active phase, and its startup is changed to 8 frames
- **THEN** the Hit window resolves to frames 8–19, the move is still valid, and no other value had to change

#### Scenario: Faster recovery
- **WHEN** a move with 12 startup, 11 active and 40 recovery frames has a Chain window from active position 0 to recovery position 0.75, and its recovery is changed to 20 frames
- **THEN** the Chain window resolves to frames 12–38 instead of 12–53
