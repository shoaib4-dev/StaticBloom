using UnityEngine;
using UnityEngine.UI;

namespace StaticBloom.UI
{
    public class LoadingScreen : MonoBehaviour
    {
        private const float BarWidth = 640f;
        private static bool shown;
        private static readonly Color Green = new Color(0.62f, 0.86f, 0.35f);
        private static readonly Color Purple = new Color(0.36f, 0.16f, 0.45f);

        private static readonly string[] Quotes =
        {
            "Every system has a weakness. Find it before it finds you.",
            "Rules are just code. Brave players learn to rewrite them.",
            "The lab is counting on one Agent. Stay sharp, Agent Ghost.",
            "A small hack today, a giant victory tomorrow.",
            "Fear is only static. Tune it out and keep moving."
        };

        private static readonly string[] Tips =
        {
            "Hold SPACE near a machine to hack it.",
            "Every hack raises infection. At 100% it is game over.",
            "Secret Files give +250 score each.",
            "Press SHIFT to dash away from danger.",
            "Stop hacking for a moment and your infection slowly drops."
        };

        private RectTransform fill;
        private Text status;
        private CanvasGroup group;
        private float t, startReal, fade = 1f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetFlag() { shown = false; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Spawn()
        {
            if (shown) return;
            shown = true;
            var c = UiKit.MakeCanvas("LoadingUI", 1000);
            c.gameObject.AddComponent<LoadingScreen>();
        }

        private void Awake()
        {
            startReal = Time.realtimeSinceStartup;
            group = gameObject.AddComponent<CanvasGroup>();

            var bg = UiKit.Box(transform, "Bg", Vector2.zero, Vector2.zero, new Color(0.035f, 0.02f, 0.07f, 1f));
            var rt = (RectTransform)bg.transform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            bg.raycastTarget = true;

            UiKit.Box(transform, "TopLine", new Vector2(0, 520), new Vector2(1920, 4), new Color(0.62f, 0.86f, 0.35f, 0.5f));
            UiKit.Box(transform, "BottomLine", new Vector2(0, -520), new Vector2(1920, 4), new Color(0.36f, 0.16f, 0.45f, 0.9f));

            var title = UiKit.Label(transform, "Title", new Vector2(0, 130), new Vector2(1600, 160), 120, Color.white,
                "STATIC <color=#FFB80D>BLOOM</color>");
            title.supportRichText = true;
            UiKit.Box(transform, "Underline", new Vector2(0, 50), new Vector2(420, 4), Green);
            UiKit.Label(transform, "Tag", new Vector2(0, 10), new Vector2(1400, 40), 24, new Color(0.62f, 0.86f, 0.35f, 0.9f),
                "INFILTRATE  //  OVERRIDE  //  SHUT DOWN THE CORE", FontStyle.Normal);

            UiKit.Box(transform, "Track", new Vector2(0, -90), new Vector2(BarWidth, 8), new Color(0.16f, 0.1f, 0.24f));
            var f = UiKit.Box(transform, "Fill", new Vector2(-BarWidth / 2f, -90), new Vector2(0, 8), Green);
            fill = (RectTransform)f.transform;
            fill.pivot = new Vector2(0f, 0.5f);
            fill.anchoredPosition = new Vector2(-BarWidth / 2f, -90);
            status = UiKit.Label(transform, "Status", new Vector2(0, -130), new Vector2(600, 36), 22, new Color(1f, 1f, 1f, 0.8f), "LOADING  0%", FontStyle.Normal);

            UiKit.Label(transform, "Quote", new Vector2(0, -270), new Vector2(1400, 100), 30, new Color(0.88f, 0.84f, 1f),
                "\"" + Quotes[Random.Range(0, Quotes.Length)] + "\"", FontStyle.Italic);
            UiKit.Label(transform, "Tip", new Vector2(0, -450), new Vector2(1400, 36), 20, new Color(0.62f, 0.55f, 0.75f),
                "TIP:  " + Tips[Random.Range(0, Tips.Length)], FontStyle.Normal);
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            t += Mathf.Min(dt, 0.05f);
            float real = Time.realtimeSinceStartup - startReal;
            float x = Mathf.Clamp01(Mathf.Max(t / 2.3f, real / 2.6f));
            float p = Mathf.SmoothStep(0f, 1f, x);
            fill.sizeDelta = new Vector2(BarWidth * p, 8f);
            status.text = x >= 1f ? "READY" : "LOADING  " + Mathf.RoundToInt(p * 100f) + "%";

            if (x >= 1f)
            {
                group.blocksRaycasts = false;
                fade -= dt / 0.4f;
                group.alpha = Mathf.Clamp01(fade);
                if (fade <= 0f) Destroy(gameObject);
            }
        }
    }
}
