using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using StaticBloom.Core;

namespace StaticBloom.UI
{
    public class LevelIntroPanel : MonoBehaviour
    {
        private GameObject panel, ok;
        private Text title, body;
        private Font font;
        private int level;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Spawn()
        {
            var go = new GameObject("LevelIntroUI", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            DontDestroyOnLoad(go);
            go.AddComponent<LevelIntroPanel>();
        }

        private void Awake()
        {
            var canvas = GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 450;
            var scaler = GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            panel = Box("Panel", transform, Vector2.zero, Vector2.zero, new Color(0.03f, 0.02f, 0.06f, 0.95f));
            var rt = (RectTransform)panel.transform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;

            title = Label(panel.transform, new Vector2(0, 340), 80, new Color(0.62f, 0.86f, 0.35f));
            body = Label(panel.transform, new Vector2(0, 0), 36, Color.white);
            ok = Box("OK", panel.transform, new Vector2(0, -360), new Vector2(300, 80), new Color(0.36f, 0.16f, 0.45f));
            Label(ok.transform, Vector2.zero, 36, Color.white).text = "OK";
            ok.AddComponent<Button>().onClick.AddListener(() => StartCoroutine(Begin()));
            panel.SetActive(false);
            SceneManager.sceneLoaded += OnLoaded;
        }

        private void Start() { OnLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single); }

        private void OnDestroy() { SceneManager.sceneLoaded -= OnLoaded; }

        private void OnLoaded(Scene scene, LoadSceneMode mode)
        {
            StopAllCoroutines();
            if (!scene.name.StartsWith("Room_") || !int.TryParse(scene.name.Substring(5), out level))
            {
                if (panel.activeSelf) Time.timeScale = 1f;
                panel.SetActive(false);
                return;
            }
            title.text = "LEVEL " + level;
            body.text = "SCENARIO\nA fungal spore has infected the facility's machines.\nYou carry a hacking device that can turn them."
                + "\n\nTARGET\nSurvive the infected machines and reach the exit."
                + "\n\nTIPS\nHack machines to use them to your advantage."
                + "\nFor 3 stars: finish, lose under 20 HP, finish under 60 seconds.";
            ok.SetActive(true); ok.GetComponentInChildren<Text>().text = "START LEVEL " + level;
            panel.SetActive(true);
            Time.timeScale = 0f;
        }

        private void LateUpdate()
        {
            if (panel.activeSelf) Time.timeScale = 0f;
        }

        private IEnumerator Begin()
        {
            AudioManager.Instance?.PlayUiClick();
            yield return null;
            panel.SetActive(false);
            Time.timeScale = 1f;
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
            rt.sizeDelta = new Vector2(1400, 560);
            var t = go.GetComponent<Text>();
            t.font = font;
            t.fontSize = size;
            t.color = color;
            t.alignment = TextAnchor.MiddleCenter;
            t.raycastTarget = false;
            return t;
        }
    }
}


