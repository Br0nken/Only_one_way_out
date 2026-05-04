using System.Collections.Generic;
using UnityEngine;

public static class GridManager
{
    // Общий реестр занятых тайлов
    public static HashSet<Vector2Int> OccupiedTiles { get; private set; } = new HashSet<Vector2Int>();
    public static HashSet<Vector2Int> CorridorTiles { get; private set; } = new HashSet<Vector2Int>();
    public static HashSet<Vector2Int> RoomTiles { get; private set; } = new HashSet<Vector2Int>();

    // Регистрация комнаты
    public static void RegisterRoom(RoomData room)
    {
        foreach (var tile in room.OccupiedTiles)
        {
            Vector2Int worldTile = tile + room.WorldPosition;
            OccupiedTiles.Add(worldTile);
            RoomTiles.Add(worldTile);
        }

        Debug.Log($"Зарегистрирована комната в {room.WorldPosition} с {room.OccupiedTiles.Count} тайлами");
    }

    // Регистрация коридора
    public static void RegisterCorridor(CorridorData corridor)
    {
        foreach (var tile in corridor.Path)
        {
            OccupiedTiles.Add(tile);
            CorridorTiles.Add(tile);
        }

        Debug.Log($"Зарегистрирован коридор с {corridor.Path.Count} тайлами");
    }

    // Проверка доступности тайла
    public static bool IsTileOccupied(Vector2Int worldTile)
    {
        return OccupiedTiles.Contains(worldTile);
    }

    public static bool IsTileFree(Vector2Int worldTile)
    {
        return !OccupiedTiles.Contains(worldTile);
    }

    // Проверка, поместится ли комната
    public static bool WouldRoomFit(RoomData room)
    {
        foreach (var tile in room.OccupiedTiles)
        {
            Vector2Int worldTile = tile + room.WorldPosition;
            if (IsTileOccupied(worldTile))
            {
                Debug.Log($"Тайл {worldTile} уже занят, комната не поместится");
                return false;
            }
        }
        return true;
    }

    // Проверка, не пересекается ли комната с другими
    public static bool CheckRoomCollision(RoomData room)
    {
        return !WouldRoomFit(room);
    }

    // Найти ближайшее свободное место для комнаты относительно другой комнаты
    public static Vector2Int? FindNearbyPlacement(RoomData anchorRoom, int minDistance = 3, int maxAttempts = 20)
    {
        // Получаем границы якорной комнаты
        BoundsInt anchorBounds = GetRoomBounds(anchorRoom);

        // Пробуем разные направления и расстояния
        List<Direction> directions = new List<Direction>
        {
            Direction.North, Direction.South, Direction.East, Direction.West
        };

        // Перемешиваем направления для разнообразия
        Shuffle(directions);

        foreach (Direction dir in directions)
        {
            for (int distance = minDistance; distance <= minDistance + 3; distance++)
            {
                Vector2Int offset = dir switch
                {
                    Direction.North => new Vector2Int(0, distance),
                    Direction.South => new Vector2Int(0, -distance),
                    Direction.East => new Vector2Int(distance, 0),
                    Direction.West => new Vector2Int(-distance, 0),
                    _ => Vector2Int.zero
                };

                Vector2Int tryPosition = anchorRoom.WorldPosition + offset;

                // Быстрая проверка: не занята ли эта позиция
                if (IsPositionClear(tryPosition, 2))
                {
                    return tryPosition;
                }
            }
        }

        return null;
    }

    // Быстрая проверка области вокруг позиции
    private static bool IsPositionClear(Vector2Int center, int checkRadius)
    {
        for (int x = -checkRadius; x <= checkRadius; x++)
        {
            for (int y = -checkRadius; y <= checkRadius; y++)
            {
                Vector2Int checkTile = new Vector2Int(center.x + x, center.y + y);
                if (IsTileOccupied(checkTile))
                    return false;
            }
        }
        return true;
    }

    // Получить границы комнаты
    public static BoundsInt GetRoomBounds(RoomData room)
    {
        if (room.OccupiedTiles.Count == 0)
            return new BoundsInt(room.WorldPosition.x, room.WorldPosition.y, 0, 1, 1, 1);

        int minX = int.MaxValue, maxX = int.MinValue;
        int minY = int.MaxValue, maxY = int.MinValue;

        foreach (var tile in room.OccupiedTiles)
        {
            Vector2Int worldTile = tile + room.WorldPosition;
            minX = Mathf.Min(minX, worldTile.x);
            maxX = Mathf.Max(maxX, worldTile.x);
            minY = Mathf.Min(minY, worldTile.y);
            maxY = Mathf.Max(maxY, worldTile.y);
        }

        return new BoundsInt(minX, minY, 0, maxX - minX + 1, maxY - minY + 1, 1);
    }

