using UnityEngine;
using UnityEngine.UI;
using StaticBloom.Core;
using StaticBloom.Data;

namespace StaticBloom.UI
{
    public class MainMenuController : MonoBehaviour
    {
        [Header("Panels")]
        public GameObject mainButtonsPanel;
        public GameObject sectionSelectPanel;
        public GameObject settingsPanel;
        public GameObject archivePanel;

        [Header("Archive Info")]
        public Text archiveBodyText;

        private void Start()
        {
            ShowHome();
        }

        public void ShowHome()
        {
            if (mainButtonsPanel != null) mainButtonsPanel.SetActive(true);
            if (sectionSelectPanel != null) sectionSelectPanel.SetActive(false);
            if (settingsPanel != null) settingsPanel.SetActive(false);
            if (archivePanel != null) archivePanel.SetActive(false);
        }

        public void OnDeployClicked()
        {
            AudioManager.Instance?.PlayUiClick();
            GameManager.Instance?.StartNewRun(0);
        }

        public void OnOpenSectionSelect()
        {
            AudioManager.Instance?.PlayUiClick();
            if (mainButtonsPanel != null) mainButtonsPanel.SetActive(false);
            if (sectionSelectPanel != null) sectionSelectPanel.SetActive(true);
        }

        public void OnSelectSection(int index)
        {
            AudioManager.Instance?.PlayUiClick();
            GameManager.Instance?.StartNewRun(index);
        }

        public void OnOpenSettings()
        {
            AudioManager.Instance?.PlayUiClick();
            if (mainButtonsPanel != null) mainButtonsPanel.SetActive(false);
            if (settingsPanel != null) settingsPanel.SetActive(true);
        }

        public void OnOpenArchive()
        {
            AudioManager.Instance?.PlayUiClick();
            if (mainButtonsPanel != null) mainButtonsPanel.SetActive(false);
            if (archivePanel != null) archivePanel.SetActive(true);

            if (archiveBodyText != null && GameManager.Instance != null && GameManager.Instance.roomCatalog != null)
            {
                System.Text.StringBuilder sb = new System.Text.StringBuilder();
                RoomCatalog cat = GameManager.Instance.roomCatalog;
                for (int i = 0; i < cat.Count; i++)
                {
                    var room = cat.GetRoom(i);
                    if (room == null || room.dataLogs == null) continue;
                    foreach (var log in room.dataLogs)
                    {
                        bool unlocked = RunStats.CollectedLogIds.Contains(log.logId);
                        sb.AppendLine($"[{room.sectionCode}] {log.title.ToUpper()}");
                        sb.AppendLine(unlocked ? log.body : "ENCRYPTED — RECOVER DATA SLATE IN SECTOR TO DECRYPT.");
                        sb.AppendLine();
                    }
                }
                archiveBodyText.text = sb.ToString();
            }
        }

        public void OnQuitClicked()
        {
            AudioManager.Instance?.PlayUiClick();
            Application.Quit();
        }
    }
}
