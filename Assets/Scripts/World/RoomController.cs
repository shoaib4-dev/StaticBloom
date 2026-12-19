using UnityEngine;
using StaticBloom.Core;
using StaticBloom.Data;
using StaticBloom.Machines;
using StaticBloom.Player;

namespace StaticBloom.World
{
    public class RoomController : MonoBehaviour
    {
        [Header("Room Setup")]
        public RoomData roomData;
        public MachineFactory machineFactory;
        public CameraFollow cameraFollow;
        public PlayerController player;
        public ExitTrigger exitTrigger;
        public ReactorCore reactorCore;

        [Header("Prefabs")]
        public GameObject batteryPickupPrefab;
        public GameObject dataLogPickupPrefab;
        public GameObject wallBlockPrefab;
        public GameObject coverPillarPrefab;

        private void Start()
        {
            if (roomData == null && GameManager.Instance != null)
            {
                roomData = GameManager.Instance.GetCurrentRoomData();
            }

            if (roomData == null)
            {
                Debug.LogWarning("RoomController: No RoomData assigned.");
                return;
            }

            RunStats.CurrentRoomIndex = roomData.roomIndex;

            if (player != null)
            {
                player.transform.position = roomData.playerSpawn;
            }

            if (cameraFollow != null)
            {
                cameraFollow.SetBounds(roomData.roomSize);
                if (player != null) cameraFollow.target = player.transform;
                cameraFollow.SnapToTarget();
            }

            if (machineFactory != null)
            {
                machineFactory.SpawnRoomMachines(roomData);
            }

            SpawnPickups();

            if (exitTrigger != null)
            {
                exitTrigger.transform.position = roomData.exitPosition;
                exitTrigger.gameObject.SetActive(!roomData.hasReactorCore);
            }

            if (reactorCore != null)
            {
                reactorCore.gameObject.SetActive(roomData.hasReactorCore);
                if (roomData.hasReactorCore)
                {
                    reactorCore.transform.position = roomData.reactorPosition;
                    reactorCore.Initialize(machineFactory);
                }
            }

            GameEvents.RaiseLogsCountChanged(RunStats.CollectedLogIds.Count, 6);
            if (!string.IsNullOrEmpty(roomData.briefingNote))
            {
                GameEvents.RaiseToast($"{roomData.sectionCode} // {roomData.roomName.ToUpper()} — {roomData.briefingNote}");
            }
        }

        private void SpawnPickups()
        {
            if (batteryPickupPrefab != null && roomData.batteryCells != null)
            {
                foreach (var cell in roomData.batteryCells)
                {
                    Instantiate(batteryPickupPrefab, cell.position, Quaternion.identity, transform);
                }
            }

            if (dataLogPickupPrefab != null && roomData.dataLogs != null)
            {
                foreach (var log in roomData.dataLogs)
                {
                    var go = Instantiate(dataLogPickupPrefab, log.position, Quaternion.identity, transform);
                    var pickup = go.GetComponent<DataLogPickup>();
                    if (pickup != null)
                    {
                        pickup.logId = log.logId;
                        pickup.logTitle = log.title;
                        pickup.logBody = log.body;
                    }
                }
            }
        }
    }
}
