using StaticBloom.Core;
using StaticBloom.Player;
using UnityEngine;

namespace StaticBloom.Machines
{
    public abstract class MachineState : IState
    {
        protected readonly MachineController machine;
        protected readonly StateMachine stateMachine;

        protected MachineState(MachineController machine, StateMachine sm)
        {
            this.machine = machine;
            this.stateMachine = sm;
        }

        public virtual void Enter() { }
        public virtual void Tick(float deltaTime) { }
        public virtual void Exit() { }
    }

    public class MachineDormantState : MachineState
    {
        public MachineDormantState(MachineController m, StateMachine sm) : base(m, sm) { }

        public override void Enter()
        {
            machine.SetLifecycleVisuals(MachineLifecycleState.Dormant);
            machine.Weapon?.SetLaserVisible(false);
            machine.DroneMotor?.Stop();
            machine.Door?.SetOpen(false, false);
        }

        public override void Tick(float deltaTime)
        {
            if (machine.Targeting == null) return;
            machine.Targeting.FindTarget(false, machine.transform);
            if (machine.Targeting.CurrentTarget != null)
            {
                AudioManager.Instance?.PlayMachineWake();
                stateMachine.ChangeState(machine.InfectedState);
            }
        }
    }

    public class MachineInfectedState : MachineState
    {
        public MachineInfectedState(MachineController m, StateMachine sm) : base(m, sm) { }

        public override void Enter()
        {
            machine.SetLifecycleVisuals(MachineLifecycleState.Infected);
            machine.Door?.SetOpen(false, true);
        }

        public override void Tick(float deltaTime)
        {
            if (machine.Door != null) return;

            machine.Targeting?.FindTarget(false, machine.transform);
            machine.Weapon?.TickWeapon(machine.Targeting, false, deltaTime);

            if (machine.DroneMotor != null)
            {
                if (machine.Targeting != null && machine.Targeting.CurrentTarget != null)
                {
                    machine.DroneMotor.ChaseTarget(machine.Targeting.LastKnownTargetPos, 3.8f, deltaTime);
                }
                else
                {
                    machine.DroneMotor.TickPatrol(deltaTime);
                }
            }
        }
    }

    public class MachineHackedState : MachineState
    {
        public MachineHackedState(MachineController m, StateMachine sm) : base(m, sm) { }

        public override void Enter()
        {
            machine.SetLifecycleVisuals(MachineLifecycleState.Hacked);
            machine.Door?.SetOpen(true, true);
        }

        public override void Tick(float deltaTime)
        {
            machine.Hackable?.TickTimer(deltaTime);

            if (machine.Door != null) return;

            machine.Targeting?.FindTarget(true, machine.transform);
            machine.Weapon?.TickWeapon(machine.Targeting, true, deltaTime);

            if (machine.DroneMotor != null)
            {
                if (machine.Targeting != null && machine.Targeting.CurrentTarget != null)
                {
                    machine.DroneMotor.ChaseTarget(machine.Targeting.LastKnownTargetPos, 3.6f, deltaTime);
                }
                else
                {
                    var player = Object.FindObjectOfType<PlayerController>();
                    if (player != null)
                    {
                        machine.DroneMotor.ChaseTarget(player.transform.position, 2.7f, deltaTime);
                    }
                    else
                    {
                        machine.DroneMotor.HoverIdle(deltaTime);
                    }
                }
            }
        }
    }

    public class MachineDestroyedState : MachineState
    {
        public MachineDestroyedState(MachineController m, StateMachine sm) : base(m, sm) { }

        public override void Enter()
        {
            machine.SetLifecycleVisuals(MachineLifecycleState.Destroyed);
            machine.Weapon?.SetLaserVisible(false);
            machine.DroneMotor?.Stop();

            foreach (var col in machine.GetComponentsInChildren<Collider2D>())
            {
                col.enabled = false;
            }

            AudioManager.Instance?.PlayMachineDestroy();
            GameEvents.RaiseScreenShake(0.18f, 0.12f);
            machine.EmitDestroyBurst();
            Object.Destroy(machine.gameObject, 2.2f);
        }
    }
}
