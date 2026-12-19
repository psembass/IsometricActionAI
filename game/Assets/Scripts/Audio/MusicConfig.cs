using UnityEngine;

namespace Game.Audio
{
    /// <summary>
    /// The game's music (Assets/Resources/Music/MusicConfig.asset): an intro played once, then a loop.
    /// The clips are the owner's and are not in Git; either may be missing, see <see cref="MusicPlayer"/>.
    /// </summary>
    [CreateAssetMenu(menuName = "Game/Music Config", fileName = "MusicConfig")]
    public sealed class MusicConfig : ScriptableObject
    {
        /// <summary>Path under a Resources folder that <see cref="MusicPlayer"/> loads at start-up.</summary>
        public const string ResourcePath = "Music/MusicConfig";

        [Tooltip("Played once on game load. May be empty: the loop then starts straight away.")]
        [SerializeField] private AudioClip intro;

        [Tooltip("Starts when the intro ends and repeats forever.")]
        [SerializeField] private AudioClip loop;

        [Tooltip("Music volume, 0 to 1.")]
        [Range(0f, 1f)]
        [SerializeField] private float volume = 0.5f;

        [Tooltip("Seconds between start-up and the first note, so both clips can be scheduled sample-accurately. Above 0.")]
        [SerializeField] private float scheduleLeadSeconds = 0.2f;

        public AudioClip Intro => intro;
        public AudioClip Loop => loop;
        public float Volume => volume;
        public float ScheduleLeadSeconds => Mathf.Max(0.01f, scheduleLeadSeconds);
    }
}
