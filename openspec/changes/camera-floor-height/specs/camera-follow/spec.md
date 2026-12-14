# Spec Delta

## RENAMED Requirements

- FROM: `### Requirement: The camera tracks the player's ground position, not its height`
- TO: `### Requirement: The camera follows the player's floor height, not jumps`

## MODIFIED Requirements

### Requirement: The camera follows the player's floor height, not jumps
The camera SHALL follow the player's position on the ground plane, with the view height following the player's floor height:
- **Floor height:** the player's height when last standing on the ground; it holds while they are airborne.
- **View height:** the height of the view centre's plane.

When the floor height changes, the view height SHALL ease to it over the floor height smoothing time, never jumping there in one update and never passing it. Jumping, falling and landing on the same floor MUST NOT move the camera up or down or shift the view.

#### Scenario: Jump in place
- **WHEN** the player stands still at the view centre and jumps
- **THEN** the camera does not move during the jump or the landing

#### Scenario: Jump while running
- **WHEN** the player jumps while running toward screen-right
- **THEN** the camera moves only as it would for the same horizontal run without a jump

#### Scenario: Climbing stairs
- **WHEN** the player runs at full speed up a staircase onto a floor 3 m higher
- **THEN** the view height rises with the player, and once the player has stood on the upper floor for 1 s it is that floor's height, within 0.05 m

#### Scenario: Landing on another floor
- **WHEN** the player is on a floor at height 0 and then stands on a floor at height 3 m, with no updates in between
- **THEN** the view height does not reach 3 m in the first update, and reaches it within 0.05 m after at most 1 s, without passing it

#### Scenario: Flat level
- **WHEN** the player runs, dashes, jumps and plunges around the `FortArena` courtyard
- **THEN** the view height never changes

### Requirement: The player never leaves the hard limit
Whatever the damping and look-ahead are doing, the player's screen offset SHALL NOT exceed the configured hard limit in either axis at the end of any update. There are two exceptions:
- where the level bounds stop the camera;
- while the view height is easing to a new floor height. Then the vertical offset MAY exceed the limit by the screen distance between the two heights.

#### Scenario: Dash away from the camera
- **WHEN** the player dashes 4 m toward screen-down while already at the dead zone's lower edge
- **THEN** the player's vertical screen offset stays within 0.35 during and after the dash

#### Scenario: Long run toward a corner
- **WHEN** the player runs diagonally toward screen-up-right for 5 s in open floor
- **THEN** the player's screen offset never exceeds 0.35 in either axis

#### Scenario: Running up stairs
- **WHEN** the player runs at full speed up a 27° staircase
- **THEN** the player's vertical screen offset never exceeds 0.35 by more than 0.05

### Requirement: Camera tuning comes from a designer-editable configuration
Dead zone size, damping time, look-ahead distance and smoothing, hard limit, floor height smoothing and level bounds SHALL come from designer-editable configuration and MUST NOT be hard-coded. A missing configuration or missing player reference MUST log an error naming the camera object, and the camera then stays where it is in the scene.

#### Scenario: Larger dead zone
- **WHEN** a designer changes the horizontal dead zone from 0.1 to 0.2 and the player walks toward screen-right from the view centre
- **THEN** the camera starts moving later, once the player's horizontal screen offset passes 0.2

#### Scenario: Slower floor height
- **WHEN** a designer changes the floor height smoothing from 0.2 s to 0.5 s and the player climbs a staircase
- **THEN** the view height lags further behind the player's floor height, and still settles on the upper floor

#### Scenario: Missing configuration
- **WHEN** `FortArena` enters Play mode with no camera configuration assigned
- **THEN** an error naming the camera object is logged, the camera stays where it was saved, and the player can still move and fight

### Requirement: Invalid camera tuning is rejected
The configuration SHALL be rejected when:
- the damping time, look-ahead smoothing or floor height smoothing is not greater than zero;
- the look-ahead distance is negative;
- a dead zone size is negative;
- a hard limit is not greater than its dead zone size, or is 0.5 or more;
- the level bounds have zero or negative size.

A rejected configuration MUST log an error naming the invalid field, and the camera then stays where it is.

#### Scenario: Hard limit inside the dead zone
- **WHEN** the hard limit is configured as 0.05 with a dead zone of 0.1
- **THEN** an error naming the hard limit is logged, and the camera does not follow

#### Scenario: Zero damping
- **WHEN** the damping time is configured as 0
- **THEN** an error naming the damping time is logged, and the camera does not follow

#### Scenario: Zero floor height smoothing
- **WHEN** the floor height smoothing is configured as 0
- **THEN** an error naming the floor height smoothing is logged, and the camera does not follow

## ADDED Requirements

### Requirement: Without grounded state the camera keeps its starting height
If the player has no source of grounded state, the camera MUST log one error naming the camera object. It SHALL then keep the view height it had at scene start and follow on the ground plane as before.

#### Scenario: Player without grounded state
- **WHEN** Play mode starts with a player that has no grounded state
- **THEN** one error naming the camera object is logged, the camera follows the player's ground position, and its view height never changes
