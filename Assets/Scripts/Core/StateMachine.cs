namespace StaticBloom.Core
{
    public class StateMachine
    {
        public IState CurrentState { get; private set; }
        public IState PreviousState { get; private set; }

        public void Initialize(IState startingState)
        {
            CurrentState = startingState;
            PreviousState = null;
            CurrentState?.Enter();
        }

        public void ChangeState(IState nextState, bool forceReentry = false)
        {
            if (nextState == null) return;
            if (!forceReentry && CurrentState == nextState) return;

            CurrentState?.Exit();
            PreviousState = CurrentState;
            CurrentState = nextState;
            CurrentState.Enter();
        }

        public void Tick(float deltaTime)
        {
            CurrentState?.Tick(deltaTime);
        }

        public void RevertToPreviousState()
        {
            if (PreviousState != null)
            {
                ChangeState(PreviousState, true);
            }
        }
    }
}
