using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using StaticBloom.Core;

namespace StaticBloom.UI
{
    public class LostScreen : MonoBehaviour
    {
        private const string BestKey = "StaticBloom.BestScore";
        private static readonly Color Red = new Color(0.95f, 0.36f, 0.4f);
        private static readonly Color Green = new Color(0.62f, 0.86f, 0.35f);
        private static readonly Color Purple = new Color(0.36f, 0.16f, 0.45f);
        private static readonly Vector2 MedalPos = new Vector2(-480f, 90f);

        private static readonly string[] Quotes =
        {
            "Every great agent has fallen once. Reboot, breathe, and try again.",
            "The core won this round. It does not get the next one.",
            "A glitch is not the end. It is the game telling you where to improve.",
            "Defeat is just data. Read it, learn from it, hack the next attempt.",
            "The lab still needs you, Agent Ghost. Get back up."
        };

        private GameObject root, buttons;
        private RectTransform halo, medal, titleRT;
        private Text title, subtitle, stats, score, best, badge, quote;
        private bool shown;
        private float clock;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Spawn()
        {
            if (FindObjectOfType<LostScreen>() != null) return;
            var c = UiKit.MakeCanvas("LostUI", 700);
            c.gameObject.AddComponent<LostScreen>();
        }

        private void Awake()
        {
            root = UiKit.Box(transform, "Root", Vector2.zero, Vector2.zero, new Color(0.05f, 0.02f, 0.06f, 1f)).gameObject;
            var rr = (RectTransform)root.transform;
            rr.anchorMin = Vector2.zero;
            rr.anchorMax = Vector2.one;
            rr.offsetMin = rr.offsetMax = Vector2.zero;
            root.GetComponent<Image>().raycastTarget = true;

            halo = (RectTransform)UiKit.Box(root.transform, "Halo", MedalPos, new Vector2(430, 430), new Color(0.9f, 0.2f, 0.3f, 0.10f), UiKit.Circle()).transform;
            UiKit.Box(root.transform, "HaloOuter", MedalPos, new Vector2(510, 510), new Color(0.9f, 0.2f, 0.3f, 0.05f), UiKit.Circle());

            var medalGo = new GameObject("Medal", typeof(RectTransform));
            medalGo.transform.SetParent(root.transform, false);
            medal = (RectTransform)medalGo.transform;
            medal.anchoredPosition = MedalPos;
            var ribL = UiKit.Box(medal, "RibbonL", new Vector2(-50, 175), new Vector2(84, 230), new Color(0.35f, 0.1f, 0.16f));
            ribL.transform.localRotation = Quaternion.Euler(0, 0, 14f);
            var ribR = UiKit.Box(medal, "RibbonR", new Vector2(50, 175), new Vector2(84, 230), new Color(0.25f, 0.07f, 0.12f));
            ribR.transform.localRotation = Quaternion.Euler(0, 0, -14f);
            UiKit.Box(medal, "Outer", Vector2.zero, new Vector2(250, 250), new Color(0.22f, 0.2f, 0.28f), UiKit.Circle());
            UiKit.Box(medal, "Ring", Vector2.zero, new Vector2(224, 224), new Color(0.42f, 0.4f, 0.5f), UiKit.Circle());
            UiKit.Box(medal, "Inner", Vector2.zero, new Vector2(192, 192), new Color(0.13f, 0.1f, 0.18f), UiKit.Circle());
            var x1 = UiKit.Box(medal, "X1", Vector2.zero, new Vector2(120, 20), Red);
            x1.transform.localRotation = Quaternion.Euler(0, 0, 45f);
            var x2 = UiKit.Box(medal, "X2", Vector2.zero, new Vector2(120, 20), Red);
            x2.transform.localRotation = Quaternion.Euler(0, 0, -45f);

            UiKit.Box(medal, "BadgeBorder", new Vector2(0, -215), new Vector2(264, 64), Red);
            UiKit.Box(medal, "BadgeFill", new Vector2(0, -215), new Vector2(258, 58), new Color(0.12f, 0.07f, 0.2f));
            badge = UiKit.Label(medal, "Badge", new Vector2(0, -215), new Vector2(258, 58), 30, Red, "");

            UiKit.Box(root.transform, "CardBorder", new Vector2(330, 40), new Vector2(1008, 648), Purple);
            UiKit.Box(root.transform, "Card", new Vector2(330, 40), new Vector2(1000, 640), new Color(0.07f, 0.045f, 0.13f, 1f));
            UiKit.Box(root.transform, "CardAccent", new Vector2(330, 357), new Vector2(1000, 6), Red);

            title = UiKit.Label(root.transform, "Title", new Vector2(330, 290), new Vector2(900, 130), 96, Red, "YOU LOST");
            titleRT = (RectTransform)title.transform;
            subtitle = UiKit.Label(root.transform, "Subtitle", new Vector2(330, 212), new Vector2(900, 44), 26, new Color(1f, 0.7f, 0.72f), "", FontStyle.Normal);
            UiKit.Box(root.transform, "Divider", new Vector2(330, 172), new Vector2(840, 3), Purple);
            stats = UiKit.Label(root.transform, "Stats", new Vector2(330, 40), new Vector2(760, 250), 36, Color.white, "",
                FontStyle.Normal, TextAnchor.UpperLeft);
            stats.lineSpacing = 1.3f;
            UiKit.Box(root.transform, "Divider2", new Vector2(330, -100), new Vector2(840, 3), Purple);
            score = UiKit.Label(root.transform, "Score", new Vector2(330, -155), new Vector2(900, 80), 54, new Color(1f, 0.78f, 0.15f), "");
            best = UiKit.Label(root.transform, "Best", new Vector2(330, -222), new Vector2(900, 50), 28, Green, "", FontStyle.Normal);
            quote = UiKit.Label(root.transform, "Quote", new Vector2(0, -350), new Vector2(1500, 80), 30, new Color(0.9f, 0.85f, 1f, 0f), "", FontStyle.Italic);

            var bGo = new GameObject("Buttons", typeof(RectTransform));
            bGo.transform.SetParent(root.transform, false);
            buttons = bGo;
            UiKit.MakeButton(bGo.transform, "RESTART GAME", new Vector2(-190, -450), new Vector2(320, 76), () =>
            {
                Time.timeScale = 1f;
                Hide();
                RunStats.ResetRun(0);
                GameManager.Instance.LoadRoomAtIndex(0);
            });
            UiKit.MakeButton(bGo.transform, "MAIN MENU", new Vector2(190, -450), new Vector2(320, 76), () =>
            {
                Time.timeScale = 1f;
                Hide();
                GameManager.Instance.ReturnToMainMenu();
            });

            root.SetActive(false);
        }

