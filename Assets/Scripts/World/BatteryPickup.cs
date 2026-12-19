using UnityEngine;
using StaticBloom.Core;
using StaticBloom.Player;

namespace StaticBloom.World
{
    public class BatteryPickup : MonoBehaviour
    {
        public float chargeAmount = 35f;
        public ParticleSystem burstParticles;

        private bool collected;
        private Vector3 basePos;

        private void Start()
        {
            basePos = transform.position;
        }

        private void Update()
        {
            if (collected) return;
            transform.position = basePos + new Vector3(0f, Mathf.Sin(Time.time * 3f) * 0.08f, 0f);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (collected) return;
            PlayerController player = other.GetComponentInParent<PlayerController>();
            if (player == null || player.Battery == null) return;

            if (player.Battery.AddCharge(chargeAmount))
            {
                collected = true;
                AudioManager.Instance?.PlayPickupBattery();
                GameEvents.RaiseToast($"+{(int)chargeAmount}% BATTERY CELL");
                WorldEffects.Instance?.SpawnFloatingText(transform.position, $"+{(int)chargeAmount}% BAT", new Color(0.96f, 0.64f, 0.38f, 1f));
                WorldEffects.Instance?.SpawnShockwave(transform.position, new Color(0.96f, 0.64f, 0.38f, 0.75f), 2.0f, 0.3f);

                if (burstParticles != null)
                {
                    burstParticles.transform.SetParent(null);
                    burstParticles.Emit(12);
                    Destroy(burstParticles.gameObject, 1.2f);
                }

                Destroy(gameObject);
            }
            else
            {
                GameEvents.RaiseToast("BATTERY AT 100%");
            }
        }
    }
}
