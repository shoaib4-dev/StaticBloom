using UnityEngine;

namespace StaticBloom.Data
{
    [CreateAssetMenu(fileName = "PlayerConfig", menuName = "StaticBloom/Player Config")]
    public class PlayerConfig : ScriptableObject
    {
        [Header("Movement")]
        public float moveSpeed = 6.2f;
        public float acceleration = 48f;
        public float hackSlowMultiplier = 0.55f;

        [Header("Health")]
        public int maxHealth = 100;
        public float invulnerabilityDuration = 0.45f;

        [Header("Hacking Battery")]
        public float maxBattery = 100f;
        public float startingBattery = 100f;
        public float batteryPerCell = 35f;
        public float passiveBatteryRegen = 1.8f;

        [Header("Fungal Infection")]
        public float maxInfection = 100f;
        public float passiveInfectionDecay = 1.15f;
        public float dangerThreshold = 70f;
        public float hackRange = 5.8f;
    }
}
