using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using StaticBloom.Core;

namespace StaticBloom.UI
{
    public class VictoryScreen : MonoBehaviour
    {
        private const string BestKey = "StaticBloom.BestScore";
        private const int ConfettiCount = 50;
        private const int SparkleCount = 8;
        private static readonly Color Gold = new Color(1f, 0.78f, 0.15f);
        private static readonly Color Green = new Color(0.62f, 0.86f, 0.35f);
        private static readonly Color Purple = new Color(0.36f, 0.16f, 0.45f);
        private static readonly Vector2 MedalPos = new Vector2(-480f, 90f);
        private static readonly Color[] Palette =
        {
            new Color(1f, 0.78f, 0.15f), new Color(0.62f, 0.86f, 0.35f),
            new Color(0.9f, 0.3f, 0.45f), new Color(0.55f, 0.35f, 0.9f), Color.white
        };

        private static readonly string[] Quotes =
        {
            "Every machine you turned was a door someone said could never open.",
            "Legends are not born in the lab. They are hacked into existence, one brave click at a time.",
            "The virus had a plan. You had a better one.",
            "Silence the core, wake the hero. Today, that was you.",
            "Fear was just static. You tuned it out and took the win."
        };

        private GameObject root, buttons;
        private RectTransform halo, medal, titleRT;
        private Text title, subtitle, stats, score, best, rank, quote;
        private readonly Image[] sparkles = new Image[SparkleCount];
        private readonly float[] sparkPhase = new float[SparkleCount];
        private readonly Image[] confetti = new Image[ConfettiCount];
        private readonly Vector2[] cPos = new Vector2[ConfettiCount];
        private readonly float[] cFall = new float[ConfettiCount];
        private readonly float[] cRot = new float[ConfettiCount];
        private readonly float[] cSpin = new float[ConfettiCount];
        private readonly float[] cPhase = new float[ConfettiCount];
        private int knownBest;
        private bool shown;
        private float clock;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Spawn()
        {
            if (FindObjectOfType<VictoryScreen>() != null) return;
            var c = UiKit.MakeCanvas("VictoryUI", 700);
            c.gameObject.AddComponent<VictoryScreen>();
        }

