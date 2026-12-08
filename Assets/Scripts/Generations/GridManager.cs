using System.Collections.Generic;
using UnityEngine;

public static class GridManager
{
    public static HashSet<Vector2Int> OccupiedTiles { get; private set; } = new HashSet<Vector2Int>();
    public static HashSet<Vector2Int> CorridorTiles { get; private set; } = new HashSet<Vector2Int>();
    public static HashSet<Vector2Int> RoomTiles { get; private set; } = new HashSet<Vector2Int>();
    public static HashSet<(Vector2Int, Vector2Int)> TileConnections = new HashSet<(Vector2Int, Vector2Int)>();

    // Раньше на каждый тайл создавался новый Vector2Int[4]
    private static readonly Vector2Int[] Dirs =
    {
        Vector2Int.right, Vector2Int.left, Vector2Int.up, Vector2Int.down
    };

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

        LevelGenLog.Log("[GridManager] === НАЧАЛО АВТОРЕГИСТРАЦИИ СОЕДИНЕНИЙ ===");

        // 1. Соединения ТОЛЬКО внутри комнат (между их тайлами).
        // Раньше Contains выполнялся по List (O(n) на каждую проверку), теперь по HashSet.
        var roomSet = new HashSet<Vector2Int>();
        foreach (var room in rooms)
        {
            roomSet.Clear();
            foreach (var localTile in room.OccupiedTiles)
            {
                roomSet.Add(room.WorldPosition + localTile);
            }

            foreach (var tile in roomSet)
            {
                foreach (var dir in Dirs)
                {
                    Vector2Int neighbour = tile + dir;
                    if (roomSet.Contains(neighbour))
                    {
                        RegisterTileConnection(tile, neighbour);
                    }
                }
            }
        }

        // 2. Соединения внутри коридоров (по цепочке)
        foreach (var corridor in corridors)
        {
            for (int i = 0; i < corridor.Path.Count - 1; i++)
            {
                RegisterTileConnection(corridor.Path[i], corridor.Path[i + 1]);
            }
        }

        // 3. ТОЛЬКО соединения через ВЫХОДЫ комнат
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
                        LevelGenLog.Log($"[GridManager] Выход: {exitTile} -> {outsideTile}");
                    }
                }
            }
        }

        // 4. НЕ соединяем все соседние тайлы автоматически - это предотвращает проход через стены

        LevelGenLog.Log($"[GridManager] Зарегистрировано соединений: {TileConnections.Count}");
    }

    public static void ClearGrid()
    {
        OccupiedTiles.Clear();
        CorridorTiles.Clear();
        RoomTiles.Clear();
        TileConnections.Clear();
        LevelGenLog.Log("[GridManager] Сетка полностью очищена");
    }

    // Вызов вырезается компилятором без символа LEVELGEN_LOGS
    [System.Diagnostics.Conditional("LEVELGEN_LOGS")]
    public static void DebugPrintConnections()
    {
        UnityEngine.Debug.Log($"[GridManager] === ВСЕ СОЕДИНЕНИЯ ({TileConnections.Count}) ===");
        foreach (var conn in TileConnections)
        {
            UnityEngine.Debug.Log($"  {conn.Item1} <-> {conn.Item2}");
        }
    }
}
