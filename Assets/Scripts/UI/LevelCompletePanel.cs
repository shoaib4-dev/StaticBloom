using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using StaticBloom.Core;

namespace StaticBloom.UI
{
    public class LevelCompletePanel : MonoBehaviour
    {
        private static readonly Color Green = new Color(0.62f, 0.86f, 0.35f);
        private static readonly Color Purple = new Color(0.36f, 0.16f, 0.45f);
        private static readonly Color Dim = new Color(0.25f, 0.25f, 0.3f);
        private readonly Image[] stars = new Image[3];
        private GameObject panel;
        private Text title, stats;
        private Font font;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Spawn()
        {
            var go = new GameObject("LevelCompleteUI", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            DontDestroyOnLoad(go);
            go.AddComponent<LevelCompletePanel>();
        }

        private void Awake()
        {
            var canvas = GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 500;
            var scaler = GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            panel = Box("Panel", transform, Vector2.zero, Vector2.zero, new Color(0.03f, 0.02f, 0.06f, 0.94f)).gameObject;
            var rt = (RectTransform)panel.transform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;

            title = Label(panel.transform, new Vector2(0, 280), 80, Green);
            for (int i = 0; i < 3; i++)
            {
                stars[i] = Box("Star" + i, panel.transform, new Vector2((i - 1) * 150, 110), new Vector2(80, 80), Dim);
                stars[i].transform.localRotation = Quaternion.Euler(0, 0, 45);
            }
            stats = Label(panel.transform, new Vector2(0, -60), 38, Color.white);

            AddButton("NEXT LEVEL", -340, () => { Close(); GameManager.Instance.ProceedToNextRoom(); });
            AddButton("RESTART", 0, () => { Close(); RunStats.ResetRoomStats(); GameManager.Instance.RetryCurrentRoom(); });
            AddButton("MAIN MENU", 340, () => { Close(); GameManager.Instance.ReturnToMainMenu(); });
            panel.SetActive(false);
        }

        private void OnEnable()
        {
            GameEvents.OnRoomCleared += Show;
            GameEvents.OnMachineHacked += CountHack;
        }

        private void OnDisable()
        {
            GameEvents.OnRoomCleared -= Show;
            GameEvents.OnMachineHacked -= CountHack;
        }

        private void CountHack(IHackable target) { RunStats.RoomHacks++; }

        private void Update()
        {
            var gm = GameManager.Instance;
            if (gm != null && !panel.activeSelf && gm.CurrentState == GameState.Playing)
                RunStats.RoomTime += Time.deltaTime;
        }

        private void LateUpdate()
        {
            if (panel.activeSelf) Time.timeScale = 0f;
        }

        private void Show(int roomIndex)
        {
            if (panel.activeSelf) return;
            var catalog = GameManager.Instance.roomCatalog;
            if (catalog != null && catalog.IsLastRoom(roomIndex))
            {
                GameManager.Instance.ProceedToNextRoom();
                return;
            }
            panel.SetActive(true);
            Time.timeScale = 0f;
            title.text = "LEVEL " + (roomIndex + 1) + " COMPLETE";
            stats.text = "Level finished  -  STAR"
                + "\nHealth lost: " + RunStats.RoomDamageTaken + " (limit 20)  -  " + (RunStats.RoomDamageTaken < 20 ? "STAR" : "MISSED")
                + "\nTime: " + Mathf.RoundToInt(RunStats.RoomTime) + "s (limit 60s)  -  " + (RunStats.RoomTime < 60f ? "STAR" : "MISSED")
                + "\n\nMachines hacked: " + RunStats.RoomHacks;
            StartCoroutine(RevealStars());
        }

        private IEnumerator RevealStars()
        {
            foreach (var s in stars) s.color = Dim;
            int score = 1;
            if (RunStats.RoomDamageTaken < 20) score++;
            if (RunStats.RoomTime < 60f) score++;
            for (int i = 0; i < score; i++)
            {
                yield return new WaitForSecondsRealtime(0.45f);
                stars[i].color = Green;
                AudioManager.Instance?.PlayHackSuccess();
            }
        }

        private void Close()
        {
            StopAllCoroutines();
            panel.SetActive(false);
            Time.timeScale = 1f;
        }

        private Image Box(string name, Transform parent, Vector2 pos, Vector2 size, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            var img = go.GetComponent<Image>();
            img.color = color;
            return img;
        }

        private Text Label(Transform parent, Vector2 pos, int size, Color color)
        {
            var go = new GameObject("Text", typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(1200, 260);
            var t = go.GetComponent<Text>();
            t.font = font;
            t.fontSize = size;
            t.color = color;
            t.alignment = TextAnchor.MiddleCenter;
            t.raycastTarget = false;
            return t;
        }

        private void AddButton(string label, float x, UnityEngine.Events.UnityAction action)
        {
            var img = Box(label, panel.transform, new Vector2(x, -300), new Vector2(300, 80), Purple);
            var button = img.gameObject.AddComponent<Button>();
            button.onClick.AddListener(() => { AudioManager.Instance?.PlayUiClick(); action(); });
            Label(img.transform, Vector2.zero, 34, Color.white).text = label;
        }
    }
}


