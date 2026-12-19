## ADDED Requirements

### Requirement: The combo is a tree of normal and strong attacks
The player SHALL have two attack inputs, normal (N) and strong (S), and the shipped combo SHALL be a tree of moves:
- N1 to N4, the normal attacks;
- S, started from idle;
- NS, NNS and NNNS, the strong finishers after N1, N2 and N3.

Inside the Chain window of N1, N2 or N3, N starts the next normal attack and S starts that attack's finisher. In this spec, Attack1, Attack2 and Attack3 name N1, N2 and N3.

#### Scenario: Four normal attacks
- **WHEN** the player presses N once from idle and again inside each Chain window of N1, N2 and N3
- **THEN** N1, N2, N3 and N4 play back to back, and only N4's recovery plays

#### Scenario: Strong finisher after three normal attacks
- **WHEN** the player presses N, N, N and then S, each follow-up inside the previous attack's Chain window
- **THEN** N1, N2 and N3 play, then NNNS starts in the update of the S press

#### Scenario: Strong finisher after two normal attacks
- **WHEN** the player presses N, N, S inside the Chain windows
- **THEN** N1 and N2 play, then NNS starts

#### Scenario: Strong finisher after one normal attack
- **WHEN** the player presses N, then S inside N1's Chain window
- **THEN** N1 plays, then NS starts

#### Scenario: Strong attack from idle
- **WHEN** the player is idle and presses S
- **THEN** S starts in that update

### Requirement: N4 and every strong attack end the combo
N4, S, NS, NNS and NNNS SHALL be enders: they have no Chain window, and no press during them or their recovery starts another attack of the same combo. An ender's recovery SHALL always play to its end. A press of either button during an ender's recovery that is no more than the buffer duration before the recovery ends SHALL be remembered, and it starts that button's opening move (N1 or S) when the recovery ends. Earlier presses during an ender or its recovery MUST be ignored.

#### Scenario: Pressing through N4
- **WHEN** the player presses N and S repeatedly throughout N4 and the first half of its recovery
- **THEN** N4's recovery plays to its end and the player returns to idle

#### Scenario: Buffered restart after a strong finisher
- **WHEN** the buffer is 15 frames and the player presses N 10 frames before NNS's recovery ends
- **THEN** N1 starts the moment NNS's recovery ends

#### Scenario: Buffered strong restart
- **WHEN** the player presses S 5 frames before S's recovery ends
- **THEN** a new S starts the moment the recovery ends

### Requirement: A move may hit several times, each Hit window with its own hit values
A combo move SHALL be able to have several Hit windows, each with its own damage and hitbox. Each window opens and closes on the move's timeline by the same rules as a single hit window. A move whose number of Hit windows differs from its number of configured hit values MUST be rejected with an error naming the move. In the shipped tree, NNNS hits twice from one press, and NS hits in front of the player and then behind.

#### Scenario: Two hits from one press
- **WHEN** NNNS has Hit windows at frames 19–29 and 58–67 with 20 damage each, and the training dummy stays in front of the player throughout NNNS
- **THEN** the dummy takes 20 damage during frames 19–29 and another 20 during frames 58–67

#### Scenario: Front then back
- **WHEN** NS's first Hit window has a hitbox in front of the player and its second one behind, and one dummy stands in front and another behind
- **THEN** the front dummy is hit during the first window, and the back dummy during the second

#### Scenario: Hit values do not match the windows
- **WHEN** NNNS has two Hit windows but only one configured hit
- **THEN** an error naming NNNS is logged, and attack presses do nothing

### Requirement: A move may turn the player's facing when it ends
A combo move SHALL be able to turn the player's facing by a configured angle when it ends. The turn applies when the move's recovery ends, and when the move is ended earlier by a cancel, stun or death at or after a configured frame. It MUST NOT apply when the move ends before that frame. The turn is immediate. When the move ends through its recovery, the animation switches to idle or run with no crossfade. In the shipped tree, NS turns the facing 180° from its recovery start.

#### Scenario: NS leaves the player facing backward
- **WHEN** the player faces north and NS plays to the end of its recovery
- **THEN** the player faces south in that update, and the next attack is aimed south unless the player steers

#### Scenario: Cancelled before the turn frame
- **WHEN** the player dashes during NS's startup
- **THEN** the player's facing is not turned

