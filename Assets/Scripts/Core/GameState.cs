namespace StaticBloom.Core
{
    public enum GameState
    {
        MainMenu,
        Playing,
        Paused,
        Victory,
        GameOver
    }

    public enum MachineType
    {
        SentryTurret,
        PatrolDrone,
        SecurityDoor,
        HeavyTurret
    }

    public enum MachineLifecycleState
    {
        Dormant,
        Infected,
        Hacked,
        Destroyed
    }
}
