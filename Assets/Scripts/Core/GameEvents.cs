using System;
using System.Collections.Generic;
using UnityEngine;

namespace StaticBloom.Core
{
    public static class GameEvents
    {
        public static event Action<float, float> OnBatteryChanged;
        public static event Action<float, float> OnInfectionChanged;
        public static event Action<int, int> OnHealthChanged;
        public static event Action<int> OnPlayerDamaged;
        public static event Action<IHackable> OnMachineHacked;
        public static event Action<IHackable> OnMachineHackEnded;
        public static event Action<string, string> OnDataLogCollected;
        public static event Action<int, int> OnLogsCountChanged;
        public static event Action<int> OnRoomCleared;
        public static event Action<GameState> OnGameStateChanged;
        public static event Action<float, string> OnHackProgressChanged;
        public static event Action<float, float> OnScreenShakeRequested;
        public static event Action<float> OnReactorShutdownProgress;
        public static event Action<string> OnToastMessage;
        public static event Action<IHackable> OnTargetHovered;
        public static event Action<float> OnDashCooldownChanged;

        public static void RaiseBatteryChanged(float current, float max) => OnBatteryChanged?.Invoke(current, max);
        public static void RaiseInfectionChanged(float current, float max) => OnInfectionChanged?.Invoke(current, max);
        public static void RaiseHealthChanged(int current, int max) => OnHealthChanged?.Invoke(current, max);
        public static void RaisePlayerDamaged(int amount) => OnPlayerDamaged?.Invoke(amount);
        public static void RaiseMachineHacked(IHackable target) => OnMachineHacked?.Invoke(target);
        public static void RaiseMachineHackEnded(IHackable target) => OnMachineHackEnded?.Invoke(target);
        public static void RaiseDataLogCollected(string title, string body) => OnDataLogCollected?.Invoke(title, body);
        public static void RaiseLogsCountChanged(int collected, int total) => OnLogsCountChanged?.Invoke(collected, total);
        public static void RaiseRoomCleared(int roomIndex) => OnRoomCleared?.Invoke(roomIndex);
        public static void RaiseGameStateChanged(GameState state) => OnGameStateChanged?.Invoke(state);
        public static void RaiseHackProgressChanged(float progress, string label) => OnHackProgressChanged?.Invoke(progress, label);
        public static void RaiseScreenShake(float duration, float magnitude) => OnScreenShakeRequested?.Invoke(duration, magnitude);
        public static void RaiseReactorProgress(float progress) => OnReactorShutdownProgress?.Invoke(progress);
        public static void RaiseToast(string message) => OnToastMessage?.Invoke(message);
        public static void RaiseTargetHovered(IHackable target) => OnTargetHovered?.Invoke(target);
        public static void RaiseDashCooldownChanged(float readyRatio) => OnDashCooldownChanged?.Invoke(readyRatio);
    }

    public static class RunStats
    {
        public static int CurrentRoomIndex;
        public static float TotalElapsedTime;
        public static int TotalHacksPerformed;
        public static float PeakInfection;
        public static float LastInfection;
        public static int TotalDamageTaken;

        // Room specific stats
        public static int RoomDamageTaken;
        public static int RoomHacks;
        public static int RoomMachinesDestroyed;
        public static float RoomTime;

        public static string DeathCause = string.Empty;
        public static int FinalScore;
        public static string FinalRating = "B";
        public static readonly HashSet<string> CollectedLogIds = new HashSet<string>();

        public static void ResetRun(int startRoomIndex = 0)
        {
            CurrentRoomIndex = startRoomIndex;
            TotalElapsedTime = 0f;
            TotalHacksPerformed = 0;
            TotalDamageTaken = 0;
            PeakInfection = 0f;
            LastInfection = 0f;
            DeathCause = string.Empty;
            FinalScore = 0;
            FinalRating = "B";
            CollectedLogIds.Clear();
            ResetRoomStats();
        }

        public static void ResetRoomStats()
        {
            RoomDamageTaken = 0;
            RoomHacks = 0;
            RoomMachinesDestroyed = 0;
            RoomTime = 0f;
        }
    }
}
