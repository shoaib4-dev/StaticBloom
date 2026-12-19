using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace StaticBloom.UI
{
    public class MenuKeyboardNav : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Spawn()
        {
            if (FindObjectOfType<MenuKeyboardNav>() != null) return;
            var go = new GameObject("MenuKeyboardNav");
            DontDestroyOnLoad(go);
            go.AddComponent<MenuKeyboardNav>();
        }

        private void Update()
        {
            var es = EventSystem.current;
            if (es == null) return;
            var cur = es.currentSelectedGameObject;
            if (cur != null && cur.activeInHierarchy) return;

            bool pressed = Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.DownArrow)
                        || Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.S);
            if (!pressed) return;

            int topOrder = int.MinValue;
            foreach (var b in FindObjectsOfType<Button>())
            {
                if (!b.isActiveAndEnabled || !b.interactable) continue;
                var cv = b.GetComponentInParent<Canvas>();
                int order = cv != null ? cv.rootCanvas.sortingOrder : 0;
                if (order > topOrder) topOrder = order;
            }

            Button best = null;
            float bestY = float.MinValue;
            foreach (var b in FindObjectsOfType<Button>())
            {
                if (!b.isActiveAndEnabled || !b.interactable) continue;
                var cv = b.GetComponentInParent<Canvas>();
                int order = cv != null ? cv.rootCanvas.sortingOrder : 0;
                if (order != topOrder) continue;
                var c = b.colors;
                c.selectedColor = new Color(1.6f, 1.6f, 1.6f);
                b.colors = c;
                float y = b.transform.position.y;
                if (y > bestY) { bestY = y; best = b; }
            }
            if (best != null) es.SetSelectedGameObject(best.gameObject);
        }
    }
}
