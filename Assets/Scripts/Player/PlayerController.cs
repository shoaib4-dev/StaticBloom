using UnityEngine;
using StaticBloom.Core;
using StaticBloom.Data;

namespace StaticBloom.Player
{
    public class PlayerController : MonoBehaviour
    {
        [Header("Configuration")]
        public PlayerConfig config;
        public LayerMask wallLayerMask;

        [Header("Components")]
        public PlayerMovement Movement;
        public Health Health;
        public BatteryController Battery;
        public InfectionController Infection;
        public HackTargeter Targeter;
        public HackingDevice HackingDevice;
        public InputReader InputReader;
        public ParticleSystem hitBurstParticles;
        public SpriteRenderer bodySprite;

        public StateMachine StateMachine { get; private set; }
        public PlayerMoveState MoveState { get; private set; }
        public PlayerHackingState HackingState { get; private set; }
        public PlayerDeadState DeadState { get; private set; }

        private float interactRange = 2.2f;
        private readonly Collider2D[] interactBuffer = new Collider2D[16];
        private Color baseBodyColor = Color.white;
        private float hitFlashTimer;
        private float dashCooldown = 1.15f;
        private float dashCooldownTimer;

        private void Awake()
        {
            if (Movement == null) Movement = GetComponent<PlayerMovement>();
            if (Health == null) Health = GetComponent<Health>();
            if (Battery == null) Battery = GetComponent<BatteryController>();
            if (Infection == null) Infection = GetComponent<InfectionController>();
            if (Targeter == null) Targeter = GetComponent<HackTargeter>();
            if (HackingDevice == null) HackingDevice = GetComponent<HackingDevice>();
            if (InputReader == null) InputReader = GetComponent<InputReader>();

            StateMachine = new StateMachine();
            MoveState = new PlayerMoveState(this, StateMachine);
            HackingState = new PlayerHackingState(this, StateMachine);
            DeadState = new PlayerDeadState(this, StateMachine);
        }

        private void Start()
        {
            if (bodySprite != null) baseBodyColor = bodySprite.color;

            Movement.Initialize(config);
            Health.Initialize(config != null ? config.maxHealth : 100, config != null ? config.invulnerabilityDuration : 0.45f, true);
            Battery.Initialize(config);
            Infection.Initialize(config);
            Targeter.Initialize(config != null ? config.hackRange : 5.8f, wallLayerMask);
            HackingDevice.Initialize(Targeter, Battery, Infection);

            Health.OnDamaged += HandleDamaged;
            Health.OnDied += HandleHealthDied;
            Infection.OnFullInfection += HandleFullInfection;
            InputReader.OnInteractPressed += HandleInteract;
            InputReader.OnPausePressed += HandlePause;
            InputReader.OnDashPressed += HandleDash;
            GameEvents.OnGameStateChanged += HandleGameStateChanged;
            GameEvents.RaiseDashCooldownChanged(1f);

            StateMachine.Initialize(MoveState);
        }

        private void OnDestroy()
        {
            if (Health != null)
            {
                Health.OnDamaged -= HandleDamaged;
                Health.OnDied -= HandleHealthDied;
            }
            if (Infection != null) Infection.OnFullInfection -= HandleFullInfection;
            if (InputReader != null)
            {
                InputReader.OnInteractPressed -= HandleInteract;
                InputReader.OnPausePressed -= HandlePause;
                InputReader.OnDashPressed -= HandleDash;
            }
            GameEvents.OnGameStateChanged -= HandleGameStateChanged;
        }

        private void Update()
        {
            if (GameManager.Instance != null && GameManager.Instance.CurrentState != GameState.Playing)
            {
                Movement.Stop();
                return;
            }

            StateMachine.Tick(Time.deltaTime);

            bool isHacking = StateMachine.CurrentState == HackingState;
            Battery.Tick(Time.deltaTime, isHacking);
            Infection.Tick(Time.deltaTime, isHacking);

            if (dashCooldownTimer > 0f)
            {
                dashCooldownTimer = Mathf.Max(0f, dashCooldownTimer - Time.deltaTime);
                GameEvents.RaiseDashCooldownChanged(1f - (dashCooldownTimer / dashCooldown));
            }

            if (hitFlashTimer > 0f)
            {
                hitFlashTimer -= Time.deltaTime;
                if (bodySprite != null && hitFlashTimer <= 0f)
                {
                    bodySprite.color = baseBodyColor;
                }
            }
        }

        private void HandleDamaged(int amount)
        {
            AudioManager.Instance?.PlayHitPlayer();
            GameEvents.RaiseScreenShake(0.22f, 0.16f);

            if (bodySprite != null)
            {
                bodySprite.color = new Color(1f, 0.45f, 0.45f, 1f);
                hitFlashTimer = 0.14f;
            }

            if (hitBurstParticles != null)
            {
                int room = hitBurstParticles.main.maxParticles - hitBurstParticles.particleCount;
                if (room > 0) hitBurstParticles.Emit(Mathf.Clamp(12, 0, room));
            }
        }

        private void HandleHealthDied()
        {
            StateMachine.ChangeState(DeadState);
            GameManager.Instance?.TriggerGameOver("CRITICAL SUIT INTEGRITY FAILURE — OVERRUN BY INFECTED HARDWARE");
        }

        private void HandleFullInfection()
        {
            StateMachine.ChangeState(DeadState);
            GameManager.Instance?.TriggerGameOver("SPORE CONTAMINATION REACHED 100% — HACKING DECK COMPROMISED");
        }

        private void HandleInteract()
        {
            int count = Physics2D.OverlapCircleNonAlloc(transform.position, interactRange, interactBuffer);
            for (int i = 0; i < count; i++)
            {
                var interactable = interactBuffer[i].GetComponentInParent<IInteractable>();
                if (interactable != null && interactable.CanInteract())
                {
                    interactable.Interact(gameObject);
                    return;
                }
            }
        }

        private void HandlePause()
        {
            GameManager.Instance?.TogglePause();
        }

        private void HandleDash()
        {
            if (GameManager.Instance != null && GameManager.Instance.CurrentState != GameState.Playing) return;
            if (Health.IsDead || dashCooldownTimer > 0f) return;

            dashCooldownTimer = dashCooldown;
            GameEvents.RaiseDashCooldownChanged(0f);
            Movement.StartDash(InputReader.MoveVector, 16.5f, 0.16f);
            Health.GrantTemporaryInvulnerability(0.20f);
            AudioManager.Instance?.PlayDash();
            StaticBloom.World.WorldEffects.Instance?.SpawnShockwave(transform.position, new Color(0.36f, 0.78f, 0.96f, 0.75f), 1.8f, 0.28f);
        }

        private void HandleGameStateChanged(GameState state)
        {
            if (InputReader != null)
            {
                InputReader.SetGameplayEnabled(state == GameState.Playing);
            }
        }
    }
}
