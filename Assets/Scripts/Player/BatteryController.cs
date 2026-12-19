using UnityEngine;
using StaticBloom.Core;
using StaticBloom.Data;

namespace StaticBloom.Player
{
    public class BatteryController : MonoBehaviour
    {
        public float CurrentBattery { get; private set; }
        public float MaxBattery { get; private set; } = 100f;

        private float passiveRegen = 1.8f;

        public void Initialize(PlayerConfig config)
        {
            MaxBattery = config != null ? config.maxBattery : 100f;
            CurrentBattery = config != null ? config.startingBattery : 100f;
            passiveRegen = config != null ? config.passiveBatteryRegen : 1.8f;
            GameEvents.RaiseBatteryChanged(CurrentBattery, MaxBattery);
        }

        public void Tick(float deltaTime, bool isHacking)
        {
            if (!isHacking && CurrentBattery < MaxBattery)
            {
                CurrentBattery = Mathf.Min(MaxBattery, CurrentBattery + passiveRegen * deltaTime);
                GameEvents.RaiseBatteryChanged(CurrentBattery, MaxBattery);
            }
        }

        public bool HasEnough(float amount) => CurrentBattery >= amount - 0.01f;

        public bool Spend(float amount)
        {
            if (!HasEnough(amount)) return false;
            CurrentBattery = Mathf.Max(0f, CurrentBattery - amount);
            GameEvents.RaiseBatteryChanged(CurrentBattery, MaxBattery);
            return true;
        }

        public bool AddCharge(float amount)
        {
            if (CurrentBattery >= MaxBattery - 0.01f) return false;
            CurrentBattery = Mathf.Min(MaxBattery, CurrentBattery + amount);
            GameEvents.RaiseBatteryChanged(CurrentBattery, MaxBattery);
            return true;
        }
    }
}
