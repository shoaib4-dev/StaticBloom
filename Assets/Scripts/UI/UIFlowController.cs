using UnityEngine;
using StaticBloom.Core;

namespace StaticBloom.UI
{
    public class UIFlowController : MonoBehaviour
    {
        public HUDController hud;
        public GameObject pausePanel;
        public ResultPanel resultPanel;

        private void OnEnable()
        {
            GameEvents.OnGameStateChanged += HandleGameStateChanged;
        }

        private void OnDisable()
        {
            GameEvents.OnGameStateChanged -= HandleGameStateChanged;
        }

        private void Start()
        {
            GameState initial = GameManager.Instance != null ? GameManager.Instance.CurrentState : GameState.Playing;
            HandleGameStateChanged(initial);
        }

        private void HandleGameStateChanged(GameState state)
        {
            if (pausePanel != null) pausePanel.SetActive(state == GameState.Paused);

            if (state == GameState.Victory)
            {
                resultPanel?.Show(true);
            }
            else if (state == GameState.GameOver)
            {
                resultPanel?.Show(false);
            }
            else if (resultPanel != null)
            {
                resultPanel.gameObject.SetActive(false);
            }
        }

        public void OnResumeClicked()
        {
            GameManager.Instance?.TogglePause();
        }

        public void OnRestartRoomClicked()
        {
            GameManager.Instance?.RetryCurrentRoom();
        }

        public void OnQuitToMenuClicked()
        {
            GameManager.Instance?.ReturnToMainMenu();
        }
    }
}
