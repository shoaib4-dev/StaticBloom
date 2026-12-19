namespace StaticBloom.Core
{
    public interface IState
    {
        void Enter();
        void Tick(float deltaTime);
        void Exit();
    }

    public interface IDamageable
    {
        bool TakeDamage(int amount);
    }

    public interface IHackable
    {
        bool CanHack();
        void BeginHack();
        void EndHack();
        string DisplayName { get; }
        float HackCost { get; }
        float HackDuration { get; }
        float HackChannelTime { get; }
        float InfectionGain { get; }
        bool IsHacked { get; }
        float RemainingHackTime { get; }
        UnityEngine.Transform TargetTransform { get; }
    }

    public interface IInteractable
    {
        string PromptLabel { get; }
        bool CanInteract();
        void Interact(UnityEngine.GameObject interactor);
    }
}
