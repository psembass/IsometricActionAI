# Design

## D1. One player for the whole session
`MusicPlayer` creates itself from a `[RuntimeInitializeOnLoadMethod(BeforeSceneLoad)]` method: it loads `Resources/Music/MusicConfig`, makes a `GameObject` with `DontDestroyOnLoad` and its two sources. It schedules the music in its first `Update`, which runs after the first scene has loaded, and only once both clips report `Loaded`. Scheduling before the scene load made the intro miss its start time (the load took longer than the lead), so it started late and the loop overlapped its end. That method runs once per game launch (once per Play mode start in the editor), so a scene reload, Play again included, never makes a second player or restarts the music. No scene changes are needed, and every scene gets the music.

A static reference to the player is cleared on `SubsystemRegistration`, like the project's registries, so it works with domain reload off.

## D2. Gapless chaining
Two `AudioSource`s on the player: intro (`loop = false`) and loop (`loop = true`). Both are started with `PlayScheduled` on the DSP clock: the intro a short lead (0.1 s, tunable) from now, the loop at the intro's start plus the intro's exact length in samples (`samples / frequency`), as computed by `MusicSchedule`. Scheduling on the DSP clock is sample-accurate; switching in `Update` would leave a gap of up to a frame.

## D3. Plain C# rules
`MusicSchedule` (namespace `Game.Audio`) has no Unity dependency: `IntroLengthSeconds(samples, frequency)` and `LoopStartTime(introStart, samples, frequency)`. With no intro (0 samples) the loop starts at the intro start time.

## D2b. Loop start correction
Once the intro is heard (`timeSamples > 0`), the player measures where it really started (`dspTime - timeSamples / frequency`). If the loop's scheduled start is more than 50 ms from the intro's real end, it is moved there with `SetScheduledStartTime`. The check runs once, and not when the loop is due within 50 ms. 50 ms is above one audio buffer, the measurement's resolution. This covers a late start in a WebGL build or after a frame hitch.

## D4. Missing clips
The clips are not in Git. A missing config logs a warning and no player is made. A missing intro starts the loop straight away; a missing loop plays only the intro; both missing does nothing. No errors.

## D5. Import settings
Both clips: Load Type "Decompress On Load", so the length in samples and the loop point are exact. Preload Audio Data on.

## D6. WebGL
Browsers keep audio suspended until the first user input; Unity resumes it then. The DSP clock does not run while suspended, so in a WebGL build the music starts at the first click or key press, still intro then loop. WebGL re-encodes audio (AAC), which may add a few ms of silence at the loop point; not handled here.

## Defaults

| Value | Default |
|---|---|
| Volume | 0.5 |
| Schedule lead | 0.2 s |
