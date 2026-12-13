using Game.Visuals;
using UnityEngine;

namespace Game.Enemies.Waves
{
    /// <summary>
    /// Designer-editable summon of wave enemies (Assets/Data/Waves/SummonConfig.asset): a circle appears where
    /// each enemy will stand, and the enemies appear once the summon time has passed.
    /// </summary>
    [CreateAssetMenu(menuName = "Game/Summon Config", fileName = "SummonConfig")]
    public sealed class SummonConfig : ScriptableObject
    {
        [Tooltip("Seconds from the wave start (circles appear) until its enemies appear. 0 = at once.")]
        [SerializeField, Min(0f)] private float summonTime = 0.8f;

        [Tooltip("Seconds a circle takes to fade out after its enemy appears.")]
        [SerializeField, Min(0f)] private float fadeTime = 0.4f;

        [Tooltip("Metres. Radius of the circle on the floor.")]
        [SerializeField, Min(0.01f)] private float circleRadius = 1f;

        [Tooltip("Prefab with a SummonCircle, built at radius 1 m.")]
        [SerializeField] private SummonCircle circlePrefab;

        public SummonCircle CirclePrefab => circlePrefab;

        public SummonTimings ToTimings() => new SummonTimings(summonTime, fadeTime, circleRadius);
    }
}
