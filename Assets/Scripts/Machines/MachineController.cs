using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using StaticBloom.Core;
using StaticBloom.Data;
using StaticBloom.Player;

namespace StaticBloom.Machines
{
    public class MachineController : MonoBehaviour
    {
        [Header("Data")]
        public MachineData Data;

        [Header("Components")]
        public Health Health;
        public Targeting Targeting;
        public WeaponController Weapon;
        public DroneMotor DroneMotor;
        public DoorController Door;
        public Hackable Hackable;

        [Header("Visuals")]
        public SpriteRenderer chassisRenderer;
        public SpriteRenderer headRenderer;
        public SpriteRenderer lensRenderer;
        public SpriteRenderer sporeOverlayRenderer;
        public SpriteRenderer allyRingRenderer;
        public Light2D statusLight;
        public ParticleSystem destroyParticles;

        public StateMachine StateMachine { get; private set; }
        public MachineDormantState DormantState { get; private set; }
        public MachineInfectedState InfectedState { get; private set; }
        public MachineHackedState HackedState { get; private set; }
        public MachineDestroyedState DestroyedState { get; private set; }

        public MachineLifecycleState LifecycleState { get; private set; } = MachineLifecycleState.Infected;

        private bool initialized;
        private float hitFlashTimer;
        private Transform healthBarFill;
        private GameObject healthBarRoot;

        public void Initialize(MachineData data, bool startDormant, List<Vector2> worldPatrolPoints, LayerMask wallMask, GameObject projectilePrefab)
        {
            Data = data;
            if (Health == null) Health = GetComponent<Health>();
            if (Targeting == null) Targeting = GetComponent<Targeting>();
            if (Weapon == null) Weapon = GetComponent<WeaponController>();
            if (DroneMotor == null) DroneMotor = GetComponent<DroneMotor>();
            if (Door == null) Door = GetComponent<DoorController>();
            if (Hackable == null) Hackable = GetComponent<Hackable>();

            if (Health != null)
            {
                Health.Initialize(data != null ? data.maxHealth : 60, 0f, false);
                Health.OnDamaged += HandleDamaged;
                Health.OnDied += HandleDied;
            }
            if (Targeting != null && data != null)
            {
                Targeting.Initialize(data.detectionRange, data.attackRange, data.memoryDuration, wallMask);
            }
            if (Weapon != null)
            {
                Weapon.Initialize(data, projectilePrefab);
            }
            if (DroneMotor != null && data != null)
            {
                DroneMotor.Initialize(data.moveSpeed, worldPatrolPoints);
            }
            if (Hackable != null)
            {
                Hackable.Initialize(this, data);
            }

            StateMachine = new StateMachine();
            DormantState = new MachineDormantState(this, StateMachine);
            InfectedState = new MachineInfectedState(this, StateMachine);
            HackedState = new MachineHackedState(this, StateMachine);
            DestroyedState = new MachineDestroyedState(this, StateMachine);

            if (startDormant && Door == null)
                StateMachine.Initialize(DormantState);
            else
                StateMachine.Initialize(InfectedState);

            if (Door == null && Health != null)
            {
                CreateWorldHealthBar();
            }

            initialized = true;
        }

        private static Sprite cachedBgSprite;
        private static Sprite cachedFillSprite;

