#if UNITY_WEBGL && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

namespace Game.Audio
{
    /// <summary>
    /// Plays the original music files through the browser's Web Audio in a WebGL player (WebMusic.jslib), so the
    /// intro-to-loop seam and the loop's repeat are sample-exact. Unity's WebGL audio is re-encoded and adds silence at
    /// both. Outside a WebGL player <see cref="IsSupported"/> is false and nothing here does anything.
    /// </summary>
    public static class WebMusic
    {
        /// <summary>Folder under StreamingAssets in the build output that the post-build step copies the clips to.</summary>
        public const string FolderName = "Music";
        public const string IntroFileName = "intro.ogg";
        public const string LoopFileName = "loop.ogg";

        public enum LoadState
        {
            Idle = 0,
            Loading = 1,
            Ready = 2,
            Failed = 3,
        }

#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")] private static extern void WebMusic_Load(string introUrl, string loopUrl);
        [DllImport("__Internal")] private static extern int WebMusic_State();
        [DllImport("__Internal")] private static extern string WebMusic_Error();
        [DllImport("__Internal")] private static extern double WebMusic_Now();
        [DllImport("__Internal")] private static extern int WebMusic_SampleRate();
        [DllImport("__Internal")] private static extern int WebMusic_Samples(int clip);
        [DllImport("__Internal")] private static extern void WebMusic_Start(double introStart, double loopStart, float volume);

        public static bool IsSupported => true;

        /// <summary>Starts fetching and decoding. An empty URL means that clip is not used.</summary>
        public static void Load(string introUrl, string loopUrl) => WebMusic_Load(introUrl ?? string.Empty, loopUrl ?? string.Empty);

        public static LoadState State => (LoadState)WebMusic_State();

        /// <summary>Why loading failed; empty otherwise.</summary>
        public static string Error => WebMusic_Error();

        /// <summary>Current time of the page's audio clock, in seconds.</summary>
        public static double Now => WebMusic_Now();

        /// <summary>Sample rate of the decoded clips (the audio clock's rate).</summary>
        public static int SampleRate => WebMusic_SampleRate();

        /// <summary>Decoded length in samples; 0 for a clip that is not used.</summary>
        public static int IntroSamples => WebMusic_Samples(0);
        public static int LoopSamples => WebMusic_Samples(1);

        /// <summary>Starts the intro at <paramref name="introStart"/> and the looping loop at <paramref name="loopStart"/>, on the page's audio clock. Only the first call does anything.</summary>
        public static void Start(double introStart, double loopStart, float volume) => WebMusic_Start(introStart, loopStart, volume);
#else
        public static bool IsSupported => false;

        public static void Load(string introUrl, string loopUrl)
        {
        }

        public static LoadState State => LoadState.Idle;
        public static string Error => string.Empty;
        public static double Now => 0d;
        public static int SampleRate => 0;
        public static int IntroSamples => 0;
        public static int LoopSamples => 0;

        public static void Start(double introStart, double loopStart, float volume)
        {
        }
#endif
    }
}
