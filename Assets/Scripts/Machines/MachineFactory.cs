using System.Collections.Generic;
using UnityEngine;
using StaticBloom.Core;
using StaticBloom.Data;

namespace StaticBloom.Machines
{
    public class MachineFactory : MonoBehaviour
    {
        [Header("Machine Catalog")]
        public List<MachineData> machineConfigs = new List<MachineData>();
        public GameObject projectilePrefab;
        public LayerMask wallLayerMask;

        public Transform Container { get; private set; }
        public List<MachineController> LiveMachines { get; } = new List<MachineController>();

        private void Awake()
        {
            GameObject containerGo = new GameObject("Machines_Container");
            containerGo.transform.SetParent(transform);
            Container = containerGo.transform;
        }

        public MachineData GetData(MachineType type)
        {
            foreach (var cfg in machineConfigs)
            {
                if (cfg != null && cfg.machineType == type) return cfg;
            }
            return null;
        }

        public MachineController SpawnMachine(MachineSpawnEntry entry)
        {
            MachineData data = GetData(entry.machineType);
            if (data == null || data.prefab == null)
            {
                Debug.LogError($"MachineFactory: Missing MachineData or prefab for {entry.machineType}");
                return null;
            }

            Quaternion rot = Quaternion.Euler(0f, 0f, entry.doorVertical ? 90f : entry.initialRotation);
            GameObject instance = Instantiate(data.prefab, entry.position, rot, Container);
            MachineController mc = instance.GetComponent<MachineController>();
            if (mc == null) mc = instance.AddComponent<MachineController>();

            List<Vector2> worldWaypoints = new List<Vector2>();
            if (entry.patrolOffsets != null && entry.patrolOffsets.Count > 0)
            {
                foreach (var off in entry.patrolOffsets)
                {
                    worldWaypoints.Add(entry.position + off);
                }
            }
            else
            {
                worldWaypoints.Add(entry.position);
            }

            mc.Initialize(data, entry.startDormant, worldWaypoints, wallLayerMask, projectilePrefab);
            LiveMachines.Add(mc);
            return mc;
        }

        public void SpawnRoomMachines(RoomData roomData)
        {
            ClearAllMachines();
            if (roomData == null || roomData.machines == null) return;

            foreach (var entry in roomData.machines)
            {
                SpawnMachine(entry);
            }
        }

        public void ClearAllMachines()
        {
            for (int i = LiveMachines.Count - 1; i >= 0; i--)
            {
                if (LiveMachines[i] != null) Destroy(LiveMachines[i].gameObject);
            }
            LiveMachines.Clear();
        }
    }
}
