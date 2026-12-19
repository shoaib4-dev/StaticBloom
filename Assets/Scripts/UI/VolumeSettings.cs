using UnityEngine;
using UnityEngine.UI;
using StaticBloom.Core;

namespace StaticBloom.UI
{
    public class VolumeSettings : MonoBehaviour
    {
        public Slider musicSlider;
        public Slider sfxSlider;
        public Toggle muteToggle;
        public Text musicPercentText;
        public Text sfxPercentText;

        private void Start()
        {
            if (AudioManager.Instance != null)
            {
                if (musicSlider != null)
                    musicSlider.SetValueWithoutNotify(AudioManager.Instance.MusicVolume);
                if (sfxSlider != null)
                    sfxSlider.SetValueWithoutNotify(AudioManager.Instance.SfxVolume);
                if (muteToggle != null)
                    muteToggle.SetIsOnWithoutNotify(AudioManager.Instance.IsMuted);
            }
            RefreshLabels();
        }

        public void OnMusicVolumeChanged(float value)
        {
            AudioManager.Instance?.SetMusicVolume(value);
            RefreshLabels();
        }

        public void OnSfxVolumeChanged(float value)
        {
            AudioManager.Instance?.SetSfxVolume(value);
            RefreshLabels();
        }

        public void OnMuteChanged(bool muted)
        {
            AudioManager.Instance?.SetMuted(muted);
        }

        private void RefreshLabels()
        {
            if (musicPercentText != null && musicSlider != null)
                musicPercentText.text = $"{Mathf.RoundToInt(musicSlider.value * 100f)}%";
            if (sfxPercentText != null && sfxSlider != null)
                sfxPercentText.text = $"{Mathf.RoundToInt(sfxSlider.value * 100f)}%";
        }
    }
}
