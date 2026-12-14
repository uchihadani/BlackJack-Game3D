using TMPro;
using TwentyThree.Presentation.Player;
using UnityEngine;

namespace TwentyThree.Presentation.Interaction
{
    public sealed class InteractionPromptPresenter : MonoBehaviour
    {
        [SerializeField] private InteractionScanner scanner;
        [SerializeField] private TMP_Text promptLabel;
        [SerializeField] private PlayerModeController playerModes;
        [SerializeField] private GameObject crosshair;

        private void Awake()
        {
            if (scanner == null || promptLabel == null || playerModes == null || crosshair == null)
            {
                Debug.LogError("InteractionPromptPresenter is missing a required reference.", this);
                enabled = false;
            }
        }

        private void OnEnable()
        {
            scanner.PromptChanged += SetPrompt;
            playerModes.ModeChanged += OnModeChanged;
            OnModeChanged(playerModes.CurrentMode);
        }

        private void OnDisable()
        {
            if (scanner != null)
            {
                scanner.PromptChanged -= SetPrompt;
            }

            if (playerModes != null)
            {
                playerModes.ModeChanged -= OnModeChanged;
            }
        }

        private void OnModeChanged(PlayerControlMode mode)
        {
            bool exploring = mode == PlayerControlMode.Exploration;
            crosshair.SetActive(exploring);
            SetPrompt(exploring ? scanner.CurrentPrompt : string.Empty);
        }

        private void SetPrompt(string prompt)
        {
            promptLabel.text = prompt;
            promptLabel.gameObject.SetActive(!string.IsNullOrWhiteSpace(prompt));
        }
    }
}
