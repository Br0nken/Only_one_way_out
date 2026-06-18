using System.Collections.Generic;
using UnityEngine;

public static class GridManager
{
    public static HashSet<Vector2Int> OccupiedTiles { get; private set; } = new HashSet<Vector2Int>();
    public static HashSet<Vector2Int> CorridorTiles { get; private set; } = new HashSet<Vector2Int>();
    public static HashSet<Vector2Int> RoomTiles { get; private set; } = new HashSet<Vector2Int>();
    public static HashSet<(Vector2Int, Vector2Int)> TileConnections = new HashSet<(Vector2Int, Vector2Int)>();

    public static void RegisterRoom(RoomData room)
    {
        foreach (var tile in room.OccupiedTiles)
        {
            Vector2Int worldTile = tile + room.WorldPosition;
            OccupiedTiles.Add(worldTile);
            RoomTiles.Add(worldTile);
        }
    }

    public static void RegisterCorridor(CorridorData corridor)
    {
        foreach (var tile in corridor.Path)
        {
            OccupiedTiles.Add(tile);
            CorridorTiles.Add(tile);
        }
    }

    public static void RegisterTileConnection(Vector2Int a, Vector2Int b)
    {
        // Нормализуем порядок для избежания дубликатов
        var hashA = a.GetHashCode();
        var hashB = b.GetHashCode();

        if (hashA < hashB)
        {
            TileConnections.Add((a, b));
        }
        else if (hashB < hashA)
        {
            TileConnections.Add((b, a));
        }
        else
        {
            // Хеши равны, сравниваем координаты
            if (a.x < b.x || (a.x == b.x && a.y < b.y))
            {
                TileConnections.Add((a, b));
            }
            else
            {
                TileConnections.Add((b, a));
            }
        }
    }

    public static bool HasTileConnection(Vector2Int a, Vector2Int b)
    {
        var hashA = a.GetHashCode();
        var hashB = b.GetHashCode();

        if (hashA < hashB)
        {
            return TileConnections.Contains((a, b));
        }
        else if (hashB < hashA)
        {
            return TileConnections.Contains((b, a));
        }
        else
        {
            if (a.x < b.x || (a.x == b.x && a.y < b.y))
            {
                return TileConnections.Contains((a, b));
            }
            else
            {
                return TileConnections.Contains((b, a));
            }
        }
    }

    public static void AutoRegisterAllConnections(List<RoomData> rooms, List<CorridorData> corridors)
    {
        TileConnections.Clear();

        Debug.Log("[GridManager] === НАЧАЛО АВТОРЕГИСТРАЦИИ СОЕДИНЕНИЙ ===");

        // 1. Регистрируем соединения ТОЛЬКО внутри комнат (между их тайлами)
        foreach (var room in rooms)
        {
            List<Vector2Int> roomWorldTiles = new List<Vector2Int>();
            foreach (var localTile in room.OccupiedTiles)
            {
                roomWorldTiles.Add(room.WorldPosition + localTile);
            }

            // Соединяем только если ОБА тайла принадлежат ЭТОЙ комнате
            foreach (var tile in roomWorldTiles)
            {
                Vector2Int[] neighbours = {
                new Vector2Int(tile.x + 1, tile.y),
                new Vector2Int(tile.x - 1, tile.y),
                new Vector2Int(tile.x, tile.y + 1),
                new Vector2Int(tile.x, tile.y - 1)
            };

                foreach (var neighbour in neighbours)
                {
                    if (roomWorldTiles.Contains(neighbour))
                    {
                        RegisterTileConnection(tile, neighbour);
                    }
                }
            }
        }

        // 2. Регистрируем соединения внутри коридоров (по цепочке)
        foreach (var corridor in corridors)
        {
            for (int i = 0; i < corridor.Path.Count - 1; i++)
            {
                RegisterTileConnection(corridor.Path[i], corridor.Path[i + 1]);
            }
        }

        // 3. Регистрируем ТОЛЬКО соединения через ВЫХОДЫ комнат
        foreach (var room in rooms)
        {
            foreach (var conn in room.Connections)
            {
                if (conn.IsUsed)
                {
                    Vector2Int exitTile = room.WorldPosition + conn.LocalPosition;
                    Vector2Int direction = DirectionUtils.ToVector2Int(conn.Direction);
                    Vector2Int outsideTile = exitTile + direction;

                    // Соединяем только если снаружи есть коридор или другая комната
                    if (CorridorTiles.Contains(outsideTile) || RoomTiles.Contains(outsideTile))
                    {
                        RegisterTileConnection(exitTile, outsideTile);
                        Debug.Log($"[GridManager] Выход: {exitTile} -> {outsideTile}");
                    }
                }
            }
        }

        // 4. НЕ соединяем все соседние тайлы автоматически!
        // Это предотвратит проход через стены

        Debug.Log($"[GridManager] Зарегистрировано соединений: {TileConnections.Count}");
    }

    public static void ClearGrid()
    {
        OccupiedTiles.Clear();
        CorridorTiles.Clear();
        RoomTiles.Clear();
        TileConnections.Clear();
        Debug.Log("[GridManager] Сетка полностью очищена");
    }

    public static void DebugPrintConnections()
    {
        Debug.Log($"[GridManager] === ВСЕ СОЕДИНЕНИЯ ({TileConnections.Count}) ===");
        foreach (var conn in TileConnections)
        {
            Debug.Log($"  {conn.Item1} <-> {conn.Item2}");
        }
    }
}