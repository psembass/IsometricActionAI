using UnityEngine;
using UnityEngine.InputSystem;

namespace Game.Combat
{
    /// <summary>
    /// Turns the phase debug view on and off with Debug/TogglePhaseView (F3). It does nothing in release
    /// builds. The class and its fields exist there too, so scenes and prefabs have no missing script.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PhaseDebugToggle : MonoBehaviour
    {
        private const string ToggleActionPath = "Debug/TogglePhaseView";

        [Tooltip("Actions asset containing Debug/TogglePhaseView. Falls back to the project-wide actions when empty.")]
        [SerializeField] private InputActionAsset inputActions;

        /// <summary>True while the view is on. Always false in release builds.</summary>
        public static bool IsOn { get; private set; }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        private InputAction _action;

        private void Awake()
        {
            IsOn = false;
            InputActionAsset asset = inputActions != null ? inputActions : InputSystem.actions;
            _action = asset != null ? asset.FindAction(ToggleActionPath, throwIfNotFound: false) : null;
            if (_action == null)
            {
                Debug.LogError($"{nameof(PhaseDebugToggle)}: action '{ToggleActionPath}' was not found.", this);
                enabled = false;
            }
        }

        private void OnEnable()
        {
            _action?.Enable();
        }

        private void Update()
        {
            if (_action.WasPressedThisFrame())
            {
                IsOn = !IsOn;
            }
        }

        private void OnDestroy()
        {
            IsOn = false;
        }
#endif
    }
}
