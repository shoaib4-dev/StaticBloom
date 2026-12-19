using UnityEngine;
using UnityEngine.Rendering.Universal;
using StaticBloom.Core;
using StaticBloom.Player;

namespace StaticBloom.World
{
    public class ExitTrigger : MonoBehaviour
    {
        public SpriteRenderer padLightRenderer;
        public Light2D beaconLight;
        public bool IsUnlocked { get; private set; } = true;

        private bool triggered;

        public void SetUnlocked(bool unlocked)
        {
            IsUnlocked = unlocked;
            Color c = unlocked ? new Color(0.18f, 0.92f, 0.65f, 1f) : new Color(0.92f, 0.55f, 0.2f, 1f);
            if (padLightRenderer != null) padLightRenderer.color = c;
            if (beaconLight != null)
            {
                beaconLight.color = c;
                beaconLight.intensity = unlocked ? 1.4f : 0.65f;
            }
        }

        private void Start()
        {
            SetUnlocked(IsUnlocked);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (triggered || !IsUnlocked) return;
            if (other.GetComponentInParent<PlayerController>() == null) return;

            triggered = true;
            AudioManager.Instance?.PlayUiClick();
            GameManager.Instance?.CompleteCurrentRoom();
        }
    }
}