#### Scenario: Cancelled after the turn frame
- **WHEN** the player dashes during NS's recovery
- **THEN** the facing turns 180° in that update, before the dash direction is applied

### Requirement: The old three-attack combo remains available as a fallback
The old combo configuration (`PlayerComboConfig`) SHALL remain usable. Assigned on the player instead of the tree configuration, it plays N1, N2 and N3 as Attack1, Attack2 and Attack3 with their old timing on the normal input. It has no strong attacks: S presses are ignored.

#### Scenario: Fallback assigned
- **WHEN** `PlayerComboConfig` is assigned on the player, and the player presses N three times inside the Chain windows and then S
- **THEN** Attack1, Attack2 and Attack3 play as before, and the S press does nothing

## MODIFIED Requirements

### Requirement: Every combo timing comes from one configuration asset
All combo timings SHALL be read from one designer-editable combo configuration on the player. The shipped configuration is the combo tree configuration `PlayerComboTreeConfig`. Each move is authored in 60 fps frames as defined in move-timing: every attack of the tree, the dash attack and the plunge. A move's configuration covers:
- its startup, active and recovery frames;
- its windows (Hit, Chain, Cancel and any others);
- its hitstop frames;
- its lunge distance and lunge frames;
- its stun frames;
- its knockback;
- its damage and hitbox for each Hit window;
- its end-of-move turn;
- its animation markers as defined in move-animation.

The configuration also holds the input buffer and the animation crossfades, in frames. These values MUST NOT be hard-coded.

#### Scenario: Changing a duration changes the timeline
- **WHEN** a designer changes N1's recovery from 47 to 30 frames and the player performs a single attack
- **THEN** the player returns to idle 30/60 s after N1's active phase ends

#### Scenario: Changing damage changes the hit
- **WHEN** a designer changes NNS's damage from 40 to 55 and NNS hits the training dummy
- **THEN** the dummy takes 55 damage

#### Scenario: Changing the dash attack's damage
- **WHEN** a designer changes the dash attack's damage from 20 to 35 and the dash attack hits the training dummy
- **THEN** the dummy takes 35 damage

#### Scenario: Changing the stun time
- **WHEN** a designer changes N1's stun from 30 to 42 frames and N1 hits an Orc Assassin
- **THEN** the Assassin is stunned for 0.7 s

#### Scenario: Missing configuration
- **WHEN** the player enters Play mode with no combo configuration assigned
- **THEN** an error naming the player object is logged to the console, and attack presses do nothing

### Requirement: Invalid configuration is rejected
A configuration SHALL be rejected when any move, including the dash attack and the plunge, breaks the move-timing validation rules, or when any of these hold:
- a move that can chain (N1, N2, N3, or Attack1 and Attack2 in the fallback) has no Chain window or more than one;
- a lunge lasts longer than its move's startup plus active frames;
- the buffer, a lunge distance, a lunge length, a stun length, a hitstop length, a knockback or a crossfade is negative;
- an end-of-move turn starts outside the move;
- a move's number of Hit windows differs from its number of configured hits;
- a configured hit of a Hit window has a damage below 1 or a hitbox size that is not greater than zero on every axis;
- a damage is negative.

A rejected configuration MUST be reported as an error naming the move and the invalid field, and attacks are disabled. Chain windows on enders are not checked.

#### Scenario: Window outside its attack and recovery
- **WHEN** N2's Chain window is configured to end at frame 70 while N2 lasts 64 frames
- **THEN** an error naming N2's Chain window end is logged, and attack presses do nothing

#### Scenario: Window reaching into the recovery is valid
- **WHEN** N2's Chain window is configured to end at frame 54, inside its recovery
- **THEN** the configuration is accepted

#### Scenario: Hit window past the attack's end
- **WHEN** N1's active phase is frames 12–22 and its Hit window is configured to end at frame 25
- **THEN** an error naming N1's Hit window end is logged, and attack presses do nothing

#### Scenario: Active hit with no damage
- **WHEN** N2 has a Hit window and its damage is 0
- **THEN** an error naming N2's damage is logged, and attack presses do nothing

#### Scenario: Empty hit window disables the hit
- **WHEN** N1 has no Hit window, no configured hits and damage 0
- **THEN** the configuration is accepted and N1 never hits anything

