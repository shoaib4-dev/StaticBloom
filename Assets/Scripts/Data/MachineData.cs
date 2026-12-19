using UnityEngine;
using StaticBloom.Core;

namespace StaticBloom.Data
{
    [CreateAssetMenu(fileName = "MachineData", menuName = "StaticBloom/Machine Data")]
    public class MachineData : ScriptableObject
    {
        [Header("Identity")]
        public MachineType machineType;
        public string displayName = "Sentry Turret";
        public GameObject prefab;

        [Header("Combat & Movement")]
        public int maxHealth = 60;
        public float detectionRange = 8.5f;
        public float attackRange = 7.5f;
        public float fireRate = 1.2f;
        public int damage = 15;
        public float projectileSpeed = 11f;
        public float moveSpeed = 2.8f;
        public float memoryDuration = 2.0f;

        [Header("Hacking Parameters")]
        public bool canBeHacked = true;
        public float hackCost = 22f;
        public float hackDuration = 30f;
        public float hackChannelTime = 0.65f;
        public float infectionGain = 16f;
    }
}
