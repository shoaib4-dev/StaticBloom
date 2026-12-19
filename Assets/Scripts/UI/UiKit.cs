using UnityEngine;
using UnityEngine.UI;
using StaticBloom.Core;

namespace StaticBloom.UI
{
    public static class UiKit
    {
        private static Font font;
        private static Sprite circle, star;

        public static Font GetFont()
        {
            if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            return font;
        }

        public static Canvas MakeCanvas(string name, int order)
        {
            var go = new GameObject(name, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            UnityEngine.Object.DontDestroyOnLoad(go);
            var c = go.GetComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            c.sortingOrder = order;
            var s = go.GetComponent<CanvasScaler>();
            s.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            s.referenceResolution = new Vector2(1920, 1080);
            s.matchWidthOrHeight = 0.5f;
            return c;
        }

        public static Sprite Circle()
        {
            if (circle == null) circle = MakeSprite(false);
            return circle;
        }

        public static Sprite Star()
        {
            if (star == null) star = MakeSprite(true);
            return star;
        }

        private static Sprite MakeSprite(bool isStar)
        {
            int n = 128;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            var px = new Color32[n * n];
            Vector2[] poly = null;
            if (isStar)
            {
                poly = new Vector2[10];
                for (int i = 0; i < 10; i++)
                {
                    float r = (i % 2 == 0) ? 62f : 26f;
                    float a = Mathf.PI / 2f + i * Mathf.PI / 5f;
                    poly[i] = new Vector2(64f + Mathf.Cos(a) * r, 64f + Mathf.Sin(a) * r);
                }
            }
            for (int y = 0; y < n; y++)
            {
                for (int x = 0; x < n; x++)
                {
                    float alpha;
                    if (!isStar)
                    {
                        float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(64f, 64f));
                        alpha = Mathf.Clamp01(63f - d);
                    }
                    else alpha = Inside(poly, x + 0.5f, y + 0.5f) ? 1f : 0f;
                    px[y * n + x] = new Color32(255, 255, 255, (byte)(alpha * 255f));
                }
            }
            tex.SetPixels32(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f);
        }

        private static bool Inside(Vector2[] p, float x, float y)
        {
            bool c = false;
            for (int i = 0, j = p.Length - 1; i < p.Length; j = i++)
            {
                if (((p[i].y > y) != (p[j].y > y)) &&
                    (x < (p[j].x - p[i].x) * (y - p[i].y) / (p[j].y - p[i].y) + p[i].x))
                    c = !c;
            }
            return c;
        }

        public static Image Box(Transform parent, string name, Vector2 pos, Vector2 size, Color color, Sprite sprite = null)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            var img = go.GetComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        public static Text Label(Transform parent, string name, Vector2 pos, Vector2 size, int fontSize, Color color, string text,
            FontStyle style = FontStyle.Bold, TextAnchor anchor = TextAnchor.MiddleCenter)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            var t = go.GetComponent<Text>();
            t.font = GetFont();
            t.fontSize = fontSize;
            t.fontStyle = style;
            t.color = color;
            t.text = text;
            t.alignment = anchor;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            return t;
        }

        public static GameObject MakeButton(Transform parent, string label, Vector2 pos, Vector2 size, System.Action action)
        {
            var img = Box(parent, label, pos, size, new Color(0.36f, 0.16f, 0.45f));
            img.raycastTarget = true;
            var outline = img.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0.62f, 0.86f, 0.35f);
            outline.effectDistance = new Vector2(3f, -3f);
            var b = img.gameObject.AddComponent<UnityEngine.UI.Button>();
            var cols = b.colors;
            cols.highlightedColor = new Color(1.5f, 1.5f, 1.5f);
            cols.selectedColor = new Color(1.5f, 1.5f, 1.5f);
            b.colors = cols;
            b.onClick.AddListener(() =>
            {
                if (AudioManager.Instance != null) AudioManager.Instance.PlayUiClick();
                action();
            });
            Label(img.transform, "Text", Vector2.zero, size, 34, Color.white, label);
            return img.gameObject;
        }
    }
}