    // Получить случайный тайл внутри комнаты
    public static Vector2Int GetRandomTileInRoom(RoomData room)
    {
        if (room.OccupiedTiles.Count == 0)
            return room.WorldPosition;

        int index = Random.Range(0, room.OccupiedTiles.Count);
        return room.OccupiedTiles[index] + room.WorldPosition;
    }

    // Проверить, находится ли тайл внутри любой комнаты
    public static bool IsTileInsideAnyRoom(Vector2Int worldTile)
    {
        return RoomTiles.Contains(worldTile);
    }

    // Проверить, находится ли тайл внутри коридора
    public static bool IsTileInsideCorridor(Vector2Int worldTile)
    {
        return CorridorTiles.Contains(worldTile);
    }

    // Получить комнату, в которой находится тайл (если есть)
    public static RoomData GetRoomAtTile(Vector2Int worldTile, List<RoomData> allRooms)
    {
        foreach (var room in allRooms)
        {
            foreach (var tile in room.OccupiedTiles)
            {
                if (tile + room.WorldPosition == worldTile)
                    return room;
            }
        }
        return null;
    }

    // Полная очистка сетки
    public static void ClearGrid()
    {
        OccupiedTiles.Clear();
        CorridorTiles.Clear();
        RoomTiles.Clear();
        Debug.Log("Сетка очищена");
    }

    // Статистика
    public static void PrintGridStats()
    {
        Debug.Log($"Статистика сетки: Всего тайлов {OccupiedTiles.Count}, " +
                 $"Комнатных: {RoomTiles.Count}, Коридорных: {CorridorTiles.Count}");
    }

    // Визуализация сетки в Gizmos (для отладки)
    public static void DrawGridGizmos(float tileSize = 1f)
    {
        Gizmos.color = Color.blue;
        foreach (var tile in RoomTiles)
        {
            Vector3 pos = new Vector3(tile.x * tileSize, tile.y * tileSize, 0);
            Gizmos.DrawWireCube(pos, Vector3.one * tileSize * 0.9f);
        }

        Gizmos.color = Color.yellow;
        foreach (var tile in CorridorTiles)
        {
            Vector3 pos = new Vector3(tile.x * tileSize, tile.y * tileSize, 0);
            Gizmos.DrawCube(pos, Vector3.one * tileSize * 0.6f);
        }
    }

    // Вспомогательный метод для перемешивания списка
    private static void Shuffle<T>(List<T> list)
    {
        for (int i = 0; i < list.Count; i++)
        {
            int randomIndex = Random.Range(i, list.Count);
            (list[i], list[randomIndex]) = (list[randomIndex], list[i]);
        }
    }

    public static void DebugAllConnections()
    {
        Debug.Log($"=== ВСЕ СОЕДИНЕНИЯ ({TileConnections.Count}) ===");
        foreach (var conn in TileConnections)
        {
            Debug.Log($"  {conn.Item1} <-> {conn.Item2}");
        }
    }

    public static HashSet<(Vector2Int, Vector2Int)> TileConnections = new HashSet<(Vector2Int, Vector2Int)>();

    // Регистрация прохода
    public static void RegisterTileConnection(Vector2Int a, Vector2Int b)
    {
        // Нормализуем порядок
        if (a.GetHashCode() > b.GetHashCode())
        {
            TileConnections.Add((b, a));
        }
        else
        {
            TileConnections.Add((a, b));
        }
    }

    // Проверка прохода
    public static bool HasTileConnection(Vector2Int a, Vector2Int b)
    {
        if (a.GetHashCode() > b.GetHashCode())
        {
            return TileConnections.Contains((b, a));
        }
        else
        {
            return TileConnections.Contains((a, b));
        }
    }

    // Регистрация всех связей внутри комнаты
    public static void RegisterRoomConnections(RoomData room)
    {
        // Получаем все мировые тайлы комнаты
        List<Vector2Int> worldTiles = new List<Vector2Int>();
        foreach (var localTile in room.OccupiedTiles)
        {
            worldTiles.Add(room.WorldPosition + localTile);
        }

        // Для каждого тайла проверяем соседей внутри комнаты
        foreach (var tile in worldTiles)
        {
            Vector2Int[] neighbours = {
                new Vector2Int(tile.x + 1, tile.y),
                new Vector2Int(tile.x - 1, tile.y),
                new Vector2Int(tile.x, tile.y + 1),
                new Vector2Int(tile.x, tile.y - 1)
            };

            foreach (var neighbour in neighbours)
            {
                if (worldTiles.Contains(neighbour))
                {
                    RegisterTileConnection(tile, neighbour);
                }
            }
        }
    }
}