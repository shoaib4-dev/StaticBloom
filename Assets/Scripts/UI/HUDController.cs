using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using StaticBloom.Core;
using StaticBloom.Data;

namespace StaticBloom.UI
{
    public class HUDController : MonoBehaviour
    {
        [Header("Top-Left Status Segments & Bars")]
        public List<Image> healthSegments = new List<Image>();
        public Text healthText;
        public List<Image> batterySegments = new List<Image>();
        public Text batteryText;
        public Image infectionFill;
        public Text infectionText;
        public Image dashFill;
        public Text dashLabel;
        public Image moodVignette;
        public Image dangerVignette;

        [Header("Top-Right Section Info")]
        public Text sectionText;
        public Text logsText;
        public Text timerText;

        [Header("Bottom-Center Target & Channel")]
        public GameObject targetInfoRoot;
        public Text targetNameText;
        public Text targetCostText;
        public GameObject channelBarRoot;
        public Image channelBarFill;
        public Text channelLabelText;

        [Header("Reactor & Toasts")]
        public GameObject reactorBarRoot;
        public Image reactorBarFill;
        public Text reactorLabelText;
        public Text allyTimersText;
        public GameObject toastPanel;
        public Text toastText;

        [Header("Data Log Card & Crosshair")]
        public GameObject logCardPanel;
        public Text logTitleText;
        public Text logBodyText;
        public RectTransform crosshairRect;
        public Image crosshairImage;

        private readonly List<IHackable> activeAllies = new List<IHackable>();
        private float targetHealthRatio = 1f;
        private float targetBatteryRatio = 1f;
        private float targetInfectionRatio = 0f;
        private float targetDashRatio = 1f;
        private float toastTimer;
        private float logCardTimer;
        private bool highDanger;
        private bool hasTargetHovered;

        private readonly Color colCyan = new Color(1.0f, 0.72f, 0.05f, 1f);     // Molten Gold (Suit Integrity)
        private readonly Color colAmber = new Color(0.98f, 0.86f, 0.45f, 1f);   // Warm Gold-Ivory (Battery)
        private readonly Color colMint = new Color(0.02f, 0.96f, 0.61f, 1f);    // Electric Jade (Hacked / Ready)
        private readonly Color colDimCell = new Color(0.11f, 0.09f, 0.14f, 0.85f);

        private void OnEnable()
        {
            GameEvents.OnHealthChanged += HandleHealthChanged;
            GameEvents.OnBatteryChanged += HandleBatteryChanged;
            GameEvents.OnInfectionChanged += HandleInfectionChanged;
            GameEvents.OnMachineHacked += HandleMachineHacked;
            GameEvents.OnMachineHackEnded += HandleMachineHackEnded;
            GameEvents.OnHackProgressChanged += HandleHackProgress;
            GameEvents.OnLogsCountChanged += HandleLogsChanged;
            GameEvents.OnDataLogCollected += HandleDataLogCollected;
            GameEvents.OnReactorShutdownProgress += HandleReactorProgress;
            GameEvents.OnToastMessage += ShowToast;
            GameEvents.OnTargetHovered += HandleTargetHovered;
            GameEvents.OnDashCooldownChanged += HandleDashCooldown;
        }

        private void OnDisable()
        {
            GameEvents.OnHealthChanged -= HandleHealthChanged;
            GameEvents.OnBatteryChanged -= HandleBatteryChanged;
            GameEvents.OnInfectionChanged -= HandleInfectionChanged;
            GameEvents.OnMachineHacked -= HandleMachineHacked;
            GameEvents.OnMachineHackEnded -= HandleMachineHackEnded;
            GameEvents.OnHackProgressChanged -= HandleHackProgress;
            GameEvents.OnLogsCountChanged -= HandleLogsChanged;
            GameEvents.OnDataLogCollected -= HandleDataLogCollected;
            GameEvents.OnReactorShutdownProgress -= HandleReactorProgress;
            GameEvents.OnToastMessage -= ShowToast;
            GameEvents.OnTargetHovered -= HandleTargetHovered;
            GameEvents.OnDashCooldownChanged -= HandleDashCooldown;
        }