        private static bool IsLastRoom(GameManager gm)
        {
            var cat = gm.roomCatalog;
            return cat != null && cat.IsLastRoom(RunStats.CurrentRoomIndex);
        }

        private void Update()
        {
            var gm = GameManager.Instance;
            if (gm == null) return;
            bool over = gm.CurrentState == GameState.GameOver;
            if (over && !shown && IsLastRoom(gm)) Show();
            else if (!over && shown) Hide();
            if (!shown) return;

            clock += Time.unscaledDeltaTime;
            halo.localScale = Vector3.one * (1f + 0.04f * Mathf.Sin(clock * 2f));
            title.color = Color.Lerp(Red, new Color(1f, 0.6f, 0.62f), 0.5f + 0.5f * Mathf.Sin(clock * 3f));
        }

        private void Show()
        {
            shown = true;
            clock = 0f;
            root.SetActive(true);
            StopAllCoroutines();
            StartCoroutine(Sequence());
        }

        private void Hide()
        {
            StopAllCoroutines();
            shown = false;
            if (root != null) root.SetActive(false);
        }

        private static float EaseBack(float x)
        {
            const float c1 = 1.70158f;
            const float c3 = c1 + 1f;
            return 1f + c3 * Mathf.Pow(x - 1f, 3f) + c1 * Mathf.Pow(x - 1f, 2f);
        }

        private IEnumerator Pop(Transform tr, float dur)
        {
            float t = 0f;
            while (t < dur)
            {
                t += Time.unscaledDeltaTime;
                tr.localScale = Vector3.one * EaseBack(Mathf.Clamp01(t / dur));
                yield return null;
            }
            tr.localScale = Vector3.one;
        }

        private void Tick()
        {
            if (AudioManager.Instance != null) AudioManager.Instance.PlayUiClick();
        }

        private IEnumerator Sequence()
        {
            int finalScore = RunStats.FinalScore;
            int bestScore = PlayerPrefs.GetInt(BestKey, 0);
            int sec = Mathf.RoundToInt(RunStats.TotalElapsedTime);
            bool infected = RunStats.DeathCause != null && RunStats.DeathCause.Contains("SPORE");
            string[] lines =
            {
                "Time:  " + (sec / 60) + "m " + (sec % 60) + "s",
                "Machines Hacked:  " + RunStats.TotalHacksPerformed,
                "Health Lost:  " + RunStats.TotalDamageTaken,
                "Highest Infection:  " + Mathf.RoundToInt(RunStats.PeakInfection) + "%",
                "Secret Files:  " + RunStats.CollectedLogIds.Count + " / 6"
            };

            medal.localScale = Vector3.zero;
            titleRT.localScale = Vector3.zero;
            subtitle.text = "";
            stats.text = "";
            score.text = "";
            best.text = "";
            badge.text = "";
            quote.text = "\"" + Quotes[Random.Range(0, Quotes.Length)] + "\"";
            quote.color = new Color(0.9f, 0.85f, 1f, 0f);
            buttons.SetActive(false);

            yield return new WaitForSecondsRealtime(0.25f);
            yield return Pop(medal, 0.6f);
            badge.text = "FINAL SECTOR";
            Tick();
            yield return Pop(titleRT, 0.4f);
            subtitle.text = infected ? "INFECTION REACHED 100%" : "YOUR HEALTH REACHED 0";
            yield return new WaitForSecondsRealtime(0.3f);

            for (int k = 1; k <= lines.Length; k++)
            {
                stats.text = string.Join("\n", lines, 0, k);
                Tick();
                yield return new WaitForSecondsRealtime(0.3f);
            }

            float t = 0f;
            while (t < 1.0f)
            {
                t += Time.unscaledDeltaTime;
                float e = 1f - Mathf.Pow(1f - Mathf.Clamp01(t / 1.0f), 3f);
                score.text = "YOUR SCORE:  " + Mathf.RoundToInt(finalScore * e);
                yield return null;
            }
            score.text = "YOUR SCORE:  " + finalScore;
            best.text = "BEST SCORE:  " + Mathf.Max(bestScore, 0);
            yield return new WaitForSecondsRealtime(0.3f);

            t = 0f;
            while (t < 0.6f)
            {
                t += Time.unscaledDeltaTime;
                quote.color = new Color(0.9f, 0.85f, 1f, Mathf.Clamp01(t / 0.6f));
                yield return null;
            }
            buttons.SetActive(true);
        }
    }
}

