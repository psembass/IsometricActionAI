## ADDED Requirements

### Requirement: Music starts on game load
Music SHALL start when the game loads, with no player action needed in the editor or a desktop build. It MUST NOT start again later in the same session.

#### Scenario: Launch
- **WHEN** the game is launched
- **THEN** the intro starts playing

### Requirement: Intro plays once, then the loop repeats forever
The intro SHALL play once. The loop SHALL start when the intro ends, with no audible gap, and repeat with no end.

#### Scenario: End of the intro
- **WHEN** the intro reaches its end
- **THEN** the loop starts on the next sample

#### Scenario: End of the loop
- **WHEN** the loop reaches its end
- **THEN** it starts again from its beginning, and the intro does not play again

### Requirement: Scene reloads do not touch the music
Play again, and any other scene load, MUST NOT stop, restart or duplicate the music.

#### Scenario: Play again during the loop
- **WHEN** the loop is playing and the player chooses Play again on the end screen
- **THEN** the music keeps playing from where it was, and only one copy is heard

#### Scenario: Play again during the intro
- **WHEN** the intro is playing and the scene reloads
- **THEN** the intro keeps playing and the loop still follows it

### Requirement: Missing clips do not break the game
The clips are not in the repository. When a clip or the config is missing, the game SHALL run without errors; a missing intro SHALL start the loop straight away.

#### Scenario: Fresh clone
- **WHEN** the project is opened without the music clips and Play is pressed
- **THEN** no music plays and no error is logged