        private void Start()
        {
            if (targetInfoRoot != null) targetInfoRoot.SetActive(false);
            if (channelBarRoot != null) channelBarRoot.SetActive(false);
            if (reactorBarRoot != null) reactorBarRoot.SetActive(false);
            if (toastPanel != null) toastPanel.SetActive(false);
            if (logCardPanel != null) logCardPanel.SetActive(false);
            if (dangerVignette != null) dangerVignette.color = new Color(0.88f, 0.14f, 0.22f, 0f);
            if (moodVignette != null) moodVignette.color = new Color(0.02f, 0.03f, 0.045f, 0.55f);

            RoomData room = GameManager.Instance != null ? GameManager.Instance.GetCurrentRoomData() : null;
            if (sectionText != null && room != null)
            {
                sectionText.text = $"{room.sectionCode}  ·  {room.roomName.ToUpper()}";
            }
            HandleLogsChanged(RunStats.CollectedLogIds.Count, 6);
        }

        private void Update()
        {
            if (infectionFill != null)
                infectionFill.fillAmount = Mathf.Lerp(infectionFill.fillAmount, targetInfectionRatio, Time.unscaledDeltaTime * 12f);
            if (dashFill != null)
                dashFill.fillAmount = Mathf.Lerp(dashFill.fillAmount, targetDashRatio, Time.unscaledDeltaTime * 16f);

            if (timerText != null)
            {
                int mins = Mathf.FloorToInt(RunStats.TotalElapsedTime / 60f);
                int secs = Mathf.FloorToInt(RunStats.TotalElapsedTime % 60f);
                timerText.text = $"{mins:00}:{secs:00}";
            }

            UpdateCrosshair();
            UpdateAllyList();

            if (toastTimer > 0f)
            {
                toastTimer -= Time.deltaTime;
                if (toastTimer <= 0f && toastPanel != null) toastPanel.SetActive(false);
            }

            if (logCardTimer > 0f)
            {
                logCardTimer -= Time.deltaTime;
                if (logCardTimer <= 0f && logCardPanel != null) logCardPanel.SetActive(false);
            }

            if (dangerVignette != null)
            {
                float targetAlpha = highDanger ? (0.32f + 0.18f * Mathf.Sin(Time.time * 5.8f)) : 0f;
                Color c = dangerVignette.color;
                c.a = Mathf.MoveTowards(c.a, targetAlpha, Time.deltaTime * 1.4f);
                dangerVignette.color = c;
            }
        }

        private void UpdateCrosshair()
        {
            if (crosshairRect == null) return;
            bool playing = GameManager.Instance == null || GameManager.Instance.CurrentState == GameState.Playing;
            crosshairRect.gameObject.SetActive(playing);
            if (!playing) return;

            crosshairRect.position = Input.mousePosition;
            if (crosshairImage != null)
            {
                Color targetCol = hasTargetHovered ? colMint : new Color(0.85f, 0.92f, 0.98f, 0.72f);
                crosshairImage.color = Color.Lerp(crosshairImage.color, targetCol, Time.unscaledDeltaTime * 18f);
                float targetScale = hasTargetHovered ? 1.18f : 0.92f;
                crosshairRect.localScale = Vector3.Lerp(crosshairRect.localScale, Vector3.one * targetScale, Time.unscaledDeltaTime * 16f);
            }
        }

        private void HandleHealthChanged(int cur, int max)
        {
            targetHealthRatio = max > 0 ? (float)cur / max : 0f;
            if (healthText != null) healthText.text = $"{cur}/{max}";
            Color activeCol = targetHealthRatio <= 0.3f ? new Color(0.95f, 0.25f, 0.32f, 1f) : colCyan;
            UpdateSegments(healthSegments, targetHealthRatio, activeCol);
            highDanger = targetHealthRatio <= 0.3f || targetInfectionRatio >= 0.7f;
        }

        private void HandleBatteryChanged(float cur, float max)
        {
            targetBatteryRatio = max > 0 ? cur / max : 0f;
            if (batteryText != null) batteryText.text = $"{Mathf.RoundToInt(cur)}%";
            UpdateSegments(batterySegments, targetBatteryRatio, colAmber);
        }

        private void UpdateSegments(List<Image> segs, float ratio, Color activeColor)
        {
            if (segs == null || segs.Count == 0) return;
            int litCount = Mathf.CeilToInt(ratio * segs.Count - 0.001f);
            for (int i = 0; i < segs.Count; i++)
            {
                if (segs[i] != null)
                    segs[i].color = (i < litCount) ? activeColor : colDimCell;
            }
        }

        private void HandleInfectionChanged(float cur, float max)
        {
            targetInfectionRatio = max > 0f ? cur / max : 0f;
            if (infectionText != null) infectionText.text = $"{Mathf.RoundToInt(cur)}%";
            if (infectionFill != null)
            {
                infectionFill.color = targetInfectionRatio >= 0.7f
                    ? new Color(1.0f, 0.16f, 0.43f, 1f)
                    : new Color(0.86f, 0.20f, 0.68f, 1f);
            }
            highDanger = targetHealthRatio <= 0.3f || targetInfectionRatio >= 0.7f;
        }

