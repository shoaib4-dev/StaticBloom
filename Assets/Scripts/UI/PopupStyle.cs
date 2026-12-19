using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace StaticBloom.UI
{
    public class PopupStyle : MonoBehaviour
    {
        private static readonly Color Green = new Color(0.62f, 0.86f, 0.35f);
        private static readonly Color Purple = new Color(0.36f, 0.16f, 0.45f);
        private static readonly Color Card = new Color(0.08f, 0.05f, 0.13f, 1f);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Spawn()
        {
            var go = new GameObject("PopupStyle");
            DontDestroyOnLoad(go);
            go.AddComponent<PopupStyle>();
        }

        private IEnumerator Start()
        {
            yield return null;
            Style("LevelIntroUI");
            Style("LevelCompleteUI");
            Style("EndScreenUI");
        }

        private void Style(string rootName)
        {
            var root = GameObject.Find(rootName);
            if (root == null) return;
            var panel = root.transform.Find("Panel");
            if (panel == null) return;

            foreach (Transform child in panel)
            {
                var heading = child.GetComponent<Text>();
                if (heading == null) continue;
                ((RectTransform)child).anchoredPosition = new Vector2(0, 345);
                heading.fontSize = 76;
                heading.fontStyle = FontStyle.Bold;
                break;
            }

            foreach (var button in panel.GetComponentsInChildren<Button>(true))
            {
                var rt = (RectTransform)button.transform;
                rt.anchoredPosition = new Vector2(rt.anchoredPosition.x, -355);
                rt.sizeDelta = new Vector2(320, 84);
                button.GetComponent<Image>().color = Purple;
                var line = button.gameObject.AddComponent<Outline>();
                line.effectColor = Green;
                line.effectDistance = new Vector2(3, -3);
                var colors = button.colors;
                colors.highlightedColor = new Color(1.6f, 1.6f, 1.6f);
                colors.colorMultiplier = 1f;
                button.colors = colors;
            }

            Box(panel, "Border", Vector2.zero, new Vector2(1508, 908), Purple, 0);
            Box(panel, "Card", Vector2.zero, new Vector2(1500, 900), Card, 1);
            Box(panel, "Accent", new Vector2(0, 446), new Vector2(1500, 8), Green, 2);
            Box(panel, "Divider", new Vector2(0, 270), new Vector2(900, 3), Purple, 3);
        }

        private void Box(Transform parent, string name, Vector2 pos, Vector2 size, Color color, int order)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            go.transform.SetSiblingIndex(order);
            var rt = (RectTransform)go.transform;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            var img = go.GetComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
        }
    }
}
