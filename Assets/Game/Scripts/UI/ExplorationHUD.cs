using UnityEngine;
using UnityEngine.InputSystem;

namespace HollowHalls
{
    public sealed class ExplorationHUD : MonoBehaviour
    {
        [SerializeField] FirstPersonMotor player;
        [SerializeField] GameObject pausePanel;

        public void Configure(FirstPersonMotor motor, GameObject panel)
        {
            player = motor;
            pausePanel = panel;
        }

        void Update()
        {
            if (player == null || pausePanel == null) return;
            pausePanel.SetActive(player.Paused);
            if (player.Paused && Keyboard.current != null && Keyboard.current.enterKey.wasPressedThisFrame)
                player.SetPaused(false);
        }
    }
}
