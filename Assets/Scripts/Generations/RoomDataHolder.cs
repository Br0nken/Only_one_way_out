using System.Collections.Generic;
using UnityEngine;

public class RoomDataHolder : MonoBehaviour
{
    public RoomZoneType ZoneType;
    public RoomInteractiveType Interactive;

    public List<Vector2Int> OccupiedTiles = new List<Vector2Int>();
    public List<ConnectionPoint> Connections = new List<ConnectionPoint>();

    [Header("Loot")]
    public List<Transform> LootSpawnPoints = new List<Transform>();
    [Header("Light")]
    public List<GameObject> Lights;

    public RoomData GetRoomData(Vector2Int worldPos)
    {
        RoomData data = new RoomData
        {
            WorldPosition = worldPos,
            ZoneType = ZoneType,
            Interactive = Interactive,
            OccupiedTiles = new List<Vector2Int>(OccupiedTiles),
            Connections = new List<ConnectionPoint>(),
            PrefabSource = this
        };

        foreach (var c in Connections)
        {
            data.Connections.Add(new ConnectionPoint
            {
                LocalPosition = c.LocalPosition,
                Direction = c.Direction,
                IsUsed = false
            });
        }

        return data;
    }

    public void SetLights(bool on)
    {
        foreach (var l in Lights)
            l.SetActive(on);
    }
}