#### Scenario: Negative stun time
- **WHEN** NNS's stun is configured as -12 frames
- **THEN** an error naming NNS's stun is logged, and attack presses do nothing

#### Scenario: Zero stun time is valid
- **WHEN** N1's stun is configured as 0 frames
- **THEN** the configuration is accepted and N1 damages enemies without stunning them

#### Scenario: Chain move without a Chain window
- **WHEN** N3 has no Chain window
- **THEN** an error naming N3's Chain window is logged, and attack presses do nothing

#### Scenario: Ender's Chain window is not checked
- **WHEN** NNS has no Chain window
- **THEN** the configuration is accepted

### Requirement: An attack press from idle starts the first attack
When the player is idle and presses N, N1 SHALL start in the same update. When the player is idle and presses S, S SHALL start in the same update. Each press counts as one attack request, and holding a button MUST NOT produce further requests.

#### Scenario: First press
- **WHEN** the player is idle and presses N once
- **THEN** N1 starts immediately

#### Scenario: First strong press
- **WHEN** the player is idle and presses S once
- **THEN** S starts immediately

#### Scenario: Holding does not repeat
- **WHEN** the player presses N and keeps holding it for 3 seconds
- **THEN** only N1 plays, followed by its recovery and then idle

### Requirement: A press inside the chain window starts the next attack and cuts the recovery
An attack's chain window SHALL be measured from the start of that attack and MAY extend into its recovery. The next move MUST NOT start before the running attack's active phase ends. While N1, N2 or N3 or its recovery is active, a press inside its chain window SHALL start the move the tree gives for that button: during the recovery at once, stopping it; during the active phase when that phase ends, the last button pressed winning, and the recovery MUST NOT play.

#### Scenario: Chain from Attack1 to Attack2
- **WHEN** N1 has 12 startup and 11 active frames, and the player presses N 15 frames into N1, inside its Chain window
- **THEN** N2 starts at frame 23 of N1, when N1's active phase ends, and N1's recovery does not play

#### Scenario: Fast presses do not cut the active phase
- **WHEN** the player presses N three times quickly during N1's active phase, inside its Chain window
- **THEN** N2 starts only when N1's active phase ends, and N3 still needs its own press in N2's window or buffer

#### Scenario: Last button pressed during the active phase wins
- **WHEN** the player presses N and then S during N1's active phase, inside its Chain window
- **THEN** NS starts when N1's active phase ends

#### Scenario: Chain during the recovery
- **WHEN** the player presses N 30 frames after N1 started, which is inside its recovery and its Chain window
- **THEN** the recovery stops and N2 starts in that update

#### Scenario: Full three-hit chain
- **WHEN** the player presses N from idle and again inside N1's and N2's windows, and makes no further press
- **THEN** N1, N2 and N3 play back to back, and only N3's recovery plays

#### Scenario: Chain into a finisher during the recovery
- **WHEN** the player presses S 30 frames after N1 started, which is inside its recovery and its Chain window
- **THEN** the recovery stops and NS starts in that update

#### Scenario: Window opening during the recovery
- **WHEN** N1's chain window is configured to open at frame 36, and the player presses N at frame 27, which is inside the recovery and before the window
- **THEN** N2 starts at frame 36 of N1, cutting the recovery

### Requirement: A press just before the chain window is buffered
A press of either button made before an attack's chain window opens, but no more than the buffer duration before it, SHALL be remembered together with its button. The move the tree gives for that button starts at the moment the window opens, or when the attack's active phase ends if that is later. A remembered press is used at most once. A later press before the window opens replaces it, so the last button pressed wins.

#### Scenario: Early press within the buffer
- **WHEN** N1's Chain window opens at frame 36, the buffer is 15 frames, and the player presses N at frame 25
- **THEN** N2 starts at frame 36 of N1

#### Scenario: Early strong press within the buffer
- **WHEN** N2's Chain window opens at frame 30, the buffer is 15 frames, and the player presses S at frame 20
- **THEN** NNS starts at frame 30 of N2

#### Scenario: Several early presses chain only once
- **WHEN** the player presses N three times within the buffer before N1's window opens
- **THEN** only N2 starts when the window opens, and N3 still needs its own press in N2's window or buffer

