using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using StaticBloom.Core;
using StaticBloom.Data;
using StaticBloom.Machines;

namespace StaticBloom.World
{
    public class ReactorCore : MonoBehaviour, IInteractable
    {
        [Header("Settings")]
        public float shutdownDuration = 22f;

        [Header("Visuals")]
        public SpriteRenderer coreGlowRenderer;
        public Light2D coreLight;
        public ParticleSystem reactorParticles;

        public bool IsShuttingDown { get; private set; }
        public bool IsComplete { get; private set; }
        public float Progress { get; private set; }

        public string PromptLabel => "[E] INITIATE CORE SHUTDOWN";

        private MachineFactory machineFactory;
        private bool waveTwoSpawned;

        public void Initialize(MachineFactory factory)
        {
            machineFactory = factory;
        }

        public bool CanInteract() => !IsShuttingDown && !IsComplete;

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (CanInteract() && other.GetComponentInParent<StaticBloom.Player.PlayerController>() != null)
            {
                GameEvents.RaiseToast(PromptLabel);
            }
        }

        public void Interact(GameObject interactor)
        {
            if (!CanInteract()) return;
            IsShuttingDown = true;
            Progress = 0f;
            AudioManager.Instance?.PlayReactorStart();
            GameEvents.RaiseScreenShake(0.35f, 0.14f);
            GameEvents.RaiseToast("REACTOR SHUTDOWN INITIATED — HOLD POSITION");
            GameEvents.RaiseReactorProgress(0f);

            // Wake all dormant machines in the reactor hall
            if (machineFactory != null)
            {
                foreach (var m in machineFactory.LiveMachines)
                {
                    if (m != null) m.WakeUp();
                }

                // Spawn reinforcement patrol drone on far side
                machineFactory.SpawnMachine(new MachineSpawnEntry
                {
                    machineType = MachineType.PatrolDrone,
                    position = (Vector2)transform.position + new Vector2(5.5f, 4.5f),
                    patrolOffsets = new List<Vector2>
                    {
                        Vector2.zero,
                        new Vector2(-4f, -4f),
                        new Vector2(-4f, 0f)
                    }
                });
            }
        }

        private void Update()
        {
            if (GameManager.Instance != null && GameManager.Instance.CurrentState != GameState.Playing) return;

            if (coreGlowRenderer != null)
            {
                if (!IsShuttingDown && !IsComplete)
                {
                    float pulse = 0.7f + 0.3f * Mathf.Sin(Time.time * 3f);
                    coreGlowRenderer.color = new Color(0.95f * pulse, 0.30f * pulse, 0.25f, 1f);
                }
                else if (IsShuttingDown)
                {
                    Color c = Color.Lerp(new Color(0.95f, 0.38f, 0.22f, 1f), new Color(0.22f, 0.92f, 0.78f, 1f), Progress);
                    coreGlowRenderer.color = c;
                    if (coreLight != null)
                    {
                        coreLight.color = c;
                        coreLight.intensity = 1.6f + Mathf.Sin(Time.time * 10f) * 0.35f;
                    }
                }
            }

            if (!IsShuttingDown || IsComplete) return;

            Progress += Time.deltaTime / Mathf.Max(5f, shutdownDuration);
            GameEvents.RaiseReactorProgress(Mathf.Clamp01(Progress));

            if (!waveTwoSpawned && Progress >= 0.48f)
            {
                waveTwoSpawned = true;
                GameEvents.RaiseToast("SPORE SURGE DETECTED — DRONE INBOUND");
                GameEvents.RaiseScreenShake(0.25f, 0.1f);
                if (machineFactory != null)
                {
                    machineFactory.SpawnMachine(new MachineSpawnEntry
                    {
                        machineType = MachineType.PatrolDrone,
                        position = (Vector2)transform.position + new Vector2(5.5f, -4.5f),
                        patrolOffsets = new List<Vector2>
                        {
                            Vector2.zero,
                            new Vector2(-5f, 4f),
                            new Vector2(0f, 4f)
                        }
                    });
                }
            }

            if (Progress >= 1f)
            {
                IsComplete = true;
                IsShuttingDown = false;
                GameEvents.RaiseReactorProgress(1f);
                if (reactorParticles != null) reactorParticles.Emit(30);
                GameManager.Instance?.TriggerVictory();
            }
        }
    }
}
