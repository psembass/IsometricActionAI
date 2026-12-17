using UnityEngine;

namespace Game.Audio
{
    /// <summary>
    /// Plays the intro once, then the loop forever, for the whole session. Made once on game load and kept across
    /// scene loads, so Play again never restarts the music. Both clips are scheduled on the DSP clock once the first
    /// scene has loaded (in a browser, once audio is unblocked), and the loop is moved to the intro's real end if the
    /// intro started late, so there is no gap and no overlap. In a WebGL player the original files play through
    /// <see cref="WebMusic"/> instead, with these sources as the fallback.
    /// </summary>
    public sealed class MusicPlayer : MonoBehaviour
    {
        // A loop start off by less than this is left alone: the measurement itself is only as fine as one audio buffer.
        private const double CorrectionThresholdSeconds = 0.05d;

        private static MusicPlayer instance;

        private MusicConfig config;
        private AudioSource introSource;
        private AudioSource loopSource;
        private bool scheduled;
        private bool loopStartSettled;
        private double loopStartTime;

        // WebGL: the original files are loading through WebMusic; the Unity sources wait as the fallback.
        private bool webMusicPending;

        // Static state survives when domain reload is off, so it is cleared on every Play mode start.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Clear()
        {
            instance = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void CreateOnGameLoad()
        {
            if (instance != null)
            {
                return;
            }

            var loaded = Resources.Load<MusicConfig>(MusicConfig.ResourcePath);
            if (loaded == null)
            {
                Debug.LogWarning($"MusicPlayer: no MusicConfig at Resources/{MusicConfig.ResourcePath}; no music.");
                return;
            }

            if (loaded.Intro == null && loaded.Loop == null)
            {
                // Expected on a clone without the owner's clips (they are not in Git).
                return;
            }

            var go = new GameObject(nameof(MusicPlayer));
            DontDestroyOnLoad(go);
            instance = go.AddComponent<MusicPlayer>();
            instance.Init(loaded);
        }

        private void Init(MusicConfig musicConfig)
        {
            config = musicConfig;
            if (config.Intro != null)
            {
                introSource = CreateSource(config.Intro, config.Volume, false);
                config.Intro.LoadAudioData();
            }

            if (config.Loop != null)
            {
                loopSource = CreateSource(config.Loop, config.Volume, true);
                config.Loop.LoadAudioData();
            }

            // In a browser, Unity's re-encoded audio adds silence at the seams; play the original files instead (D7).
            if (WebMusic.IsSupported)
            {
                string folder = Application.streamingAssetsPath + "/" + WebMusic.FolderName + "/";
                WebMusic.Load(
                    config.Intro != null ? folder + WebMusic.IntroFileName : string.Empty,
                    config.Loop != null ? folder + WebMusic.LoopFileName : string.Empty);
                webMusicPending = true;
            }
        }

        // Update first runs after the first scene has loaded, so its load time cannot make the intro miss its start.
        private void Update()
        {
            if (!scheduled && webMusicPending)
            {
                TryStartWebMusic();
                return;
            }

            if (!scheduled)
            {
                TrySchedule();
                return;
            }

            if (!loopStartSettled)
            {
                CorrectLoopStart();
            }
        }

        private void TryStartWebMusic()
        {
            switch (WebMusic.State)
            {
                case WebMusic.LoadState.Ready:
                    if (!WebAudioState.IsRunning)
                    {
                        return;
                    }

                    int rate = WebMusic.SampleRate;
                    double introStart = WebMusic.Now + config.ScheduleLeadSeconds;
                    double loopStart = MusicSchedule.LoopStartTime(introStart, WebMusic.IntroSamples, rate);
                    WebMusic.Start(introStart, loopStart, config.Volume);
                    webMusicPending = false;
                    scheduled = true;
                    loopStartSettled = true;
                    return;

                case WebMusic.LoadState.Failed:
                    Debug.LogWarning($"MusicPlayer: cannot play the original music files ({WebMusic.Error}); using Unity audio.");
                    webMusicPending = false;
                    return;

                default:
                    // Still loading.
                    return;
            }
        }

        private void TrySchedule()
        {
            if (!IsReady(config.Intro) || !IsReady(config.Loop))
            {
                return;
            }

            // In a browser, audio stays suspended until the first input while Unity's DSP clock keeps running;
            // music scheduled before then would start part-way through. Wait until audio really plays.
            if (!WebAudioState.IsRunning)
            {
                return;
            }

            double introStart = AudioSettings.dspTime + config.ScheduleLeadSeconds;
            loopStartTime = introStart;

            if (introSource != null)
            {
                introSource.PlayScheduled(introStart);
                loopStartTime = MusicSchedule.LoopStartTime(introStart, config.Intro.samples, config.Intro.frequency);
            }
            else
            {
                loopStartSettled = true;
            }

            if (loopSource != null)
            {
                loopSource.PlayScheduled(loopStartTime);
            }
            else
            {
                loopStartSettled = true;
            }

            scheduled = true;
        }

        // Once the intro is heard, measure where it really started and move the loop to its real end if needed.
        private void CorrectLoopStart()
        {
            double now = AudioSettings.dspTime;
            if (now >= loopStartTime - CorrectionThresholdSeconds)
            {
                // Too close to the loop's start to move it safely.
                loopStartSettled = true;
                return;
            }

            if (!introSource.isPlaying || introSource.timeSamples <= 0)
            {
                return;
            }

            double actualIntroStart = now - (double)introSource.timeSamples / config.Intro.frequency;
            double actualLoopStart = MusicSchedule.LoopStartTime(actualIntroStart, config.Intro.samples, config.Intro.frequency);
            if (System.Math.Abs(actualLoopStart - loopStartTime) > CorrectionThresholdSeconds)
            {
                loopSource.SetScheduledStartTime(actualLoopStart);
                loopStartTime = actualLoopStart;
            }

            loopStartSettled = true;
        }

        private static bool IsReady(AudioClip clip)
        {
            return clip == null || clip.loadState == AudioDataLoadState.Loaded;
        }

        private AudioSource CreateSource(AudioClip clip, float volume, bool loop)
        {
            var source = gameObject.AddComponent<AudioSource>();
            source.clip = clip;
            source.loop = loop;
            source.volume = volume;
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            source.ignoreListenerPause = true;
            return source;
        }

        private void OnDestroy()
        {
            if (instance == this)
            {
                instance = null;
            }
        }
    }
}
