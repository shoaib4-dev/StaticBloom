using UnityEngine;
using StaticBloom.Data;

namespace StaticBloom.Core
{
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [Header("Catalog")]
        public RoomCatalog roomCatalog;

        public GameState CurrentState { get; private set; } = GameState.MainMenu;
        public int CurrentRoomIndex => RunStats.CurrentRoomIndex;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        private void Start()
        {
            string activeScene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
            if (activeScene == "MainMenu")
            {
                SetState(GameState.MainMenu);
            }
            else
            {
                if (roomCatalog != null)
                {
                    for (int i = 0; i < roomCatalog.Count; i++)
                    {
                        var r = roomCatalog.GetRoom(i);
                        if (r != null && r.sceneName == activeScene)
                        {
                            RunStats.CurrentRoomIndex = i;
                            break;
                        }
                    }
                }
                SetState(GameState.Playing);
            }
        }

        private void Update()
        {
            if (CurrentState == GameState.Playing)
            {
                RunStats.TotalElapsedTime += Time.deltaTime;
            }
        }

        public void SetState(GameState nextState)
        {
            if (CurrentState == nextState) return;
            CurrentState = nextState;
            Time.timeScale = (nextState == GameState.Paused) ? 0f : 1f;
            GameEvents.RaiseGameStateChanged(nextState);
        }

        public void StartNewRun(int startingRoomIndex = 0)
        {
            RunStats.ResetRun(startingRoomIndex);
            LoadRoomAtIndex(startingRoomIndex);
        }

        public void LoadRoomAtIndex(int index)
        {
            if (roomCatalog == null)
            {
                Debug.LogError("GameManager: RoomCatalog is missing.");
                return;
            }
            RoomData room = roomCatalog.GetRoom(index);
            if (room == null)
            {
                Debug.LogError($"GameManager: Invalid room index {index}.");
                return;
            }
            RunStats.CurrentRoomIndex = index;
            RunStats.ResetRoomStats(); // Reset room specific stats
            SetState(GameState.Playing);
            SceneLoader.LoadSceneByName(room.sceneName);
        }

        public void CompleteCurrentRoom()
        {
            if (CurrentState != GameState.Playing) return;

            // Trigger Room Clear Event but let the Panel handle the loading flow
            GameEvents.RaiseRoomCleared(RunStats.CurrentRoomIndex);
        }

        public void ProceedToNextRoom()
        {
            if (roomCatalog != null && !roomCatalog.IsLastRoom(RunStats.CurrentRoomIndex))
            {
                LoadRoomAtIndex(RunStats.CurrentRoomIndex + 1);
            }
            else
            {
                TriggerVictory();
            }
        }

        public void TriggerVictory()
        {
            if (CurrentState == GameState.Victory) return;
            CalculateFinalScore();
            AudioManager.Instance?.PlayVictory();
            SetState(GameState.Victory);
        }

        public void TriggerGameOver(string causeOfDeath)
        {
            if (CurrentState == GameState.GameOver || CurrentState == GameState.Victory) return;
            RunStats.DeathCause = causeOfDeath;
            CalculateFinalScore();
            AudioManager.Instance?.PlayGameOver();
            SetState(GameState.GameOver);
        }

        public void TogglePause()
        {
            if (CurrentState == GameState.Playing)
            {
                AudioManager.Instance?.PlayUiClick();
                SetState(GameState.Paused);
            }
            else if (CurrentState == GameState.Paused)
            {
                AudioManager.Instance?.PlayUiClick();
                SetState(GameState.Playing);
            }
        }

        public void RetryCurrentRoom()
        {
            AudioManager.Instance?.PlayUiClick();
            SetState(GameState.Playing);
            SceneLoader.ReloadCurrentScene();
        }

        public void ReturnToMainMenu()
        {
            AudioManager.Instance?.PlayUiClick();
            SetState(GameState.MainMenu);
            SceneLoader.LoadMainMenu();
        }

        public RoomData GetCurrentRoomData()
        {
            return roomCatalog != null ? roomCatalog.GetRoom(RunStats.CurrentRoomIndex) : null;
        }

        private void CalculateFinalScore()
        {
            int logsScore = RunStats.CollectedLogIds.Count * 250;
            int roomProgressScore = (RunStats.CurrentRoomIndex + (CurrentState == GameState.Victory ? 1 : 0)) * 300;
            int timeBonus = Mathf.Max(0, Mathf.RoundToInt(900f - RunStats.TotalElapsedTime * 2f));
            int infectionPenalty = Mathf.RoundToInt(RunStats.PeakInfection * 4f);
            RunStats.FinalScore = Mathf.Max(0, 500 + roomProgressScore + logsScore + timeBonus - infectionPenalty);

            if (RunStats.FinalScore >= 2800 && RunStats.PeakInfection < 65f)
                RunStats.FinalRating = "S";
            else if (RunStats.FinalScore >= 2100)
                RunStats.FinalRating = "A";
            else if (RunStats.FinalScore >= 1400)
                RunStats.FinalRating = "B";
            else
                RunStats.FinalRating = "C";
        }
    }
}
