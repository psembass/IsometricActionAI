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
Browsers keep audio suspended until the first user input; Unity resumes it then. Measured in a build: Unity's DSP clock keeps running while the browser's audio is suspended, and on resume Unity starts a scheduled sound part-way through to catch up (after a 10 s wait the intro began 9.5 s in). The correction in D2b then misread the intro's start and moved the loop 4 s early, so it overlapped the intro.

So in a WebGL build the player does not schedule until the browser's audio context reports `running`. A small `.jslib` (`WebAudioState`) reads Unity's own `WEBAudio.audioContext.state`; outside a WebGL player it always reports running. The music then starts from the intro's beginning at the first click or key press, and D2b finds the loop on time. When audio is allowed from the start, it is already running and nothing changes. Measured: decoded intro ends 3 ms before the loop's scheduled start, which is not audible; not handled here.

## D7. Exact seams in the browser
Measured in a build: WebGL re-encodes the clips as AAC. The decoded clips start with 448 samples (~10 ms) of silence where the original has sound and end with padding (intro +638 samples, loop +432), and Unity reports the padded length. The loop came in ~25 ms after the intro's last note; the loop's own repeat has a similar hole. Fixing the schedule alone (D2b-style) cannot bring back the 10 ms the encoding removed, so the browser build plays the original files instead.

- **Files.** A post-build step (editor only, WebGL target) copies the two clips the `MusicConfig` points at, unchanged, to `StreamingAssets/Music/intro.ogg` and `loop.ogg` in the build output. Nothing new goes into `Assets/`, so nothing new to keep out of Git. A missing clip is skipped and logged as a warning at build time.
- **Playback.** A `.jslib` (`WebMusic`) fetches both files from `Application.streamingAssetsPath` and decodes them with `decodeAudioData` on Unity's own `WEBAudio.audioContext`, so browser unblocking and tab suspend behave as for Unity's audio. Once both are decoded and the context is running (D6), it starts the intro a lead from now and the loop at the intro's start plus its decoded duration, through one gain node set to the config volume. The loop uses Web Audio's own `loop` with `loopStart = 0` and `loopEnd` = its duration: sample-exact repeats.
- **C# side.** `MusicPlayer` on WebGL asks `WebMusic` to load, polls its state each `Update` (loading / ready / failed) and starts it once (no callbacks into C#). Editor and desktop keep D1–D2b unchanged. `MusicSchedule` stays the only place for the timing rule; the `.jslib` gets the lead from C#.
- **Fallback.** If a file is missing, fails to load or fails to decode (for example an old Safari without Ogg Vorbis), `WebMusic` reports failed, one warning is logged and the player falls back to the Unity `AudioSource` path (D1–D2b, D6).
- **Scene reloads.** Playback lives in the page, outside the scene, and the player still starts it only once per session.
- **Cost.** The Unity clips stay in the build for the fallback (their AAC copies), plus the original files (4.4 MB: intro 0.8 MB, loop 3.6 MB). The original files are as public as the music already is in the build.

Open for the owner: the file names and folder under `StreamingAssets`, and whether to drop the fallback to save the AAC copies' size.

## Defaults

| Value | Default |
|---|---|
| Volume | 0.5 |
| Schedule lead | 0.2 s |
