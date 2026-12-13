using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>Why the run ended. Picks the end screen's title.</summary>
    public enum EndScreenOutcome
    {
        GameOver,
        Victory,
    }

    /// <summary>
    /// Thin uGUI view of the run's end screen ("Game Over" or "Thank you for playing"). Awake hides the
    /// <c>panel</c> child until <see cref="Show"/>; if this object itself was left inactive in the scene,
    /// <see cref="Show"/> activates it first. The Play again label (a uGUI Button with an invisible box) and the
    /// <c>UI/Restart</c> action both call the handler given to <see cref="Show"/>, which decides whether
    /// it counts. Only the first <see cref="Show"/> of a run takes effect.
    /// </summary>
    public sealed class DeathPromptView : MonoBehaviour
    {
        /// <summary>Action path inside the actions asset. Bound to R and gamepad Start.</summary>
        private const string RestartActionPath = "UI/Restart";

        [Tooltip("The dimmed panel with title and Play again label. Inactive until the screen is shown.")]
        [SerializeField] private GameObject panel;

        [Tooltip("Title text; set to the outcome's title when shown.")]
        [SerializeField] private TMP_Text title;

        [Tooltip("The Play again button (text label, invisible box). It is selected when the screen is shown, so Submit works.")]
        [SerializeField] private Button restartButton;

        [Tooltip("Actions asset containing UI/Restart. Falls back to the project-wide actions when empty.")]
        [SerializeField] private InputActionAsset inputActions;

        [Tooltip("Title shown after the player died.")]
        [SerializeField] private string gameOverTitle = "Game Over";

        [Tooltip("Title shown after all waves were cleared.")]
        [SerializeField] private string victoryTitle = "Thank you for playing";

        private Action _restartHandler;
        private InputAction _restartAction;
        private bool _shown;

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

            enabled = false; // Update only runs while the screen is shown.
        }

        private void OnDestroy()
        {
            if (restartButton != null)
            {
                restartButton.onClick.RemoveListener(OnRestartPressed);
            }

            _restartAction?.Disable();
        }

        /// <summary>
        /// Shows the panel with the outcome's title, selects the button and enables the Restart action.
        /// Returns false and changes nothing when an end screen is already shown.
        /// </summary>
        public bool Show(EndScreenOutcome outcome, Action restartHandler)
        {
            if (_shown)
            {
                return false;
            }

            // The root may have been switched off in the editor (e.g. to preview the screen). Turning it on
            // runs Awake now, which hides the panel and wires input; the lines below then show the panel.
            if (!gameObject.activeSelf)
            {
                gameObject.SetActive(true);
            }

            _shown = true;
            _restartHandler = restartHandler;
            if (title != null)
            {
                title.text = outcome == EndScreenOutcome.Victory ? victoryTitle : gameOverTitle;
            }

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
            return true;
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
