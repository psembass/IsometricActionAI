using System;
using UnityEngine;

namespace Game.Visuals
{
    /// <summary>
    /// Event channel asset between whatever wants the screen to shake (hits on prefab
    /// enemies, the player) and the camera that shakes. Neither side references the other.
    /// </summary>
    [CreateAssetMenu(menuName = "Game/Visuals/Camera Shake Channel", fileName = "CameraShakeChannel")]
    public sealed class CameraShakeChannel : ScriptableObject
    {
        /// <summary>Raised with the trauma to add (0..1).</summary>
        public event Action<float> Raised;

        public void Raise(float trauma) => Raised?.Invoke(trauma);
    }
}
