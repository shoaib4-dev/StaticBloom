using UnityEngine;
using UnityEngine.UI;
using StaticBloom.Core;

namespace StaticBloom.UI
{
    public class ResultPanel : MonoBehaviour
    {
        public Text headerText;
        public Text subheaderText;
        public Text statsText;
        public Text ratingBadgeText;
        public Button retryButton;
        public Button mainMenuButton;

        private bool isVictoryState;

        public void Show(bool victory)
        {
            isVictoryState = victory;
            gameObject.SetActive(true);

            if (retryButton != null)
            {
                Text btnLabel = retryButton.GetComponentInChildren<Text>();
                if (btnLabel != null) btnLabel.text = victory ? "PLAY AGAIN" : "RETRY SECTION";
            }

            if (headerText != null)
            {
                headerText.text = victory ? "CORE REACTOR SHUT DOWN" : "SIGNAL LOST";
                headerText.color = victory
                    ? new Color(0.18f, 0.92f, 0.65f, 1f)
                    : new Color(0.95f, 0.28f, 0.34f, 1f);
            }

            if (subheaderText != null)
            {
                subheaderText.text = victory
                    ? "MT. KESTREL GRID ISOLATED. SPORE CONTAINMENT CONFIRMED."
                    : (string.IsNullOrEmpty(RunStats.DeathCause) ? "ENGINEER INCAPACITATED" : RunStats.DeathCause);
            }

            if (statsText != null)
            {
                int mins = Mathf.FloorToInt(RunStats.TotalElapsedTime / 60f);
                int secs = Mathf.FloorToInt(RunStats.TotalElapsedTime % 60f);
                statsText.text =
                    $"MISSION TIME:      {mins:00}:{secs:00}\n" +
                    $"PEAK INFECTION:    {Mathf.RoundToInt(RunStats.PeakInfection)}%\n" +
                    $"SYSTEMS OVERRIDDEN:{RunStats.TotalHacksPerformed}\n" +
                    $"DATA LOGS:         {RunStats.CollectedLogIds.Count} / 6\n" +
                    $"FINAL SCORE:       {RunStats.FinalScore}";
            }

            if (ratingBadgeText != null)
            {
                ratingBadgeText.text = RunStats.FinalRating;
            }
        }

        public void OnRetryClicked()
        {
            if (isVictoryState)
                GameManager.Instance?.StartNewRun(0);
            else
                GameManager.Instance?.RetryCurrentRoom();
        }

        public void OnMainMenuClicked()
        {
            GameManager.Instance?.ReturnToMainMenu();
        }
    }
}
