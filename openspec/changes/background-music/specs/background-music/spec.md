## ADDED Requirements

### Requirement: Music starts on game load
Music SHALL start when the game loads, with no player action needed in the editor or a desktop build. It MUST NOT start again later in the same session.

#### Scenario: Launch
- **WHEN** the game is launched
- **THEN** the intro starts playing

#### Scenario: Browser holds audio until the first input
- **WHEN** the game runs in a browser that keeps audio blocked until the first click or key press
- **THEN** the intro starts from its beginning at that input, and the loop follows its end with no overlap

### Requirement: Intro plays once, then the loop repeats forever
The intro SHALL play once. The loop SHALL start when the intro ends, with no audible gap, and repeat with no end.

#### Scenario: End of the intro
- **WHEN** the intro reaches its end
- **THEN** the loop starts on the next sample

#### Scenario: End of the loop
- **WHEN** the loop reaches its end
- **THEN** it starts again from its beginning, and the intro does not play again

### Requirement: Exact seams in a browser build
In a WebGL build the music SHALL be played from the original clip files, not from Unity's re-encoded audio, so the intro-to-loop seam and the loop's own repeat have no added silence. Volume, start timing and scene-reload behaviour SHALL be the same as in the editor.

#### Scenario: Intro to loop in the browser
- **WHEN** the intro reaches its end in a WebGL build
- **THEN** the loop's first sample follows the intro's last sample, with no silence between them

#### Scenario: Loop repeat in the browser
- **WHEN** the loop reaches its end in a WebGL build
- **THEN** its first sample follows its last sample, with no silence between them

#### Scenario: Original files cannot be played
- **WHEN** the browser cannot load or decode the original clip files
- **THEN** the music plays through Unity's audio as before, and one warning is logged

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