#### Scenario: Last button wins
- **WHEN** the player presses N and then S, both within the buffer before N1's window opens
- **THEN** NS starts when the window opens

### Requirement: A press near the end of a recovery starts a new combo
After a chain move's chain window has closed, or during an ender's recovery, a press of either button made no more than the buffer duration before the recovery ends SHALL be remembered with its button. That button's opening move (N1 or S) starts when the recovery ends. Earlier presses after the window closed are ignored, and such a press MUST NOT shorten the recovery.

#### Scenario: Buffered restart
- **WHEN** N1's chain window has closed and the player presses N 6 frames before N1's recovery ends
- **THEN** N1 starts the moment the recovery ends

#### Scenario: Buffered strong restart after a chain move
- **WHEN** N2's chain window has closed and the player presses S 6 frames before N2's recovery ends
- **THEN** S starts the moment the recovery ends

#### Scenario: Early press after the window closed is ignored
- **WHEN** N1's chain window has closed and the player presses N once with more than the buffer duration of N1's recovery left
- **THEN** the full recovery plays and the player returns to idle with no new attack

### Requirement: A press during Attack3's recovery starts a new combo at once
Only in the fallback configuration, whose Attack3 is its last attack: a press made at any time during Attack3's recovery SHALL stop the recovery and start Attack1 in the same update. In the tree configuration this rule does not apply, and enders follow the ender rules.

#### Scenario: Cutting the final recovery
- **WHEN** the fallback configuration is assigned and the player presses N 18 frames into Attack3's recovery
- **THEN** the recovery stops and Attack1 starts in that update

#### Scenario: Tree enders are not cut
- **WHEN** the tree configuration is assigned and the player presses N 18 frames into N4's recovery, more than the buffer before its end
- **THEN** N4's recovery continues and no attack starts

### Requirement: Attack is bound on keyboard/mouse and gamepad
The normal attack input SHALL be triggered by the left mouse button and by the gamepad's West face button. Both MUST produce identical combo behavior. The strong attack input SHALL be triggered by the middle mouse button. The strong attack has no gamepad binding yet.

#### Scenario: Gamepad matches mouse
- **WHEN** the player performs the same normal-attack press timing once with the left mouse button and once with the gamepad West button
- **THEN** the same sequence of attacks and recoveries plays in both cases

#### Scenario: Middle click is the strong attack
- **WHEN** the player is idle and presses the middle mouse button
- **THEN** S starts

### Requirement: Each attack opens a hit window on its own timeline
Each of an attack's Hit windows SHALL open when the attack's elapsed time reaches the window's start frame and close at the window's end frame, both measured from the attack's start. A recovery never has an open hit window. The windows follow scaled game time and hitstop, so they do not open, close or expire while paused or in hitstop.

#### Scenario: Window opens and closes on time
- **WHEN** N1's Hit window is frames 12–23 and the player performs a single N1
- **THEN** N1's hit window is open from 12/60 s to 23/60 s into N1, and closed before and after

#### Scenario: Two windows on one timeline
- **WHEN** NNNS's Hit windows are frames 19–29 and 58–67
- **THEN** a window is open from 19/60 s to 29/60 s and from 58/60 s to 67/60 s into NNNS, and none between

#### Scenario: Window inside a long frame
- **WHEN** N1's Hit window is frames 12–23 and one update advances N1 from frame 10 to frame 25
- **THEN** N1's hit window counts as active during that update, and is closed at its end

#### Scenario: Paused while open
- **WHEN** N1's Hit window is frames 12–23, and game time is paused at frame 15 for 2 seconds and then resumed
- **THEN** the hit window stays open through the pause and closes 8 frames of game time after resuming

### Requirement: An attack press during a forward dash starts the dash attack
A normal attack press made during the movement of a Forward dash SHALL end the dash in that update and start the dash attack. A normal press during the movement of a Back, Left or Right dash, and a strong press during the movement of any dash, MUST be ignored and are not remembered. A press during any dash's recovery starts that button's opening move: N1 for N, S for S.

#### Scenario: Dash attack from a forward dash
- **WHEN** the player presses N 0.1 s into a Forward dash
- **THEN** the dash ends and the dash attack starts in that update