        private void Awake()
        {
            root = UiKit.Box(transform, "Root", Vector2.zero, Vector2.zero, new Color(0.04f, 0.025f, 0.09f, 1f)).gameObject;
            var rr = (RectTransform)root.transform;
            rr.anchorMin = Vector2.zero;
            rr.anchorMax = Vector2.one;
            rr.offsetMin = rr.offsetMax = Vector2.zero;
            root.GetComponent<Image>().raycastTarget = true;

            halo = (RectTransform)UiKit.Box(root.transform, "Halo", MedalPos, new Vector2(430, 430), new Color(1f, 0.75f, 0.2f, 0.10f), UiKit.Circle()).transform;
            UiKit.Box(root.transform, "HaloOuter", MedalPos, new Vector2(510, 510), new Color(1f, 0.75f, 0.2f, 0.05f), UiKit.Circle());

            for (int i = 0; i < ConfettiCount; i++)
            {
                confetti[i] = UiKit.Box(root.transform, "Confetti" + i, Vector2.zero,
                    new Vector2(Random.Range(10f, 18f), Random.Range(7f, 11f)), Palette[Random.Range(0, Palette.Length)]);
                cFall[i] = Random.Range(120f, 280f);
                cRot[i] = Random.Range(0f, 360f);
                cSpin[i] = Random.Range(-200f, 200f);
                cPhase[i] = Random.Range(0f, 6.28f);
            }

            var medalGo = new GameObject("Medal", typeof(RectTransform));
            medalGo.transform.SetParent(root.transform, false);
            medal = (RectTransform)medalGo.transform;
            medal.anchoredPosition = MedalPos;
            var ribL = UiKit.Box(medal, "RibbonL", new Vector2(-50, 175), new Vector2(84, 230), new Color(0.85f, 0.2f, 0.3f));
            ribL.transform.localRotation = Quaternion.Euler(0, 0, 14f);
            var ribR = UiKit.Box(medal, "RibbonR", new Vector2(50, 175), new Vector2(84, 230), new Color(0.65f, 0.12f, 0.25f));
            ribR.transform.localRotation = Quaternion.Euler(0, 0, -14f);
            UiKit.Box(medal, "Outer", Vector2.zero, new Vector2(250, 250), new Color(0.72f, 0.46f, 0.04f), UiKit.Circle());
            UiKit.Box(medal, "Ring", Vector2.zero, new Vector2(224, 224), Gold, UiKit.Circle());
            UiKit.Box(medal, "Inner", Vector2.zero, new Vector2(192, 192), new Color(1f, 0.92f, 0.5f), UiKit.Circle());
            UiKit.Box(medal, "Core", Vector2.zero, new Vector2(160, 160), new Color(0.9f, 0.62f, 0.08f), UiKit.Circle());
            UiKit.Box(medal, "StarDark", Vector2.zero, new Vector2(124, 124), new Color(0.7f, 0.42f, 0.03f), UiKit.Star());
            UiKit.Box(medal, "Star", Vector2.zero, new Vector2(100, 100), new Color(1f, 0.88f, 0.35f), UiKit.Star());

            var badgeBorder = UiKit.Box(medal, "BadgeBorder", new Vector2(0, -215), new Vector2(264, 64), Gold);
            UiKit.Box(medal, "Badge", new Vector2(0, -215), new Vector2(258, 58), new Color(0.12f, 0.07f, 0.2f));
            rank = UiKit.Label(medal, "Rank", new Vector2(0, -215), new Vector2(258, 58), 34, Gold, "");

            for (int i = 0; i < SparkleCount; i++)
            {
                float ang = Mathf.PI * Random.Range(-0.1f, 1.1f);
                float rad = Random.Range(175f, 250f);
                float s = Random.Range(18f, 34f);
                sparkles[i] = UiKit.Box(root.transform, "Sparkle" + i, MedalPos + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * rad,
                    new Vector2(s, s), i % 2 == 0 ? Color.white : Gold, UiKit.Star());
                sparkPhase[i] = Random.Range(0f, 6.28f);
            }

            UiKit.Box(root.transform, "CardBorder", new Vector2(330, 40), new Vector2(1008, 648), Purple);
            UiKit.Box(root.transform, "Card", new Vector2(330, 40), new Vector2(1000, 640), new Color(0.07f, 0.045f, 0.13f, 1f));
            UiKit.Box(root.transform, "CardAccent", new Vector2(330, 357), new Vector2(1000, 6), Green);

            title = UiKit.Label(root.transform, "Title", new Vector2(330, 290), new Vector2(900, 130), 96, Gold, "YOU WON!");
            titleRT = (RectTransform)title.transform;
            subtitle = UiKit.Label(root.transform, "Subtitle", new Vector2(330, 212), new Vector2(900, 44), 26, Green, "", FontStyle.Normal);
            UiKit.Box(root.transform, "Divider", new Vector2(330, 172), new Vector2(840, 3), Purple);
            stats = UiKit.Label(root.transform, "Stats", new Vector2(330, 40), new Vector2(760, 250), 36, Color.white, "",
                FontStyle.Normal, TextAnchor.UpperLeft);
            stats.lineSpacing = 1.3f;
            UiKit.Box(root.transform, "Divider2", new Vector2(330, -100), new Vector2(840, 3), Purple);
            score = UiKit.Label(root.transform, "Score", new Vector2(330, -155), new Vector2(900, 80), 54, Gold, "");
            best = UiKit.Label(root.transform, "Best", new Vector2(330, -222), new Vector2(900, 50), 28, Green, "", FontStyle.Normal);
            quote = UiKit.Label(root.transform, "Quote", new Vector2(0, -350), new Vector2(1500, 80), 30, new Color(0.9f, 0.85f, 1f, 0f), "", FontStyle.Italic);

            var bGo = new GameObject("Buttons", typeof(RectTransform));
            bGo.transform.SetParent(root.transform, false);
            buttons = bGo;
            UiKit.MakeButton(bGo.transform, "PLAY AGAIN", new Vector2(-190, -450), new Vector2(320, 76), () =>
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

        private void Update()
        {
            var gm = GameManager.Instance;
            if (gm == null) return;
            bool won = gm.CurrentState == GameState.Victory;
            if (!won && gm.CurrentState != GameState.GameOver) knownBest = PlayerPrefs.GetInt(BestKey, 0);
            if (won && !shown) Show();
            else if (!won && shown) Hide();
            if (!shown) return;

            float dt = Time.unscaledDeltaTime;
            clock += dt;
            halo.localScale = Vector3.one * (1f + 0.04f * Mathf.Sin(clock * 2f));

            for (int i = 0; i < SparkleCount; i++)
            {
                float s = 0.5f + 0.5f * Mathf.Abs(Mathf.Sin(clock * 2.5f + sparkPhase[i]));
                sparkles[i].transform.localScale = Vector3.one * s;
            }

            bool spawnMore = clock < 5f;
            for (int i = 0; i < ConfettiCount; i++)
            {
                if (!confetti[i].gameObject.activeSelf) continue;
                var p = cPos[i];
                p.y -= cFall[i] * dt;
                p.x += Mathf.Sin(clock * 2f + cPhase[i]) * 50f * dt;
                if (p.y < -580f)
                {
                    if (spawnMore)
                    {
                        p.y = 600f + Random.Range(0f, 150f);
                        p.x = Random.Range(-980f, 980f);
                    }
                    else confetti[i].gameObject.SetActive(false);
                }
                cPos[i] = p;
                cRot[i] += cSpin[i] * dt;
                var rt = (RectTransform)confetti[i].transform;
                rt.anchoredPosition = p;
                rt.localRotation = Quaternion.Euler(0, 0, cRot[i]);
                rt.localScale = new Vector3(Mathf.Cos(clock * 3f + cPhase[i]), 1f, 1f);
            }
        }

        private void Show()
        {
            shown = true;
            clock = 0f;
            for (int i = 0; i < ConfettiCount; i++)
            {
                cPos[i] = new Vector2(Random.Range(-980f, 980f), Random.Range(560f, 1300f));
                confetti[i].gameObject.SetActive(true);
            }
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

        private void Sfx(bool big)
        {
            var a = AudioManager.Instance;
            if (a == null) return;
            if (big) a.PlayHackSuccess(); else a.PlayUiClick();
        }

        private IEnumerator Sequence()
        {
            int finalScore = RunStats.FinalScore;
            bool newBest = finalScore > knownBest;
            int bestShown = Mathf.Max(finalScore, knownBest);
            int sec = Mathf.RoundToInt(RunStats.TotalElapsedTime);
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
            rank.text = "";
            quote.text = "\"" + Quotes[Random.Range(0, Quotes.Length)] + "\"";
            quote.color = new Color(0.9f, 0.85f, 1f, 0f);
            buttons.SetActive(false);

            yield return new WaitForSecondsRealtime(0.25f);
            Sfx(true);
            yield return Pop(medal, 0.6f);
            rank.text = "RANK  " + RunStats.FinalRating;
            Sfx(false);
            yield return Pop(titleRT, 0.4f);
            subtitle.text = "POWER CORE SHUT DOWN  //  THE LAB IS SAFE";
            yield return new WaitForSecondsRealtime(0.3f);

            for (int k = 1; k <= lines.Length; k++)
            {
                stats.text = string.Join("\n", lines, 0, k);
                Sfx(false);
                yield return new WaitForSecondsRealtime(0.3f);
            }

            float t = 0f;
            while (t < 1.2f)
            {
                t += Time.unscaledDeltaTime;
                float e = 1f - Mathf.Pow(1f - Mathf.Clamp01(t / 1.2f), 3f);
                score.text = "YOUR SCORE:  " + Mathf.RoundToInt(finalScore * e);
                yield return null;
            }
            score.text = "YOUR SCORE:  " + finalScore;
            Sfx(true);
            best.text = "BEST SCORE:  " + bestShown + (newBest ? "     NEW BEST!" : "");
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
