using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>
    /// Thin uGUI view of the "You died" prompt. This component sits on an always-active object so its
    /// Awake runs; the <c>panel</c> child is hidden until <see cref="Show"/>. The Restart button and the
    /// <c>UI/Restart</c> action both call the one restart handler, which decides whether it counts.
    /// </summary>
    public sealed class DeathPromptView : MonoBehaviour
    {
        /// <summary>Action path inside the actions asset. Bound to R and gamepad Start.</summary>
        private const string RestartActionPath = "UI/Restart";

        [Tooltip("The dimmed panel with title and button. Inactive until the prompt is shown.")]
        [SerializeField] private GameObject panel;

        [Tooltip("The Restart button. It is selected when the prompt is shown, so Submit works.")]
        [SerializeField] private Button restartButton;

        [Tooltip("Actions asset containing UI/Restart. Falls back to the project-wide actions when empty.")]
        [SerializeField] private InputActionAsset inputActions;

        private Action _restartHandler;
        private InputAction _restartAction;
        private bool _shown;

        /// <summary>Sets the callback for the button and the Restart action. Set by PlayerDeath.</summary>
        public void SetRestartHandler(Action handler) => _restartHandler = handler;

        private void Awake()
        {
            if (panel != null)
            {
                panel.SetActive(false);
            }

            if (restartButton != null)
            {
                restartButton.onClick.AddListener(OnRestartPressed);
            }

            InputActionAsset asset = inputActions != null ? inputActions : InputSystem.actions;
            _restartAction = asset != null ? asset.FindAction(RestartActionPath, throwIfNotFound: false) : null;
            if (_restartAction == null)
            {
                Debug.LogError($"{nameof(DeathPromptView)}: action '{RestartActionPath}' was not found, so only the button can restart.", this);
            }

            enabled = false; // Update only runs while the prompt is shown.
        }

        private void OnDestroy()
        {
            if (restartButton != null)
            {
                restartButton.onClick.RemoveListener(OnRestartPressed);
            }

            _restartAction?.Disable();
        }

        /// <summary>Shows the panel, selects the button and enables the Restart action.</summary>
        public void Show()
        {
            if (_shown)
            {
                return;
            }

            _shown = true;
            if (panel != null)
            {
                panel.SetActive(true);
            }

            if (restartButton != null && EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(restartButton.gameObject);
            }

            _restartAction?.Enable();
            enabled = true;
        }

        private void Update()
        {
            if (_restartAction != null && _restartAction.WasPressedThisFrame())
            {
                OnRestartPressed();
            }
        }

        private void OnRestartPressed() => _restartHandler?.Invoke();
    }
}