#### Scenario: Attack during a side dodge
- **WHEN** the player presses N 0.1 s into a Left dodge
- **THEN** no attack starts, and the dodge continues to its end and recovery

#### Scenario: Strong press during a forward dash
- **WHEN** the player presses S 0.1 s into a Forward dash
- **THEN** no attack starts, and the dash continues

#### Scenario: Attack during a forward dash's recovery
- **WHEN** a Forward dash lasts 0.3 s with a 0.15 s recovery, and the player presses N 0.35 s after it started
- **THEN** N1 starts, not the dash attack

#### Scenario: Strong attack during a dash's recovery
- **WHEN** the player presses S during a dash's recovery
- **THEN** S starts in that update

### Requirement: The dash attack does not chain, and its recovery can be cut by a new combo
The dash attack SHALL have no chain window: an attack press during it MUST NOT start N2, N3 or a finisher. A press of either button during its recovery SHALL cut the recovery and start that button's opening move (N1 or S) in that update, after which the normal combo rules apply. A press during the dash attack itself, before its recovery starts, MUST be ignored: it MUST NOT end the attack early and is not remembered. Without a press in the recovery, the recovery plays out in full and the player returns to idle. The plunge's recovery follows the same rule.

#### Scenario: Cutting the recovery
- **WHEN** the dash attack is in its recovery and the player presses N
- **THEN** the recovery ends and N1 starts in that update

#### Scenario: Cutting the recovery with a strong press
- **WHEN** the dash attack is in its recovery and the player presses S
- **THEN** the recovery ends and S starts in that update

#### Scenario: Pressing during the dash attack
- **WHEN** the player presses attack at any moment before the dash attack's recovery starts, even just before it ends
- **THEN** the press is ignored, the dash attack plays on into its recovery, and N1 does not start until a later press

#### Scenario: A combo after the dash attack
- **WHEN** the player cuts the dash attack's recovery with N1 and keeps pressing N in the chain windows
- **THEN** N2, N3 and N4 follow as in a normal combo

#### Scenario: Next press after the dash attack
- **WHEN** the dash attack's recovery has ended and the player presses N
- **THEN** N1 starts

### Requirement: Each combo attack is a move whose phases set the attack and recovery states
Every attack of the tree (N1–N4, S, NS, NNS, NNNS), the dash attack and the plunge SHALL each be a move as defined in move-timing. A combo attack state SHALL cover the move's startup and active phases, and its recovery state SHALL be the move's recovery phase. Chain, buffer and restart rules are measured on the move's frames, from its start.

#### Scenario: Attack3 recovery begins after its active phase
- **WHEN** N3 has 9 startup, 5 active and 36 recovery frames, its Chain window is frames 9–44, and the player presses N once at frame 20 of N3
- **THEN** the press falls in N3's recovery and inside its Chain window, so the recovery stops and N4 starts in that update

#### Scenario: NNS recovery begins after its active phase
- **WHEN** NNS has 39 startup, 10 active and 68 recovery frames and the player presses N once at frame 52 of NNS
- **THEN** the press falls in NNS's recovery, more than the buffer before its end, so it is ignored and the recovery continues

#### Scenario: Recovery length
- **WHEN** N1 has 12 startup, 11 active and 47 recovery frames and the player presses N once
- **THEN** the player returns to idle 70/60 s after the press

## REMOVED Requirements

### Requirement: The combo has at most three attacks
**Reason**: The tree has four normal attacks and strong finishers. Where a combo ends is now set by its enders.
**Migration**: See "N4 and every strong attack end the combo" and "The old three-attack combo remains available as a fallback".

### Requirement: An optional test combo set runs on its own input
**Reason**: The middle mouse button is now the strong attack of the one combo tree, so there is no second set.
**Migration**: `Player/TestAttack` is renamed `Player/StrongAttack`. The test configuration field is removed from the player.

### Requirement: The button that starts a combo picks its set
**Reason**: There are no combo sets any more. Both buttons drive the same tree, and within a combo each press picks its branch.
**Migration**: See "The combo is a tree of normal and strong attacks".

### Requirement: The dash attack and plunge always use the main set
**Reason**: There is only one configuration, so there is no set to choose.
**Migration**: The dash attack and plunge are moves of the player's one configuration. See "An attack press during a forward dash starts the dash attack".
