using System.Collections.Generic;
using UnityEngine;

namespace StaticBloom.Data
{
    [CreateAssetMenu(fileName = "RoomCatalog", menuName = "StaticBloom/Room Catalog")]
    public class RoomCatalog : ScriptableObject
    {
        public List<RoomData> rooms = new List<RoomData>();

        public int Count => rooms != null ? rooms.Count : 0;

        public RoomData GetRoom(int index)
        {
            if (rooms == null || index < 0 || index >= rooms.Count) return null;
            return rooms[index];
        }

        public bool IsLastRoom(int index)
        {
            return rooms != null && index >= rooms.Count - 1;
        }
    }
}
