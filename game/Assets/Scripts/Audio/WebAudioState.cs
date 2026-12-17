#if UNITY_WEBGL && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

namespace Game.Audio
{
    /// <summary>
    /// Whether the browser lets audio play yet. In a WebGL player it asks the page's Web Audio context
    /// (WebAudioState.jslib); everywhere else audio is always running.
    /// </summary>
    public static class WebAudioState
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")]
        private static extern int WebAudioState_IsRunning();

        public static bool IsRunning => WebAudioState_IsRunning() != 0;
#else
        public static bool IsRunning => true;
#endif
    }
}
