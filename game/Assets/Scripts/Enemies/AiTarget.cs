using UnityEngine;

namespace Game.Enemies
{
    /// <summary>Marker on the object enemies chase (the Player). Registers itself while enabled.</summary>
    [DisallowMultipleComponent]
    public sealed class AiTarget : MonoBehaviour
    {
        private void OnEnable() => AiTargetRegistry.Register(transform);

        private void OnDisable() => AiTargetRegistry.Unregister(transform);
    }
}
