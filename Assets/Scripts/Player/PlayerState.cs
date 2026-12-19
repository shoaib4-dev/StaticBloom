using StaticBloom.Core;
using UnityEngine;

namespace StaticBloom.Player
{
    public abstract class PlayerState : IState
    {
        protected readonly PlayerController player;
        protected readonly StateMachine stateMachine;

        protected PlayerState(PlayerController player, StateMachine stateMachine)
        {
            this.player = player;
            this.stateMachine = stateMachine;
        }

        public virtual void Enter() { }
        public virtual void Tick(float deltaTime) { }
        public virtual void Exit() { }
    }

    public class PlayerMoveState : PlayerState
    {
        public PlayerMoveState(PlayerController player, StateMachine sm) : base(player, sm) { }

        public override void Tick(float deltaTime)
        {
            if (player.Health.IsDead || player.Infection.IsFull)
            {
                stateMachine.ChangeState(player.DeadState);
                return;
            }

            player.Movement.Move(player.InputReader.MoveVector, false, deltaTime);
            player.Movement.FaceToward(player.InputReader.AimWorldPosition);
            player.Targeter.UpdateTarget(player.InputReader.AimWorldPosition, false, null);

            if (player.InputReader.IsHackHeld && player.HackingDevice.CanStartHack(out IHackable target))
            {
                player.HackingDevice.BeginChannel(target);
                stateMachine.ChangeState(player.HackingState);
            }
        }
    }

    public class PlayerHackingState : PlayerState
    {
        public PlayerHackingState(PlayerController player, StateMachine sm) : base(player, sm) { }

        public override void Tick(float deltaTime)
        {
            if (player.Health.IsDead || player.Infection.IsFull)
            {
                player.HackingDevice.CancelChannel();
                stateMachine.ChangeState(player.DeadState);
                return;
            }

            if (!player.InputReader.IsHackHeld)
            {
                player.HackingDevice.CancelChannel();
                stateMachine.ChangeState(player.MoveState);
                return;
            }

            player.Movement.Move(player.InputReader.MoveVector, true, deltaTime);
            if (player.HackingDevice.ActiveTarget != null && player.HackingDevice.ActiveTarget.TargetTransform != null)
            {
                player.Movement.FaceToward(player.HackingDevice.ActiveTarget.TargetTransform.position);
            }
            player.Targeter.UpdateTarget(player.InputReader.AimWorldPosition, true, player.HackingDevice.ActiveTarget);

            bool completed = player.HackingDevice.TickChannel(deltaTime);
            if (completed || !player.HackingDevice.IsChanneling)
            {
                stateMachine.ChangeState(player.MoveState);
            }
        }

        public override void Exit()
        {
            if (player.HackingDevice.IsChanneling)
            {
                player.HackingDevice.CancelChannel();
            }
        }
    }

    public class PlayerDeadState : PlayerState
    {
        public PlayerDeadState(PlayerController player, StateMachine sm) : base(player, sm) { }

        public override void Enter()
        {
            player.Movement.Stop();
            player.InputReader.SetGameplayEnabled(false);
            foreach (var col in player.GetComponentsInChildren<Collider2D>())
            {
                col.enabled = false;
            }
        }
    }
}
