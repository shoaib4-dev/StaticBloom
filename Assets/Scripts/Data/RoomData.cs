using System;
using System.Collections.Generic;
using UnityEngine;
using StaticBloom.Core;

namespace StaticBloom.Data
{
    [Serializable]
    public class MachineSpawnEntry
    {
        public MachineType machineType;
        public Vector2 position;
        public float initialRotation;
        public bool startDormant;
        public bool doorVertical;
        public List<Vector2> patrolOffsets = new List<Vector2>();
    }

    [Serializable]
    public class PickupSpawnEntry
    {
        public Vector2 position;
    }

    [Serializable]
    public class DataLogSpawnEntry
    {
        public string logId;
        public string title;
        [TextArea(2, 5)]
        public string body;
        public Vector2 position;
    }

    [Serializable]
    public class WallBlockEntry
    {
        public Vector2 position;
        public Vector2 size = Vector2.one;
        public bool isCoverPillar;
    }

    [CreateAssetMenu(fileName = "RoomData", menuName = "StaticBloom/Room Data")]
    public class RoomData : ScriptableObject
    {
        [Header("Section Metadata")]
        public int roomIndex;
        public string sectionCode = "SEC-01";
        public string roomName = "Airlock Receiving";
        public string sceneName = "Room_01";
        public string difficultyTag = "LOW THREAT";
        [TextArea(2, 4)]
        public string briefingNote;
        public float parTime = 90f;

        [Header("Layout & Bounds")]
        public Vector2 roomSize = new Vector2(26f, 16f);
        public Vector2 playerSpawn = new Vector2(-10f, 0f);
        public Vector2 exitPosition = new Vector2(10.5f, 0f);
        public bool hasReactorCore;
        public Vector2 reactorPosition = new Vector2(4f, 0f);

        [Header("Entities")]
        public List<MachineSpawnEntry> machines = new List<MachineSpawnEntry>();
        public List<PickupSpawnEntry> batteryCells = new List<PickupSpawnEntry>();
        public List<DataLogSpawnEntry> dataLogs = new List<DataLogSpawnEntry>();
        public List<WallBlockEntry> walls = new List<WallBlockEntry>();
    }
}
