using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class RoomGraph : MonoBehaviour
{
    public static RoomGraph Instance;

    private Dictionary<RoomData, List<RoomData>> connections = new Dictionary<RoomData, List<RoomData>>();
    private List<RoomData> allRooms = new List<RoomData>();
    private HashSet<Vector2Int> corridorTiles = new HashSet<Vector2Int>();

    void Awake()
    {
        Instance = this;
    }

    public void BuildGraph(List<RoomData> rooms, List<(RoomData, RoomData)> roomPairs)
    {
        allRooms = rooms;
        connections.Clear();

        foreach (var room in rooms)
        {
            connections[room] = new List<RoomData>();
        }

        foreach (var pair in roomPairs)
        {
            connections[pair.Item1].Add(pair.Item2);
            connections[pair.Item2].Add(pair.Item1);
        }

        // Запоминаем коридорные тайлы
        corridorTiles = new HashSet<Vector2Int>(GridManager.CorridorTiles);

        LevelGenLog.Log($"Построен граф: {rooms.Count} комнат, {roomPairs.Count} соединений, {corridorTiles.Count} коридорных тайлов");
    }

    // Определяем зону (комната или коридор)
    public enum ZoneType
    {
        Room,
        Corridor,
        Unknown
    }

    public (ZoneType type, RoomData room, Vector2Int tile) GetZoneAtTile(Vector2Int worldTile)
    {
        // Сначала проверяем комнаты
        foreach (var room in allRooms)
        {
            foreach (var localTile in room.OccupiedTiles)
            {
                if (room.WorldPosition + localTile == worldTile)
                {
                    return (ZoneType.Room, room, worldTile);
                }
            }
        }

        // Потом коридоры
        if (corridorTiles.Contains(worldTile))
        {
            return (ZoneType.Corridor, null, worldTile);
        }

        return (ZoneType.Unknown, null, worldTile);
    }

    // Получаем ближайшую комнату к тайлу (для коридоров)
    public RoomData GetNearestRoom(Vector2Int tile)
    {
        RoomData nearest = null;
        int minDist = int.MaxValue;

        foreach (var room in allRooms)
        {
            foreach (var localTile in room.OccupiedTiles)
            {
                Vector2Int roomTile = room.WorldPosition + localTile;
                int dist = Mathf.Abs(tile.x - roomTile.x) + Mathf.Abs(tile.y - roomTile.y);
                if (dist < minDist)
                {
                    minDist = dist;
                    nearest = room;
                }
            }
        }

        return nearest;
    }

    public RoomData GetRoomAtTile(Vector2Int worldTile)
    {
        foreach (var room in allRooms)
        {
            foreach (var localTile in room.OccupiedTiles)
            {
                if (room.WorldPosition + localTile == worldTile)
                    return room;
            }
        }
        return null;
    }

    public int GetZoneDistance(RoomData startRoom, Vector2Int targetTile)
    {
        var targetZone = GetZoneAtTile(targetTile);

        if (targetZone.type == ZoneType.Room && targetZone.room != null)
        {
            return GetRoomDistance(startRoom, targetZone.room);
        }
        else if (targetZone.type == ZoneType.Corridor)
        {
            // Коридор считается как "расстояние 0.5" - игрок близко к комнате
            RoomData nearestRoom = GetNearestRoom(targetTile);
            if (nearestRoom != null)
            {
                return GetRoomDistance(startRoom, nearestRoom);
            }
        }

        return int.MaxValue;
    }

    public int GetRoomDistance(RoomData start, RoomData target)
    {
        if (start == target) return 0;

        Queue<RoomData> queue = new Queue<RoomData>();
        Dictionary<RoomData, int> distances = new Dictionary<RoomData, int>();

        queue.Enqueue(start);
        distances[start] = 0;

        while (queue.Count > 0)
        {
            RoomData current = queue.Dequeue();
            int currentDist = distances[current];

            foreach (var neighbor in connections[current])
            {
                if (!distances.ContainsKey(neighbor))
                {
                    distances[neighbor] = currentDist + 1;
                    queue.Enqueue(neighbor);

                    if (neighbor == target)
                        return currentDist + 1;
                }
            }
        }

        return int.MaxValue;
    }

    public List<RoomData> GetRoomsAtDistance(RoomData startRoom, int distance)
    {
        List<RoomData> result = new List<RoomData>();

        foreach (var room in allRooms)
        {
            if (GetRoomDistance(startRoom, room) == distance)
                result.Add(room);
        }

        return result;
    }

    public List<Vector2Int> GetWalkableTilesInRoom(RoomData room)
    {
        List<Vector2Int> tiles = new List<Vector2Int>();
        foreach (var localTile in room.OccupiedTiles)
        {
            tiles.Add(room.WorldPosition + localTile);
        }
        return tiles;
    }

    public List<RoomData> GetNeighbors(RoomData room)
    {
        if (connections.ContainsKey(room))
            return connections[room];
        return new List<RoomData>();
    }

    public Vector2Int GetRandomTileInRoom(RoomData room)
    {
        if (room == null || room.OccupiedTiles.Count == 0) return default;
        var localTile = room.OccupiedTiles[Random.Range(0, room.OccupiedTiles.Count)];
        return room.WorldPosition + localTile;
    }

    public void Clear()
    {
        connections.Clear();
        allRooms.Clear();
        corridorTiles.Clear();
    }
}