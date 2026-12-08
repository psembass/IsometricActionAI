# Spec Delta

## MODIFIED Requirements

### Requirement: Attack clips are replaceable and not tied to code
An orc's Attack state SHALL hold a plain animator Motion that can be swapped in the Animator window without changing any script or prefab. The orc's swing configuration SHALL reference the same clip and hold its phase markers, as defined in move-animation. Swapping the clip SHALL then need only those markers updated, and MUST NOT change the swing's timing. The orc's unused attack clips MUST stay available in its pack and be listed in the inspection report. Nothing SHALL refer to a clip by name from code.

#### Scenario: Swap the attack
- **WHEN** a different clip is dropped into an orc's Attack state, and the same clip and its markers are set in the orc's swing configuration
- **THEN** the orc plays that clip with its contact pose on the swing's first active frame, and its hit lands on the same frame as before

#### Scenario: Clip swapped without its markers
- **WHEN** a different clip is dropped into an orc's Attack state but its swing configuration still references the old clip
- **THEN** the swing's timing is unchanged and the new clip plays at the speeds fitted for the old one
