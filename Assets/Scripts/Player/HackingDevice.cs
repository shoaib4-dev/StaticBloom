using UnityEngine;
using StaticBloom.Core;

namespace StaticBloom.Player
{
    public class HackingDevice : MonoBehaviour
    {
        [Header("References")]
        public Transform emitterTip;
        public LineRenderer beamLine;
        public ParticleSystem hackBurstParticles;

        private HackTargeter targeter;
        private BatteryController battery;
        private InfectionController infection;

        public IHackable ActiveTarget { get; private set; }
        public bool IsChanneling { get; private set; }
        public float ChannelProgress { get; private set; }

        private float channelElapsed;

        public void Initialize(HackTargeter t, BatteryController b, InfectionController inf)
        {
            targeter = t;
            battery = b;
            infection = inf;
            if (beamLine != null)
            {
                beamLine.enabled = false;
                beamLine.positionCount = 10;
            }
        }

        public bool CanStartHack(out IHackable target)
        {
            target = targeter != null ? targeter.CurrentTarget : null;
            if (target == null || !target.CanHack()) return false;
            if (battery != null && !battery.HasEnough(target.HackCost))
            {
                AudioManager.Instance?.PlayHackFail();
                GameEvents.RaiseToast("INSUFFICIENT BATTERY");
                return false;
            }
            return true;
        }

        public void BeginChannel(IHackable target)
        {
            ActiveTarget = target;
            IsChanneling = true;
            channelElapsed = 0f;
            ChannelProgress = 0f;
            AudioManager.Instance?.PlayHackStart();
            AudioManager.Instance?.StartHackLoop();
            GameEvents.RaiseHackProgressChanged(0f, target.DisplayName);
        }

        public bool TickChannel(float deltaTime)
        {
            if (!IsChanneling || ActiveTarget == null || !ActiveTarget.CanHack())
            {
                CancelChannel();
                return false;
            }

            if (targeter != null && !targeter.IsTargetStillInRange(ActiveTarget))
            {
                AudioManager.Instance?.PlayHackFail();
                GameEvents.RaiseToast("LINK BROKEN — OUT OF RANGE");
                CancelChannel();
                return false;
            }

            float duration = Mathf.Max(0.15f, ActiveTarget.HackChannelTime);
            channelElapsed += deltaTime;
            ChannelProgress = Mathf.Clamp01(channelElapsed / duration);
            GameEvents.RaiseHackProgressChanged(ChannelProgress, ActiveTarget.DisplayName);
            UpdateBeamVisual();

            if (ChannelProgress >= 1f)
            {
                CompleteHack();
                return true;
            }
            return false;
        }

        public void CancelChannel()
        {
            IsChanneling = false;
            ActiveTarget = null;
            ChannelProgress = 0f;
            if (beamLine != null) beamLine.enabled = false;
            AudioManager.Instance?.StopLoopSfx();
            GameEvents.RaiseHackProgressChanged(-1f, string.Empty);
        }

        private void CompleteHack()
        {
            IHackable target = ActiveTarget;
            IsChanneling = false;
            ActiveTarget = null;
            ChannelProgress = 0f;
            if (beamLine != null) beamLine.enabled = false;
            AudioManager.Instance?.StopLoopSfx();
            GameEvents.RaiseHackProgressChanged(-1f, string.Empty);

            if (target == null || !target.CanHack()) return;
            if (battery != null && !battery.Spend(target.HackCost))
            {
                AudioManager.Instance?.PlayHackFail();
                return;
            }

            target.BeginHack();
            infection?.AddInfection(target.InfectionGain);
            RunStats.TotalHacksPerformed++;

            AudioManager.Instance?.PlayHackSuccess();
            GameEvents.RaiseScreenShake(0.14f, 0.08f);
            TimeController.RequestHitPause(0.05f);
            GameEvents.RaiseMachineHacked(target);

            if (target.TargetTransform != null)
            {
                StaticBloom.World.WorldEffects.Instance?.SpawnShockwave(target.TargetTransform.position, new Color(0.18f, 0.92f, 0.65f, 0.9f), 3.4f, 0.45f);
                StaticBloom.World.WorldEffects.Instance?.SpawnFloatingText(target.TargetTransform.position, "OVERRIDDEN // 30s", new Color(0.18f, 0.95f, 0.68f, 1f));
            }

            if (hackBurstParticles != null && target.TargetTransform != null)
            {
                hackBurstParticles.transform.position = target.TargetTransform.position;
                int room = hackBurstParticles.main.maxParticles - hackBurstParticles.particleCount;
                if (room > 0) hackBurstParticles.Emit(Mathf.Clamp(14, 0, room));
            }
        }

        private void UpdateBeamVisual()
        {
            if (beamLine == null || ActiveTarget == null || ActiveTarget.TargetTransform == null) return;
            beamLine.enabled = true;
            Vector3 start = emitterTip != null ? emitterTip.position : transform.position;
            Vector3 end = ActiveTarget.TargetTransform.position;
            Vector3 dir = (end - start).normalized;
            Vector3 perp = new Vector3(-dir.y, dir.x, 0f);

            int count = beamLine.positionCount;
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / (count - 1);
                Vector3 pt = Vector3.Lerp(start, end, t);
                float wave = Mathf.Sin(t * Mathf.PI * 3f - Time.time * 22f) * Mathf.Sin(t * Mathf.PI) * 0.14f;
                beamLine.SetPosition(i, pt + perp * wave);
            }
        }
    }
}
