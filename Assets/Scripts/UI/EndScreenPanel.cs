using UnityEngine;
using UnityEngine.UI;
using StaticBloom.Core;

namespace StaticBloom.UI
{
    public class EndScreenPanel : MonoBehaviour
    {
        private const string BestKey = "StaticBloom.BestScore";
        private static readonly Color Green = new Color(0.62f, 0.86f, 0.35f);
        private static readonly Color Red = new Color(0.95f, 0.36f, 0.4f);
        private static readonly Color Purple = new Color(0.36f, 0.16f, 0.45f);
        private GameObject panel;
        private Text title, body, mainLabel;
        private Font font;
        private bool victory;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Spawn()
        {
            var go = new GameObject("EndScreenUI", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            DontDestroyOnLoad(go);
            go.AddComponent<EndScreenPanel>();
        }

        private void Awake()
        {
            var canvas = GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 600;
            var scaler = GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            panel = Box("Panel", transform, Vector2.zero, Vector2.zero, new Color(0.03f, 0.02f, 0.06f, 1f));
            var rt = (RectTransform)panel.transform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;

            title = Label(panel.transform, new Vector2(0, 310), 80, Green);
            body = Label(panel.transform, new Vector2(0, 0), 38, Color.white);
            mainLabel = AddButton("", -200, () =>
            {
                if (victory) { RunStats.ResetRun(0); GameManager.Instance.LoadRoomAtIndex(0); }
                else { RunStats.ResetRun(0); GameManager.Instance.LoadRoomAtIndex(0); }
            });
            AddButton("MAIN MENU", 200, () => GameManager.Instance.ReturnToMainMenu());
            panel.SetActive(false);
        }

        private void Update()
        {
            var gm = GameManager.Instance;
            if (gm == null) return;
            bool won = gm.CurrentState == GameState.Victory;
            bool ended = won || gm.CurrentState == GameState.GameOver;
            if (ended && !panel.activeSelf) Show(won);
            else if (!ended && panel.activeSelf) panel.SetActive(false);
        }

        private void Show(bool won)
        {
            victory = won;
            int score = RunStats.FinalScore;
            int best = PlayerPrefs.GetInt(BestKey, 0);
            bool newBest = score > best;
            if (newBest)
            {
                best = score;
                PlayerPrefs.SetInt(BestKey, best);
                PlayerPrefs.Save();
            }

            title.text = won ? "YOU WON!" : "GAME OVER";
            title.color = won ? Green : Red;
            string reason = won
                ? "The Power Core is off. The virus cannot spread any further."
                : (RunStats.DeathCause.Contains("SPORE")
                    ? "Infection reached 100%."
                    : "Your health reached 0.");
            int seconds = Mathf.RoundToInt(RunStats.TotalElapsedTime);

            body.text = reason
                + "\n\nTime: " + (seconds / 60) + "m " + (seconds % 60) + "s"
                + "\nMachines Hacked: " + RunStats.TotalHacksPerformed
                + "\nHealth Lost: " + RunStats.TotalDamageTaken
                + "\nHighest Infection: " + Mathf.RoundToInt(RunStats.PeakInfection) + "%"
                + "\nSecret Files: " + RunStats.CollectedLogIds.Count + " / 6"
                + "\n\nYOUR SCORE: " + score + "     RANK: " + RunStats.FinalRating
                + "\nBEST SCORE: " + best + (newBest ? "     NEW BEST!" : "");

            mainLabel.text = won ? "PLAY AGAIN" : "RESTART GAME";
            panel.SetActive(true);
        }

        private GameObject Box(string name, Transform parent, Vector2 pos, Vector2 size, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            go.GetComponent<Image>().color = color;
            return go;
        }

        private Text Label(Transform parent, Vector2 pos, int size, Color color)
        {
            var go = new GameObject("Text", typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(1400, 520);
            var t = go.GetComponent<Text>();
            t.font = font;
            t.fontSize = size;
            t.color = color;
            t.alignment = TextAnchor.MiddleCenter;
            t.raycastTarget = false;
            return t;
        }

        private Text AddButton(string label, float x, UnityEngine.Events.UnityAction action)
        {
            var go = Box("Button", panel.transform, new Vector2(x, -350), new Vector2(340, 80), Purple);
            go.AddComponent<Button>().onClick.AddListener(() =>
            {
                AudioManager.Instance?.PlayUiClick();
                panel.SetActive(false);
                Time.timeScale = 1f;
                action();
            });
            var t = Label(go.transform, Vector2.zero, 34, Color.white);
            t.text = label;
            return t;
        }
    }
}

