using System.Collections;
using UnityEngine;

namespace StaticBloom.World
{
    public class WorldEffects : MonoBehaviour
    {
        public static WorldEffects Instance { get; private set; }

        public Sprite shockwaveSprite;
        public ParticleSystem sharedImpactParticles;
        public Font worldFont;

        private void Awake()
        {
            Instance = this;
            if (worldFont == null)
            {
                worldFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            }
        }

        public void SpawnShockwave(Vector3 position, Color color, float maxScale = 3.2f, float duration = 0.42f)
        {
            if (shockwaveSprite == null) return;
            GameObject go = new GameObject("ShockwaveFX");
            go.transform.position = position;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = shockwaveSprite;
            sr.color = color;
            sr.sortingOrder = 24;
            StartCoroutine(AnimateShockwave(go.transform, sr, color, maxScale, duration));
        }

        private IEnumerator AnimateShockwave(Transform tr, SpriteRenderer sr, Color baseCol, float maxScale, float duration)
        {
            float t = 0f;
            while (t < duration && tr != null)
            {
                t += Time.deltaTime;
                float p = Mathf.Clamp01(t / duration);
                float ease = 1f - Mathf.Pow(1f - p, 3f);
                float s = Mathf.Lerp(0.35f, maxScale, ease);
                tr.localScale = new Vector3(s, s, 1f);
                sr.color = new Color(baseCol.r, baseCol.g, baseCol.b, (1f - p) * baseCol.a);
                yield return null;
            }
            if (tr != null) Destroy(tr.gameObject);
        }

        public void SpawnImpactSparks(Vector3 position, Color color, int count = 8)
        {
            if (sharedImpactParticles == null) return;
            sharedImpactParticles.transform.position = position;
            var main = sharedImpactParticles.main;
            main.startColor = color;
            int room = main.maxParticles - sharedImpactParticles.particleCount;
            if (room > 0) sharedImpactParticles.Emit(Mathf.Clamp(count, 0, room));
        }

        public void SpawnFloatingText(Vector3 position, string message, Color color)
        {
            GameObject go = new GameObject("FloatingLabel");
            go.transform.position = position + new Vector3(0f, 0.55f, 0f);
            go.transform.localScale = new Vector3(0.06f, 0.06f, 1f);

            var tm = go.AddComponent<TextMesh>();
            tm.text = message;
            tm.fontSize = 42;
            tm.fontStyle = FontStyle.Bold;
            tm.alignment = TextAlignment.Center;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.color = color;
            if (worldFont != null) tm.font = worldFont;

            var mr = go.GetComponent<MeshRenderer>();
            if (mr != null)
            {
                if (worldFont != null && worldFont.material != null) mr.sharedMaterial = worldFont.material;
                mr.sortingOrder = 30;
            }

            StartCoroutine(AnimateFloatingText(go.transform, tm, color));
        }

        private IEnumerator AnimateFloatingText(Transform tr, TextMesh tm, Color baseCol)
        {
            float t = 0f;
            const float dur = 0.85f;
            Vector3 start = tr.position;
            while (t < dur && tr != null)
            {
                t += Time.deltaTime;
                float p = Mathf.Clamp01(t / dur);
                tr.position = start + new Vector3(0f, p * 0.95f, 0f);
                tm.color = new Color(baseCol.r, baseCol.g, baseCol.b, 1f - p * p);
                yield return null;
            }
            if (tr != null) Destroy(tr.gameObject);
        }
    }
}
