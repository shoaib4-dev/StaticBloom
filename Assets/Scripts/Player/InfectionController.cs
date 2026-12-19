using System;
using UnityEngine;
using StaticBloom.Core;
using StaticBloom.Data;

namespace StaticBloom.Player
{
    public class InfectionController : MonoBehaviour
    {
        public float CurrentInfection { get; private set; }
        public float MaxInfection { get; private set; } = 100f;
        public float DangerThreshold { get; private set; } = 70f;
        public bool IsFull => CurrentInfection >= MaxInfection - 0.01f;

        public event Action OnFullInfection;

        private float passiveDecay = 1.15f;
        private bool fullTriggered;

        public void Initialize(PlayerConfig config)
        {
            MaxInfection = config != null ? config.maxInfection : 100f;
            DangerThreshold = config != null ? config.dangerThreshold : 70f;
            passiveDecay = config != null ? config.passiveInfectionDecay : 1.15f;
            CurrentInfection = 0f;
            fullTriggered = false;
            RunStats.LastInfection = 0f;
            GameEvents.RaiseInfectionChanged(CurrentInfection, MaxInfection);
        }

        public void Tick(float deltaTime, bool isHacking)
        {
            if (fullTriggered) return;
            if (!isHacking && CurrentInfection > 0f)
            {
                CurrentInfection = Mathf.Max(0f, CurrentInfection - passiveDecay * deltaTime);
                RunStats.LastInfection = CurrentInfection;
                GameEvents.RaiseInfectionChanged(CurrentInfection, MaxInfection);
            }
        }

        public void AddInfection(float amount)
        {
            if (fullTriggered || amount <= 0f) return;
            CurrentInfection = Mathf.Min(MaxInfection, CurrentInfection + amount);
            RunStats.LastInfection = CurrentInfection;
            if (CurrentInfection > RunStats.PeakInfection)
            {
                RunStats.PeakInfection = CurrentInfection;
            }
            GameEvents.RaiseInfectionChanged(CurrentInfection, MaxInfection);

            if (CurrentInfection >= MaxInfection - 0.01f)
            {
                fullTriggered = true;
                OnFullInfection?.Invoke();
            }
        }
    }
}