        private void HandleDashCooldown(float readyRatio)
        {
            targetDashRatio = Mathf.Clamp01(readyRatio);
            if (dashLabel != null)
            {
                dashLabel.text = readyRatio >= 0.99f ? "[SHIFT] THRUST DASH READY" : "[SHIFT] RECHARGING";
                dashLabel.color = readyRatio >= 0.99f ? colMint : new Color(0.55f, 0.64f, 0.72f, 1f);
            }
            if (dashFill != null)
            {
                dashFill.color = readyRatio >= 0.99f ? colMint : colCyan;
            }
        }

        private void HandleTargetHovered(IHackable target)
        {
            hasTargetHovered = target != null && target.CanHack();
            if (targetInfoRoot == null) return;

            bool channeling = channelBarRoot != null && channelBarRoot.activeSelf;
            if (!hasTargetHovered || channeling)
            {
                targetInfoRoot.SetActive(false);
                return;
            }

            targetInfoRoot.SetActive(true);
            if (targetNameText != null) targetNameText.text = $"TARGET: {target.DisplayName.ToUpper()}  [HOLD LMB / SPACE]";
            if (targetCostText != null) targetCostText.text = $"-{Mathf.RoundToInt(target.HackCost)}% BAT   |   +{Mathf.RoundToInt(target.InfectionGain)}% INF   |   {Mathf.RoundToInt(target.HackDuration)}s ALLY";
        }

        private void HandleHackProgress(float progress, string label)
        {
            if (channelBarRoot == null) return;
            if (progress < 0f)
            {
                channelBarRoot.SetActive(false);
                return;
            }
            if (targetInfoRoot != null) targetInfoRoot.SetActive(false);
            channelBarRoot.SetActive(true);
            if (channelBarFill != null) channelBarFill.fillAmount = Mathf.Clamp01(progress);
            if (channelLabelText != null) channelLabelText.text = $"OVERRIDING {label.ToUpper()}  {Mathf.RoundToInt(progress * 100f)}%";
        }

        private void HandleMachineHacked(IHackable target)
        {
            if (target != null && !activeAllies.Contains(target))
                activeAllies.Add(target);
        }

        private void HandleMachineHackEnded(IHackable target)
        {
            if (target != null) activeAllies.Remove(target);
        }

        private void UpdateAllyList()
        {
            if (allyTimersText == null) return;
            activeAllies.RemoveAll(a => a == null || !a.IsHacked || a.TargetTransform == null);
            if (activeAllies.Count == 0)
            {
                allyTimersText.text = "ACTIVE OVERRIDES: NONE";
                return;
            }

            System.Text.StringBuilder sb = new System.Text.StringBuilder();
            sb.Append("ACTIVE OVERRIDES\n");
            for (int i = 0; i < activeAllies.Count; i++)
            {
                var a = activeAllies[i];
                sb.Append($"{a.DisplayName.ToUpper()}  [{a.RemainingHackTime:0.0}s]\n");
            }
            allyTimersText.text = sb.ToString().TrimEnd();
        }

        private void HandleLogsChanged(int collected, int total)
        {
            if (logsText != null) logsText.text = $"LOGS {collected}/{total}";
        }

        private void HandleDataLogCollected(string title, string body)
        {
            if (logCardPanel == null) return;
            logCardPanel.SetActive(true);
            if (logTitleText != null) logTitleText.text = $"DECRYPTED LOG // {title.ToUpper()}";
            if (logBodyText != null) logBodyText.text = body;
            logCardTimer = 8.0f;
        }

        private void HandleReactorProgress(float progress)
        {
            if (reactorBarRoot == null) return;
            reactorBarRoot.SetActive(true);
            if (reactorBarFill != null) reactorBarFill.fillAmount = Mathf.Clamp01(progress);
            if (reactorLabelText != null)
                reactorLabelText.text = $"CORE SHUTDOWN SEQUENCE  {Mathf.RoundToInt(progress * 100f)}%";
        }

        public void ShowToast(string message)
        {
            if (toastPanel == null || toastText == null) return;
            toastPanel.SetActive(true);
            toastText.text = message;
            toastTimer = 3.6f;
        }

        public void DismissLogCard()
        {
            if (logCardPanel != null) logCardPanel.SetActive(false);
            logCardTimer = 0f;
        }
    }
}
