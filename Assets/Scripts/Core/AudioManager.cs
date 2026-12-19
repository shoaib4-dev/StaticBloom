using UnityEngine;
using UnityEngine.Audio;

namespace StaticBloom.Core
{
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        [Header("Mixer (Optional)")]
        public AudioMixer audioMixer;

        [Header("Sources")]
        public AudioSource musicSource;
        public AudioSource intenseMusicSource;
        public AudioSource sfxSource;
        public AudioSource loopSfxSource;

        [Header("Music Clips")]
        public AudioClip ambientMusic;
        public AudioClip intenseMusic;

        [Header("SFX Clips")]
        public AudioClip uiHoverClip;
        public AudioClip uiClickClip;
        public AudioClip hackStartClip;
        public AudioClip hackLoopClip;
        public AudioClip hackSuccessClip;
        public AudioClip hackFailClip;
        public AudioClip machineWakeClip;
        public AudioClip machineRevertClip;
        public AudioClip turretShootClip;
        public AudioClip droneShootClip;
        public AudioClip hitPlayerClip;
        public AudioClip hitMachineClip;
        public AudioClip machineDestroyClip;
        public AudioClip doorOpenClip;
        public AudioClip doorCloseClip;
        public AudioClip pickupBatteryClip;
        public AudioClip pickupLogClip;
        public AudioClip reactorStartClip;
        public AudioClip victoryClip;
        public AudioClip gameoverClip;
        public AudioClip dashClip;

        public float MusicVolume { get; private set; } = 0.75f;
        public float SfxVolume { get; private set; } = 0.85f;
        public bool IsMuted { get; private set; }

