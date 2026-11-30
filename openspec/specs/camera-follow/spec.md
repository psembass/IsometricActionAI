# camera-follow Specification

## Purpose

Defines how the gameplay camera tracks the player in the isometric view: it keeps a fixed angle, lets the player move inside a dead zone, catches up smoothly, leads in the running direction, never loses the player off screen, and stops at the level's edges.

Terms: the **view centre** is the ground point (at the player's ground height) shown at the centre of the screen. **Screen offset** is the player's distance from the view centre as seen on screen, given as a fraction of the view's width (horizontal) or height (vertical); 0.5 is the screen edge.

Scenario values below use these example settings: orthographic size 6.95 at 16:9, dead zone 0.1 by 0.1 (half-width by half-height, as screen offset), damping time 0.25 s, look-ahead 1.5 m at full speed with 0.5 s smoothing, hard limit 0.35 by 0.35, and level bounds matching the `FortArena` courtyard. Player speed is 6 m/s as in player-movement.

## Requirements

### Requirement: The camera keeps its isometric angle and size
The gameplay camera SHALL keep the rotation and orthographic size it was given in the scene for the whole session, and SHALL only translate. The yaw that camera-relative movement and dashes read therefore never changes during play.

#### Scenario: Rotation after running around
- **WHEN** the player runs around the courtyard for 30 s, dashing and jumping
- **THEN** the camera's rotation and orthographic size equal their values at scene start

### Requirement: The camera tracks the player's ground position, not its height
The camera SHALL follow the player's position on the ground plane only. Jumping, falling and landing MUST NOT move the camera up or down or shift the view.

#### Scenario: Jump in place
- **WHEN** the player stands still at the view centre and jumps
- **THEN** the camera does not move during the jump or the landing

#### Scenario: Jump while running
- **WHEN** the player jumps while running toward screen-right
- **THEN** the camera moves only as it would for the same horizontal run without a jump

### Requirement: Movement inside the dead zone does not move the camera
While the player's screen offset stays within the dead zone, and look-ahead has settled to zero, the camera SHALL NOT move.

#### Scenario: Attack lunges
- **WHEN** the player stands at the view centre and plays a full attack combo with its lunges
- **THEN** the camera does not move

#### Scenario: Short step
- **WHEN** the player is at the view centre and walks toward screen-right for 0.2 s, then stops
- **THEN** the camera does not move

#### Scenario: Dodge back and forth
- **WHEN** the player dashes 4 m toward screen-left and then 4 m back toward screen-right with no move input
- **THEN** once it has settled the player is inside the dead zone, and the camera has not travelled back to where it started (it stays near where the first dash left it, since the player is inside the dead zone again)

### Requirement: The camera catches up smoothly when the player leaves the dead zone
When the player's screen offset exceeds the dead zone, the camera SHALL move toward the position that brings the player back to the dead zone's edge, easing in and out over the configured damping time. It MUST NOT jump there in one update and MUST NOT overshoot.

#### Scenario: Running out of the dead zone
- **WHEN** the player runs steadily toward screen-right from the view centre
- **THEN** the camera starts moving once the player crosses the dead zone's edge, and keeps the player in view without moving past it

#### Scenario: Settling after a stop
- **WHEN** the player stops running outside the dead zone
- **THEN** the camera keeps easing until the player is back at the dead zone's edge, within 0.05 m after at most 1.5 s, without moving past that edge

#### Scenario: No snap on a dash
- **WHEN** the player dashes 4 m toward screen-right from the dead zone's edge
- **THEN** the camera does not move the full distance in the dash's first update, and reaches its new position over several updates

### Requirement: The camera leads in the direction the player runs
The camera SHALL shift the view ahead of the player along the player's horizontal movement direction, by the configured look-ahead distance at full speed and proportionally less at lower speed. The lead MUST change smoothly over the configured look-ahead smoothing time and SHALL ease back to zero when the player stops.

#### Scenario: Steady run
- **WHEN** the player has run toward screen-right at full speed for 3 s
- **THEN** the lead is 1.5 m toward screen-right (within 0.05 m), and the player sits that much closer to the view centre than in the same run with look-ahead 0 (within 0.1 m), so more ground is visible ahead of the player than without look-ahead

#### Scenario: Reversing
- **WHEN** the player runs toward screen-right for 3 s and then reverses toward screen-left
- **THEN** the lead swings over to screen-left gradually instead of flipping in one update

#### Scenario: Stopping
- **WHEN** the player stops after a steady run
- **THEN** the lead returns to zero within 2 s

#### Scenario: Look-ahead off
- **WHEN** the look-ahead distance is configured as 0
- **THEN** the camera behaves as if there were no look-ahead

### Requirement: The player never leaves the hard limit
Whatever the damping and look-ahead are doing, the player's screen offset SHALL NOT exceed the configured hard limit in either axis at the end of any update, except where the level bounds stop the camera.

#### Scenario: Dash away from the camera
- **WHEN** the player dashes 4 m toward screen-down while already at the dead zone's lower edge
- **THEN** the player's vertical screen offset stays within 0.35 during and after the dash

#### Scenario: Long run toward a corner
- **WHEN** the player runs diagonally toward screen-up-right for 5 s in open floor
- **THEN** the player's screen offset never exceeds 0.35 in either axis

### Requirement: The camera stays within the level bounds
The view centre SHALL stay inside the configured level bounds, a rectangle on the ground plane. When following the player would take it outside, the camera SHALL stop at the boundary and the player moves off-centre instead. Level bounds take priority over the dead zone, look-ahead and hard limit.

#### Scenario: Walking into a wall
- **WHEN** the player walks to the courtyard's east wall
- **THEN** the camera stops moving east once the view centre reaches the bounds, and the player keeps walking toward the screen edge until the wall stops it

#### Scenario: Leaving the wall
- **WHEN** the player walks away from that wall toward the courtyard centre
- **THEN** the camera does not move until the normal follow rules call for it

### Requirement: The camera starts framed on the player
When the scene starts, the camera SHALL be placed with the player at the view centre, clamped to the level bounds, in the first rendered frame, with no glide from its position in the scene file.

#### Scenario: Scene start
- **WHEN** `FortArena` enters Play mode with the camera saved far from the player
- **THEN** the first rendered frame shows the player at the view centre, or as close as the level bounds allow

### Requirement: The camera follows with game time
The camera's damping and look-ahead SHALL advance only with scaled game time, and the camera SHALL take the player's position from the same frame, after the player has moved, so that a player running at constant speed outside the dead zone holds a steady screen position.

#### Scenario: Paused game
- **WHEN** game time is paused while the camera is catching up
- **THEN** the camera does not move until game time resumes, and then continues from where it stopped

#### Scenario: Steady run
- **WHEN** the player runs at constant speed toward screen-right after the camera has settled into following
- **THEN** the player's screen position changes by less than 0.005 of the view width from one frame to the next

### Requirement: The camera keeps following after the player dies
The camera SHALL keep applying these rules after the player dies, so a player that dies airborne and falls stays framed, and the camera comes to rest once the player does.

#### Scenario: Death mid-run
- **WHEN** the player dies while running toward screen-right with the camera following
- **THEN** the camera eases to a stop with the player inside the dead zone or at its edge

### Requirement: Camera tuning comes from a designer-editable configuration
Dead zone size, damping time, look-ahead distance and smoothing, hard limit and level bounds SHALL come from designer-editable configuration and MUST NOT be hard-coded. A missing configuration or missing player reference MUST log an error naming the camera object, and the camera then stays where it is in the scene.

#### Scenario: Larger dead zone
- **WHEN** a designer changes the horizontal dead zone from 0.1 to 0.2 and the player walks toward screen-right from the view centre
- **THEN** the camera starts moving later, once the player's horizontal screen offset passes 0.2

#### Scenario: Missing configuration
- **WHEN** `FortArena` enters Play mode with no camera configuration assigned
- **THEN** an error naming the camera object is logged, the camera stays where it was saved, and the player can still move and fight

### Requirement: Invalid camera tuning is rejected
The configuration SHALL be rejected when the damping time or look-ahead smoothing is not greater than zero, the look-ahead distance is negative, a dead zone size is negative, a hard limit is not greater than its dead zone size or is 0.5 or more, or the level bounds have zero or negative size. A rejected configuration MUST log an error naming the invalid field, and the camera then stays where it is.

#### Scenario: Hard limit inside the dead zone
- **WHEN** the hard limit is configured as 0.05 with a dead zone of 0.1
- **THEN** an error naming the hard limit is logged, and the camera does not follow

#### Scenario: Zero damping
- **WHEN** the damping time is configured as 0
- **THEN** an error naming the damping time is logged, and the camera does not follow
