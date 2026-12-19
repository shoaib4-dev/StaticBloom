using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace StaticBloom.UI
{
    public class HudKeepOnScreen : MonoBehaviour
    {
        private const float Margin = 36f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Spawn()
        {
            if (FindObjectOfType<HudKeepOnScreen>() != null) return;
            var go = new GameObject("HudKeepOnScreen");
            DontDestroyOnLoad(go);
            var h = go.AddComponent<HudKeepOnScreen>();
            SceneManager.sceneLoaded += (s, m) => { if (h != null) h.StartCoroutine(h.Run()); };
            h.StartCoroutine(h.Run());
        }

        private IEnumerator Run()
        {
            yield return null;
            yield return null;
            yield return null;
            Fix();
            yield return new WaitForSecondsRealtime(1f);
            Fix();
        }

        private static void Add(List<Graphic> list, Graphic g)
        {
            if (g != null && g.gameObject.activeInHierarchy) list.Add(g);
        }

        private static float ToScreenX(Canvas canvas, Vector3 world)
        {
            Camera cam = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            return RectTransformUtility.WorldToScreenPoint(cam, world).x;
        }

        private static float LeftEdge(Canvas canvas, Graphic g)
        {
            var t = g as Text;
            if (t != null && t.cachedTextGenerator != null && t.cachedTextGenerator.verts.Count > 0)
            {
                var verts = t.cachedTextGenerator.verts;
                float mn = float.MaxValue;
                for (int i = 0; i < verts.Count; i++) mn = Mathf.Min(mn, verts[i].position.x);
                Vector3 w = t.transform.TransformPoint(new Vector3(mn / t.pixelsPerUnit, 0f, 0f));
                return ToScreenX(canvas, w);
            }
            var corners = new Vector3[4];
            g.rectTransform.GetWorldCorners(corners);
            return ToScreenX(canvas, corners[0]);
        }

        private void Fix()
        {
            var hud = FindObjectOfType<HUDController>();
            if (hud == null) return;
            var c = hud.GetComponentInParent<Canvas>();
            if (c == null) return;
            var canvas = c.rootCanvas;
            float scale = canvas.scaleFactor <= 0f ? 1f : canvas.scaleFactor;

            var items = new List<Graphic>();
            Add(items, hud.healthText);
            Add(items, hud.batteryText);
            Add(items, hud.infectionFill);
            Add(items, hud.infectionText);
            Add(items, hud.dashFill);
            Add(items, hud.dashLabel);
            foreach (var s in hud.healthSegments) Add(items, s);
            foreach (var s in hud.batterySegments) Add(items, s);
            foreach (var t in canvas.GetComponentsInChildren<Text>(false))
            {
                if (t == hud.toastText || t == hud.allyTimersText || t == hud.sectionText) continue;
                string s = t.text.ToUpper().Trim();
                if (s.Length > 14) continue;
                if (s.Contains("INTEGRITY") || s.Contains("BATTERY") || s.Contains("INFECTION")) Add(items, t);
            }
            if (items.Count == 0) return;

            float minX = float.MaxValue;
            foreach (var g in items) minX = Mathf.Min(minX, LeftEdge(canvas, g));
            float deficit = Margin - minX;
            if (deficit <= 0.5f) return;
            float shift = deficit / scale;

            Transform lca = items[0].transform;
            foreach (var g in items)
                while (lca != null && !g.transform.IsChildOf(lca)) lca = lca.parent;

            bool usePanel = lca != null && lca != canvas.transform && lca is RectTransform;
            if (usePanel)
            {
                var corners = new Vector3[4];
                ((RectTransform)lca).GetWorldCorners(corners);
                float width = ToScreenX(canvas, corners[2]) - ToScreenX(canvas, corners[0]);
                if (width > Screen.width * 0.5f) usePanel = false;
                if (hud.sectionText != null && hud.sectionText.transform.IsChildOf(lca)) usePanel = false;
                if (hud.allyTimersText != null && hud.allyTimersText.transform.IsChildOf(lca)) usePanel = false;
            }

            if (usePanel)
            {
                var rt = (RectTransform)lca;
                rt.anchoredPosition += new Vector2(shift, 0f);
                Debug.Log("HUD panel '" + lca.name + "' moved right by " + shift);
                return;
            }

            foreach (var g in items)
            {
                bool nested = false;
                foreach (var o in items)
                    if (o != g && g.transform.IsChildOf(o.transform)) { nested = true; break; }
                if (nested) continue;
                g.rectTransform.anchoredPosition += new Vector2(shift, 0f);
            }
            Debug.Log("HUD items moved individually by " + shift);
        }
    }
}
