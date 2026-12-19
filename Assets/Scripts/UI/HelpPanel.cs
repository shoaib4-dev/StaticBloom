using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using System.Text.RegularExpressions;
using StaticBloom.Core;

namespace StaticBloom.UI
{
    public class HelpPanel : MonoBehaviour
    {
        private static readonly Color Green = new Color(0.62f, 0.86f, 0.35f);
        private static readonly Color Purple = new Color(0.36f, 0.16f, 0.45f);
        private GameObject open, panel;
        private Font font;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Spawn()
        {
            var go = new GameObject("HelpUI", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            DontDestroyOnLoad(go);
            go.AddComponent<HelpPanel>();
        }

        private void Awake()
        {
            var canvas = GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 400;
            var scaler = GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            open = AddButton(transform, "HELP / HOW TO PLAY", Vector2.zero, () => panel.SetActive(true));
            var ort = (RectTransform)open.transform;
            ort.anchorMin = ort.anchorMax = new Vector2(1, 0);
            ort.anchoredPosition = new Vector2(-240, 90);

            panel = Box("Panel", transform, Vector2.zero, Vector2.zero, new Color(0.03f, 0.02f, 0.06f, 1f));
            var rt = (RectTransform)panel.transform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;

            Box("Border", panel.transform, Vector2.zero, new Vector2(1508, 908), Purple);
            Box("Card", panel.transform, Vector2.zero, new Vector2(1500, 900), new Color(0.08f, 0.05f, 0.13f, 1f));
            Box("Accent", panel.transform, new Vector2(0, 446), new Vector2(1500, 8), Green);
            Label(panel.transform, new Vector2(0, 345), 70, Green, "HOW TO PLAY");
            Label(panel.transform, new Vector2(0, 0), 32, Color.white,
                "A virus has taken control of the machines in the Lab. Reach the Power Core and shut it down."
                + "\n\nCONTROLS"
                + "\nMove: WASD or Arrow keys     Dash: Shift"
                + "\nHack: hold Space (nearest machine) or mouse button     Interact: E or F"
                + "\nPause: Esc or P"
                + "\n\nHEALTH drops when machines attack you. At 0 the game is over."
                + "\nINFECTION rises when you hack and slowly falls when you stop. At 100% the game is over."
                + "\nBATTERY is used by hacking and slowly recharges."
                + "\nSECRET FILES give +250 score each.");
            AddButton(panel.transform, "BACK", new Vector2(0, -355), () => panel.SetActive(false));
            panel.SetActive(false);
        }

        private void Update()
        {
            bool menu = SceneManager.GetActiveScene().name == "MainMenu";
            if (menu && !inserted) inserted = TryInsert(); else if (!menu) inserted = false; open.SetActive(menu && !inserted && !panel.activeSelf);
            if (!menu && panel.activeSelf) panel.SetActive(false);
        }

        private bool inserted;
        private float nextTry;

        private bool TryInsert()
        {
            if (Time.unscaledTime < nextTry) return false;
            nextTry = Time.unscaledTime + 0.5f;

            Text exitText = null;
            foreach (var t in FindObjectsOfType<Text>())
                if (t.text.ToUpper().Contains("EXIT TO DESKTOP")) { exitText = t; break; }
            if (exitText == null) return false;

            var exitBtn = exitText.GetComponentInParent<Button>();
            if (exitBtn == null) return false;
            var exitRT = (RectTransform)exitBtn.transform;
            var parent = exitRT.parent;
            int idx = exitRT.GetSiblingIndex();
            if (idx == 0) return false;
            var template = parent.GetChild(idx - 1) as RectTransform;
            if (template == null || template.GetComponent<Button>() == null) return false;

            var clone = Instantiate(template.gameObject, parent);
            clone.name = "HelpButton";
            var cloneRT = (RectTransform)clone.transform;
            clone.transform.SetSiblingIndex(idx);

            if (parent.GetComponent<LayoutGroup>() == null)
            {
                Vector2 step = exitRT.anchoredPosition - template.anchoredPosition;
                cloneRT.anchoredPosition = exitRT.anchoredPosition;
                exitRT.anchoredPosition += step;
            }

            var m = Regex.Match(exitText.text, @"^(\s*)(\d+)(\s*)(.*)$", RegexOptions.Singleline);
            var cloneText = clone.GetComponentInChildren<Text>(true);
            if (cloneText != null)
                cloneText.text = m.Success ? m.Groups[1].Value + "05" + m.Groups[3].Value + "HELP / HOW TO PLAY" : "HELP / HOW TO PLAY";
            if (m.Success)
                exitText.text = m.Groups[1].Value + "06" + m.Groups[3].Value + m.Groups[4].Value;

            var btn = clone.GetComponent<Button>();
            btn.onClick = new Button.ButtonClickedEvent();
            btn.onClick.AddListener(() => { AudioManager.Instance?.PlayUiClick(); panel.SetActive(true); });
            return true;
        }
        private GameObject AddButton(Transform parent, string label, Vector2 pos, UnityEngine.Events.UnityAction action)
        {
            var go = Box(label, parent, pos, new Vector2(400, 84), Purple);
            go.AddComponent<Button>().onClick.AddListener(() => { AudioManager.Instance?.PlayUiClick(); action(); });
            Label(go.transform, Vector2.zero, 30, Color.white, label);
            return go;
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

        private void Label(Transform parent, Vector2 pos, int size, Color color, string value)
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
            t.text = value;
            t.alignment = TextAnchor.MiddleCenter;
            t.raycastTarget = false;
        }
    }
}