        private static Sprite GetCachedBgSprite()
        {
            if (cachedBgSprite == null)
            {
                Texture2D tex = Texture2D.whiteTexture;
                cachedBgSprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), tex.width);
            }
            return cachedBgSprite;
        }

        private static Sprite GetCachedFillSprite()
        {
            if (cachedFillSprite == null)
            {
                Texture2D tex = Texture2D.whiteTexture;
                cachedFillSprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0f, 0.5f), tex.width);
            }
            return cachedFillSprite;
        }

        private void CreateWorldHealthBar()
        {
            Sprite bgSprite = GetCachedBgSprite();
            Sprite fillSprite = GetCachedFillSprite();

            healthBarRoot = new GameObject("HealthBar");
            healthBarRoot.transform.position = transform.position + new Vector3(0f, 0.92f, 0f);
            healthBarRoot.transform.localScale = new Vector3(1.1f, 0.11f, 1f);
            var bgSr = healthBarRoot.AddComponent<SpriteRenderer>();
            bgSr.sprite = bgSprite;
            bgSr.color = new Color(0.06f, 0.08f, 0.10f, 0.85f);
            bgSr.sortingOrder = 20;

            GameObject fillGo = new GameObject("Fill");
            fillGo.transform.SetParent(healthBarRoot.transform, false);
            fillGo.transform.localPosition = new Vector3(-0.5f, 0f, 0f);
            var fSr = fillGo.AddComponent<SpriteRenderer>();
            fSr.sprite = fillSprite;
            fSr.color = new Color(0.92f, 0.28f, 0.34f, 0.95f);
            fSr.sortingOrder = 21;
            healthBarFill = fillGo.transform;
            healthBarRoot.SetActive(false);
        }

        private void OnDestroy()
        {
            if (healthBarRoot != null) Destroy(healthBarRoot);
            if (Health != null)
            {
                Health.OnDamaged -= HandleDamaged;
                Health.OnDied -= HandleDied;
            }
        }

        private void Update()
        {
            if (!initialized) return;
            if (GameManager.Instance != null && GameManager.Instance.CurrentState != GameState.Playing)
            {
                DroneMotor?.Stop();
                return;
            }

            StateMachine.Tick(Time.deltaTime);
            AnimateVisuals();

            if (healthBarRoot != null)
            {
                healthBarRoot.transform.position = transform.position + new Vector3(0f, 0.95f, 0f);
                healthBarRoot.transform.rotation = Quaternion.identity;
            }

            if (hitFlashTimer > 0f)
            {
                hitFlashTimer -= Time.deltaTime;
                if (hitFlashTimer <= 0f && LifecycleState != MachineLifecycleState.Destroyed)
                {
                    if (chassisRenderer != null) chassisRenderer.color = Color.white;
                    if (headRenderer != null) headRenderer.color = Color.white;
                }
            }
        }

        public void EnterInfectedState()
        {
            if (LifecycleState == MachineLifecycleState.Destroyed) return;
            StateMachine.ChangeState(InfectedState);
        }

        public void EnterHackedState()
        {
            if (LifecycleState == MachineLifecycleState.Destroyed) return;
            StateMachine.ChangeState(HackedState);
        }

        public void WakeUp()
        {
            if (LifecycleState == MachineLifecycleState.Dormant)
            {
                AudioManager.Instance?.PlayMachineWake();
                StaticBloom.World.WorldEffects.Instance?.SpawnFloatingText(transform.position, "ALERT", new Color(0.95f, 0.28f, 0.35f, 1f));
                StateMachine.ChangeState(InfectedState);
            }
        }

        public void SetLifecycleVisuals(MachineLifecycleState state)
        {
            LifecycleState = state;
            Color targetColor;
            float lightIntensity = 1.1f;

            switch (state)
            {
                case MachineLifecycleState.Dormant:
                    targetColor = new Color(0.45f, 0.52f, 0.58f, 1f);
                    lightIntensity = 0.35f;
                    if (sporeOverlayRenderer != null) sporeOverlayRenderer.color = new Color(0.8f, 0.25f, 0.35f, 0.25f);
                    if (allyRingRenderer != null) allyRingRenderer.enabled = false;
                    break;
                case MachineLifecycleState.Infected:
                    targetColor = new Color(1.0f, 0.165f, 0.427f, 1f);
                    lightIntensity = 1.35f;
                    if (sporeOverlayRenderer != null) sporeOverlayRenderer.color = new Color(1.0f, 0.18f, 0.52f, 0.88f);
                    if (allyRingRenderer != null) allyRingRenderer.enabled = false;
                    break;
                case MachineLifecycleState.Hacked:
                    targetColor = new Color(0.02f, 0.95f, 0.61f, 1f);
                    lightIntensity = 1.45f;
                    if (sporeOverlayRenderer != null) sporeOverlayRenderer.color = new Color(0.02f, 0.95f, 0.61f, 0f);
                    if (allyRingRenderer != null)
                    {
                        allyRingRenderer.enabled = true;
                        allyRingRenderer.color = targetColor;
                    }
                    break;
                default:
                    targetColor = new Color(0.25f, 0.28f, 0.32f, 1f);
                    lightIntensity = 0f;
                    if (sporeOverlayRenderer != null) sporeOverlayRenderer.color = new Color(0f, 0f, 0f, 0f);
                    if (allyRingRenderer != null) allyRingRenderer.enabled = false;
                    if (chassisRenderer != null) chassisRenderer.color = new Color(0.35f, 0.35f, 0.38f, 0.65f);
                    if (headRenderer != null) headRenderer.color = new Color(0.35f, 0.35f, 0.38f, 0.65f);
                    break;
            }

            if (lensRenderer != null) lensRenderer.color = targetColor;
            if (statusLight != null)
            {
                statusLight.color = targetColor;
                statusLight.intensity = lightIntensity;
            }
        }

        private void AnimateVisuals()
        {
            if (LifecycleState == MachineLifecycleState.Infected)
            {
                float pulse = 0.75f + 0.25f * Mathf.Sin(Time.time * 4.5f);
                if (statusLight != null) statusLight.intensity = 1.15f * pulse;
            }
            else if (LifecycleState == MachineLifecycleState.Hacked && allyRingRenderer != null && Hackable != null)
            {
                float ratio = Hackable.HackDuration > 0f ? Mathf.Clamp01(Hackable.RemainingHackTime / Hackable.HackDuration) : 0f;
                float s = 0.75f + ratio * 0.45f;
                allyRingRenderer.transform.localScale = new Vector3(s, s, 1f);
                // Flash warning in final 4 seconds
                if (Hackable.RemainingHackTime <= 4f)
                {
                    float flash = Mathf.PingPong(Time.time * 6f, 1f);
                    allyRingRenderer.color = Color.Lerp(new Color(0.95f, 0.62f, 0.25f, 0.9f), new Color(0.18f, 0.92f, 0.65f, 0.9f), flash);
                }
            }
        }

        private void HandleDamaged(int amount)
        {
            if (LifecycleState == MachineLifecycleState.Dormant)
            {
                WakeUp();
            }

            StaticBloom.World.WorldEffects.Instance?.SpawnFloatingText(transform.position, $"-{amount}", new Color(0.96f, 0.72f, 0.38f, 1f));

            TimeController.RequestHitPause(0.03f);
            hitFlashTimer = 0.09f;
            if (chassisRenderer != null) chassisRenderer.color = new Color(1f, 0.55f, 0.55f, 1f);
            if (headRenderer != null) headRenderer.color = new Color(1f, 0.55f, 0.55f, 1f);

            if (healthBarRoot != null && healthBarFill != null && Health != null)
            {
                healthBarRoot.SetActive(Health.CurrentHealth < Health.MaxHealth && !Health.IsDead);
                float ratio = Mathf.Clamp01((float)Health.CurrentHealth / Health.MaxHealth);
                healthBarFill.localScale = new Vector3(ratio, 1f, 1f);
            }
        }

        private void HandleDied()
        {
            if (healthBarRoot != null) healthBarRoot.SetActive(false);
            if (Hackable != null && Hackable.IsHacked)
            {
                GameEvents.RaiseMachineHackEnded(Hackable);
            }
            StateMachine.ChangeState(DestroyedState);
        }

        public void EmitDestroyBurst()
        {
            StaticBloom.World.WorldEffects.Instance?.SpawnShockwave(transform.position, new Color(0.96f, 0.45f, 0.24f, 0.9f), 3.0f, 0.4f);
            TimeController.RequestHitPause(0.08f);
            GameEvents.RaiseScreenShake(0.2f, 0.15f);
            StaticBloom.World.WorldEffects.Instance?.SpawnFloatingText(transform.position, "NEUTRALIZED", new Color(0.96f, 0.65f, 0.32f, 1f));
            if (destroyParticles != null)
            {
                int room = destroyParticles.main.maxParticles - destroyParticles.particleCount;
                if (room > 0) destroyParticles.Emit(Mathf.Clamp(22, 0, room));
            }
        }
    }
}
