using UnityEngine;
using StaticBloom.Core;
using StaticBloom.Data;

namespace StaticBloom.Machines
{
    public class Hackable : MonoBehaviour, IHackable
    {
        private MachineController machine;
        private MachineData data;

        public bool IsHacked { get; private set; }
        public float RemainingHackTime { get; private set; }

        public string DisplayName => data != null ? data.displayName : gameObject.name;
        public float HackCost => data != null ? data.hackCost : 20f;
        public float HackDuration => data != null ? data.hackDuration : 30f;
        public float HackChannelTime => data != null ? data.hackChannelTime : 0.65f;
        public float InfectionGain => data != null ? data.infectionGain : 15f;
        public Transform TargetTransform => transform;

        public void Initialize(MachineController owner, MachineData machineData)
        {
            machine = owner;
            data = machineData;
            IsHacked = false;
            RemainingHackTime = 0f;
        }

        public bool CanHack()
        {
            if (machine == null || data == null || !data.canBeHacked) return false;
            if (IsHacked) return false;
            if (machine.LifecycleState == MachineLifecycleState.Destroyed) return false;
            return true;
        }

        public void BeginHack()
        {
            if (!CanHack()) return;
            IsHacked = true;
            RemainingHackTime = HackDuration;
            machine.EnterHackedState();
        }

        public void TickTimer(float deltaTime)
        {
            if (!IsHacked) return;
            RemainingHackTime -= deltaTime;
            if (RemainingHackTime <= 0f)
            {
                EndHack();
            }
        }

        public void EndHack()
        {
            if (!IsHacked) return;
            IsHacked = false;
            RemainingHackTime = 0f;
            AudioManager.Instance?.PlayMachineRevert();
            GameEvents.RaiseMachineHackEnded(this);
            if (machine != null && machine.LifecycleState != MachineLifecycleState.Destroyed)
            {
                machine.EnterInfectedState();
            }
        }
    }
}
