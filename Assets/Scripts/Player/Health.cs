using System;
using UnityEngine;
using StaticBloom.Core;

namespace StaticBloom.Player
{
    public class Health : MonoBehaviour, IDamageable
    {
        [SerializeField] private int maxHealth = 100;
        [SerializeField] private float invulnerabilityDuration = 0.4f;
        [SerializeField] private bool isPlayer;

        public int CurrentHealth { get; private set; }
        public int MaxHealth => maxHealth;
        public bool IsDead => CurrentHealth <= 0;

        public event Action<int, int> OnChanged;
        public event Action<int> OnDamaged;
        public event Action OnDied;

        private float invulnTimer;

        public void Initialize(int maxHp, float invulnTime, bool playerOwner)
        {
            maxHealth = Mathf.Max(1, maxHp);
            invulnerabilityDuration = Mathf.Max(0f, invulnTime);
            isPlayer = playerOwner;
            CurrentHealth = maxHealth;
            invulnTimer = 0f;
            RaiseUpdates();
        }

        private void Awake()
        {
            if (CurrentHealth <= 0)
            {
                CurrentHealth = maxHealth;
            }
        }

        private void Update()
        {
            if (invulnTimer > 0f)
            {
                invulnTimer -= Time.deltaTime;
            }
        }

        public void GrantTemporaryInvulnerability(float seconds)
        {
            if (seconds > invulnTimer) invulnTimer = seconds;
        }

        public bool TakeDamage(int amount)
        {
            if (IsDead || amount <= 0 || invulnTimer > 0f) return false;

            CurrentHealth = Mathf.Max(0, CurrentHealth - amount);
            if (invulnerabilityDuration > 0f)
            {
                invulnTimer = invulnerabilityDuration;
            }

            RaiseUpdates();
            OnDamaged?.Invoke(amount);

            if (isPlayer)
            {
                RunStats.TotalDamageTaken += amount;
                RunStats.RoomDamageTaken += amount;
                GameEvents.RaisePlayerDamaged(amount);
            }

            if (CurrentHealth <= 0)
            {
                OnDied?.Invoke();
            }

            return true;
        }

        public void Heal(int amount)
        {
            if (IsDead || amount <= 0) return;
            CurrentHealth = Mathf.Min(maxHealth, CurrentHealth + amount);
            RaiseUpdates();
        }

        private void RaiseUpdates()
        {
            OnChanged?.Invoke(CurrentHealth, maxHealth);
            if (isPlayer)
            {
                GameEvents.RaiseHealthChanged(CurrentHealth, maxHealth);
            }
        }
    }
}
