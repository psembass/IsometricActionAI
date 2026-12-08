# move-animation Specification

## Purpose

Defines how a move's animation follows its frame data: clips carry markers for where each phase starts, and each phase is played faster or slower so the clip's contact frame lands on the move's first active frame. Animation never sets the timing.

## Requirements

### Requirement: A move's animation is a sequence of clip segments with phase markers
Each animated move SHALL reference one or more clips, played in order as segments. Its animation data SHALL mark, in the clips' own source frames, where the startup, active and recovery phases start. The recovery spans from its marker to the end of the last segment. Markers MAY lie in any segment, and MAY be fractional source frames.

#### Scenario: Attack plus separate recovery clip
- **WHEN** a move uses a 0.375 s attack clip followed by a 0.917 s recovery clip, with the active marker in the attack clip
- **THEN** its startup plays from the start of the attack clip, and its recovery plays the rest of the attack clip and then the whole recovery clip

#### Scenario: Single clip with its own recovery
- **WHEN** a move uses one clip that contains its own recovery
- **THEN** all three phases play from that one clip, without restarting it

### Requirement: Each phase is played at the speed that fits its source span to its frame length
While a move runs, its animation SHALL play each phase's source span, from that phase's marker to the next phase's marker or the end of the last segment, in exactly that phase's authored length. The playback speed SHALL therefore change at phase boundaries. The first active frame SHALL show the clip's active (contact) marker pose.

#### Scenario: Contact frame lands on the first active frame
- **WHEN** a move has an 18-frame startup and its clip's active marker is at source time 0.2 s
- **THEN** the startup plays at speed 0.2 / 0.3 ≈ 0.67, and the contact pose is shown 0.3 s after the move starts

#### Scenario: Retiming does not change the clip
- **WHEN** a designer changes the move's startup from 18 to 12 frames and changes nothing else
- **THEN** the contact pose is shown 0.2 s after the move starts, and the active and recovery playback is unchanged

#### Scenario: Speed 1 when the data matches the clip
- **WHEN** every phase's source span already lasts as long as its authored length
- **THEN** the clip plays at speed 1 throughout

### Requirement: Data drives the animation, never the reverse
A move's phase lengths and windows SHALL come only from its move data. Changing a clip or its markers MUST NOT change when a phase starts, when a window opens, or how long the move lasts.

#### Scenario: Swap the clip
- **WHEN** a designer replaces a move's clip with a longer one and sets its markers
- **THEN** the move's hit window opens on the same frame as before and the new clip's contact pose is shown on that frame

### Requirement: Segments switch at their place in the move
When a move has several segments, the animation SHALL switch from one segment's animator state to the next at the moment the scaled playback reaches the end of the earlier segment, blended over the move's configured crossfade. If the move ends or is cancelled earlier, the later segments MUST NOT be shown.

#### Scenario: Chained attack skips the recovery clip
- **WHEN** a combo attack is chained into the next attack before its playback reaches the end of its attack clip
- **THEN** its recovery clip is never shown

### Requirement: Invalid animation markers are reported and fall back to speed 1
Markers SHALL be rejected when they are not in startup, active, recovery order, when one lies outside its segment's clip, or when a referenced clip is missing. A rejection MUST be logged once, naming the move and the field. The move then still runs on its frame data, and its animation plays the segments at speed 1.

#### Scenario: Markers out of order
- **WHEN** a move's active marker is at source frame 10 and its recovery marker at source frame 8
- **THEN** an error naming the move and its recovery marker is logged, the move keeps its frame timing, and its clips play at speed 1

#### Scenario: Missing clip
- **WHEN** a move's animation references no clip
- **THEN** an error naming the move is logged and the move still hits on its authored frames
