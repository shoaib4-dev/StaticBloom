using UnityEngine;
using UnityEngine.SceneManagement;
using StaticBloom.Core;

namespace StaticBloom.UI
{
    public class MusicDirector : MonoBehaviour
    {
        private const float BaseVolume = 0.6f;
        private readonly AudioSource[] src = new AudioSource[2];
        private readonly float[] fade = new float[2];
        private AudioSource sting;
        private int active;
        private string current = "";
        private string pending = "";
        private float startAt;
        private float nextCheck;
        private bool popupOpen;

        private float MusicLevel
        {
            get
            {
                var a = AudioManager.Instance;
                if (a == null) return 0.75f * BaseVolume;
                return a.IsMuted ? 0f : a.MusicVolume * BaseVolume;
            }
        }

        private float SfxLevel
        {
            get
            {
                var a = AudioManager.Instance;
                if (a == null) return 0.85f;
                return a.IsMuted ? 0f : a.SfxVolume;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Spawn()
        {
            if (FindObjectOfType<MusicDirector>() != null) return;
            var go = new GameObject("MusicDirector");
            DontDestroyOnLoad(go);
            go.AddComponent<MusicDirector>();
        }

        private void Awake()
        {
            for (int i = 0; i < 2; i++)
            {
                src[i] = gameObject.AddComponent<AudioSource>();
                src[i].loop = true;
                src[i].playOnAwake = false;
                src[i].volume = 0f;
                src[i].ignoreListenerPause = true;
            }
            sting = gameObject.AddComponent<AudioSource>();
            sting.loop = false;
            sting.playOnAwake = false;
            sting.volume = 1f;
            sting.ignoreListenerPause = true;
        }

        private bool PanelOpen(string rootName)
        {
            var go = GameObject.Find(rootName);
            if (go == null) return false;
            var p = go.transform.Find("Panel");
            return p != null && p.gameObject.activeSelf;
        }

        private string Wanted()
        {
            if (SceneManager.GetActiveScene().name == "MainMenu") return "menu";
            var gm = GameManager.Instance;
            if (gm != null)
            {
                if (gm.CurrentState == GameState.Victory) return "victory";
                if (gm.CurrentState == GameState.GameOver) return "gameover";
                if (gm.CurrentState == GameState.Paused) return "popup";
            }
            if (popupOpen) return "popup";
            return "game";
        }

        private void Update()
        {
            if (Time.unscaledTime >= nextCheck)
            {
                nextCheck = Time.unscaledTime + 0.2f;
                popupOpen = PanelOpen("LevelIntroUI") || PanelOpen("LevelCompleteUI");
                foreach (var a in FindObjectsOfType<AudioSource>())
                {
                    if (a == src[0] || a == src[1] || a == sting) continue;
                    if (a.clip != null && a.clip.name.StartsWith("music_")) a.mute = true;
                }

                string want = Wanted();
                if (want != "victory" && sting.isPlaying) sting.Stop();

                if (want == current) pending = "";
                else
                {
                    if (want != pending)
                    {
                        pending = want;
                        startAt = Time.unscaledTime;
                        if (want == "victory")
                        {
                            var st = Resources.Load<AudioClip>("Music/victory_stinger");
                            if (st != null)
                            {
                                sting.clip = st;
                                sting.Play();
                                startAt = Time.unscaledTime + Mathf.Max(0.5f, st.length - 0.7f);
                            }
                        }
                    }
                    if (Time.unscaledTime >= startAt)
                    {
                        var clip = Resources.Load<AudioClip>("Music/" + want);
                        if (clip != null)
                        {
                            active = 1 - active;
                            src[active].clip = clip;
                            src[active].time = 0f;
                            src[active].Play();
                        }
                        current = want;
                        pending = "";
                    }
                }
            }

            bool silent = pending != "";
            float level = MusicLevel;
            for (int i = 0; i < 2; i++)
            {
                float target = (!silent && i == active && src[i].clip != null) ? 1f : 0f;
                float seconds = silent ? 0.35f : 1.2f;
                fade[i] = Mathf.MoveTowards(fade[i], target, Time.unscaledDeltaTime / seconds);
                src[i].volume = fade[i] * level;
                if (i != active && fade[i] <= 0f && src[i].isPlaying) src[i].Stop();
            }
            sting.volume = SfxLevel;
        }
    }
}