        private float targetIntensity;
        private float currentIntensity;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);

            EnsureSources();
            LoadSavedSettings();
        }

        private void Start()
        {
            ApplyVolumes();
            StartMusic();
        }

        private void OnEnable()
        {
            GameEvents.OnInfectionChanged += HandleInfectionChanged;
            GameEvents.OnGameStateChanged += HandleGameStateChanged;
        }

        private void OnDisable()
        {
            GameEvents.OnInfectionChanged -= HandleInfectionChanged;
            GameEvents.OnGameStateChanged -= HandleGameStateChanged;
        }

        private void EnsureSources()
        {
            if (musicSource == null)
            {
                musicSource = gameObject.AddComponent<AudioSource>();
                musicSource.loop = true;
                musicSource.playOnAwake = false;
                musicSource.priority = 0;
            }
            if (intenseMusicSource == null)
            {
                intenseMusicSource = gameObject.AddComponent<AudioSource>();
                intenseMusicSource.loop = true;
                intenseMusicSource.playOnAwake = false;
                intenseMusicSource.priority = 1;
            }
            if (sfxSource == null)
            {
                sfxSource = gameObject.AddComponent<AudioSource>();
                sfxSource.loop = false;
                sfxSource.playOnAwake = false;
                sfxSource.priority = 128;
            }
            if (loopSfxSource == null)
            {
                loopSfxSource = gameObject.AddComponent<AudioSource>();
                loopSfxSource.loop = true;
                loopSfxSource.playOnAwake = false;
                loopSfxSource.priority = 64;
            }
        }

        private void LoadSavedSettings()
        {
            MusicVolume = PlayerPrefs.GetFloat("SB_MusicVol", 0.75f);
            SfxVolume = PlayerPrefs.GetFloat("SB_SfxVol", 0.85f);
            IsMuted = PlayerPrefs.GetInt("SB_Muted", 0) == 1;
        }

        public void StartMusic()
        {
            if (ambientMusic != null && !musicSource.isPlaying)
            {
                musicSource.clip = ambientMusic;
                musicSource.Play();
            }
            if (intenseMusic != null && !intenseMusicSource.isPlaying)
            {
                intenseMusicSource.clip = intenseMusic;
                intenseMusicSource.Play();
            }
        }

        private void Update()
        {
            currentIntensity = Mathf.MoveTowards(currentIntensity, targetIntensity, Time.unscaledDeltaTime * 0.6f);
            float master = IsMuted ? 0f : 1f;
            float musicScale = MusicVolume * master;
            if (musicSource != null)
                musicSource.volume = musicScale * (1f - currentIntensity * 0.35f);
            if (intenseMusicSource != null)
                intenseMusicSource.volume = musicScale * (currentIntensity * 0.85f);
        }

        private void HandleInfectionChanged(float current, float max)
        {
            float ratio = max > 0f ? Mathf.Clamp01(current / max) : 0f;
            targetIntensity = Mathf.Clamp01((ratio - 0.25f) / 0.65f);
        }

        private void HandleGameStateChanged(GameState state)
        {
            if (state == GameState.MainMenu || state == GameState.Victory || state == GameState.GameOver)
            {
                targetIntensity = 0f;
                StopLoopSfx();
            }
        }

        public void SetMusicVolume(float value)
        {
            MusicVolume = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat("SB_MusicVol", MusicVolume);
            ApplyVolumes();
        }

        public void SetSfxVolume(float value)
        {
            SfxVolume = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat("SB_SfxVol", SfxVolume);
            ApplyVolumes();
        }

        public void SetMuted(bool muted)
        {
            IsMuted = muted;
            PlayerPrefs.SetInt("SB_Muted", muted ? 1 : 0);
            ApplyVolumes();
        }

        private void ApplyVolumes()
        {
            float m = IsMuted ? 0.0001f : Mathf.Max(MusicVolume, 0.0001f);
            float s = IsMuted ? 0.0001f : Mathf.Max(SfxVolume, 0.0001f);

            if (audioMixer != null)
            {
                audioMixer.SetFloat("MusicVolume", Mathf.Log10(m) * 20f);
                audioMixer.SetFloat("SFXVolume", Mathf.Log10(s) * 20f);
            }

            float master = IsMuted ? 0f : 1f;
            if (sfxSource != null) sfxSource.volume = SfxVolume * master;
            if (loopSfxSource != null) loopSfxSource.volume = SfxVolume * master * 0.55f;
        }

        public void PlaySfx(AudioClip clip, float volumeScale = 1f, float pitchJitter = 0.05f)
        {
            if (clip == null || sfxSource == null || IsMuted) return;
            sfxSource.pitch = 1f + Random.Range(-pitchJitter, pitchJitter);
            sfxSource.PlayOneShot(clip, Mathf.Clamp01(volumeScale));
        }

        public void StartHackLoop()
        {
            if (hackLoopClip == null || loopSfxSource == null || IsMuted) return;
            if (loopSfxSource.clip != hackLoopClip || !loopSfxSource.isPlaying)
            {
                loopSfxSource.clip = hackLoopClip;
                loopSfxSource.Play();
            }
        }

        public void StopLoopSfx()
        {
            if (loopSfxSource != null && loopSfxSource.isPlaying)
            {
                loopSfxSource.Stop();
            }
        }

        public void PlayUiHover() => PlaySfx(uiHoverClip, 0.45f, 0.03f);
        public void PlayUiClick() => PlaySfx(uiClickClip, 0.7f, 0.02f);
        public void PlayHackStart() => PlaySfx(hackStartClip, 0.75f, 0.04f);
        public void PlayHackSuccess() => PlaySfx(hackSuccessClip, 0.85f, 0.02f);
        public void PlayHackFail() => PlaySfx(hackFailClip, 0.75f, 0.02f);
        public void PlayMachineWake() => PlaySfx(machineWakeClip, 0.6f, 0.06f);
        public void PlayMachineRevert() => PlaySfx(machineRevertClip, 0.65f, 0.02f);
        public void PlayTurretShoot() => PlaySfx(turretShootClip, 0.55f, 0.08f);
        public void PlayDroneShoot() => PlaySfx(droneShootClip, 0.5f, 0.08f);
        public void PlayHitPlayer() => PlaySfx(hitPlayerClip, 0.85f, 0.04f);
        public void PlayHitMachine() => PlaySfx(hitMachineClip, 0.5f, 0.1f);
        public void PlayMachineDestroy() => PlaySfx(machineDestroyClip, 0.85f, 0.06f);
        public void PlayDoorOpen() => PlaySfx(doorOpenClip, 0.7f, 0.03f);
        public void PlayDoorClose() => PlaySfx(doorCloseClip, 0.65f, 0.03f);
        public void PlayPickupBattery() => PlaySfx(pickupBatteryClip, 0.8f, 0.02f);
        public void PlayPickupLog() => PlaySfx(pickupLogClip, 0.85f, 0.01f);
        public void PlayReactorStart() => PlaySfx(reactorStartClip, 0.9f, 0f);
        public void PlayVictory() => PlaySfx(victoryClip, 0.95f, 0f);
        public void PlayGameOver() => PlaySfx(gameoverClip, 0.9f, 0f);
        public void PlayDash() => PlaySfx(dashClip, 0.8f, 0.06f);
    }
}
