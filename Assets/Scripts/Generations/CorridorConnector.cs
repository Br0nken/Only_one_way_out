using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class CorridorConnector : MonoBehaviour
{
    [Header("Префабы коридоров")]
    public GameObject CorridorHorizontal;
    public GameObject CorridorVertical;
    public GameObject CorridorTurnNE;
    public GameObject CorridorTurnNW;
    public GameObject CorridorTurnSE;
    public GameObject CorridorTurnSW;

    [Header("Префабы коридоров мед зоны")]
    public GameObject CorridorHorizontalMed;
    public GameObject CorridorVerticalMed;
    public GameObject CorridorTurnNEMed;
    public GameObject CorridorTurnNWMed;
    public GameObject CorridorTurnSEMed;
    public GameObject CorridorTurnSWMed;

    [Header("Префабы коридоров электро зоны")]
    public GameObject CorridorHorizontalElec;
    public GameObject CorridorVerticalElec;
    public GameObject CorridorTurnNEElec;
    public GameObject CorridorTurnNWElec;
    public GameObject CorridorTurnSEElec;
    public GameObject CorridorTurnSWElec;

    [Header("Настройки")]
    public int MaxCorridorLength = 10;
    public float TileWorldSize = 6f;

    private List<GameObject> spawnedCorridors = new List<GameObject>();
    private List<GameObject> spawnedWallRemovers = new List<GameObject>();

    // Основной метод соединения
    public List<CorridorData> ConnectRooms(
        List<(RoomData, RoomData)> roomPairs,
        HashSet<Vector2Int> occupiedTiles)
    {
        List<CorridorData> allCorridors = new List<CorridorData>();
        HashSet<Vector2Int> blocked = new HashSet<Vector2Int>(occupiedTiles);

        foreach (var pair in roomPairs)
        {
            RoomData roomA = pair.Item1;
            RoomData roomB = pair.Item2;

            if (TryConnectTwoRooms(roomA, roomB, blocked, out CorridorData corridor))
            {
                allCorridors.Add(corridor);

                // Добавляем тайлы коридора в заблокированные
                foreach (var tile in corridor.Path)
                {
                    blocked.Add(tile);
                }

                Debug.Log($"Успешно соединены комнаты: {roomA.WorldPosition} -> {roomB.WorldPosition}, " +
                         $"путь из {corridor.Path.Count} тайлов");
            }
            else
            {
                Debug.LogWarning($"Не удалось соединить комнаты в позициях {roomA.WorldPosition} и {roomB.WorldPosition}");
            }
        }

        return allCorridors;
    }

    // Метод для соединения двух конкретных комнат
    public bool TryConnectTwoRooms(
        RoomData roomA,
        RoomData roomB,
        HashSet<Vector2Int> blocked,
        out CorridorData result)
    {
        result = null;
        var options = new List<(CorridorData data, ConnectionPoint aExit, ConnectionPoint bExit)>();

        // Ищем все возможные комбинации выходов
        foreach (var aExit in roomA.Connections)
        {
            if (aExit.IsUsed) continue;

            foreach (var bExit in roomB.Connections)
            {
                if (bExit.IsUsed) continue;

                Vector2Int aWorld = roomA.WorldPosition + aExit.LocalPosition;
                Vector2Int bWorld = roomB.WorldPosition + bExit.LocalPosition;

                // Проверяем, может быть комнаты уже смежные
                int manhattan = Mathf.Abs(aWorld.x - bWorld.x) + Mathf.Abs(aWorld.y - bWorld.y);
                if (manhattan == 1)
                {
                    bool areOpposite = DirectionUtils.Opposite(aExit.Direction) == bExit.Direction;
                    if (areOpposite && AreDirectlyAdjacent(aWorld, aExit.Direction, bWorld, bExit.Direction))
                    {
                        // Комнаты уже смежные - пустой коридор
                        aExit.IsUsed = true;
                        bExit.IsUsed = true;
                        result = new CorridorData();
                        return true;
                    }
                    continue;
                }

                // Строим коридор
                if (BuildCorridorBetweenExits(roomA, aExit, roomB, bExit, blocked, out CorridorData corridorData))
                {
                    if (corridorData.Path.Count <= MaxCorridorLength)
                    {
                        options.Add((corridorData, aExit, bExit));
                    }
                }
            }
        }

        if (options.Count == 0)
        {
            return false;
        }

        // Выбираем лучший вариант
        int minLen = options.Min(o => o.data.Path.Count);
        var shortest = options.Where(o => o.data.Path.Count == minLen).ToList();
        var chosen = shortest[Random.Range(0, shortest.Count)];

        chosen.aExit.IsUsed = true;
        chosen.bExit.IsUsed = true;
        result = chosen.data;

        AnalyzeCorridorSegments(result, chosen.aExit.Direction, chosen.bExit.Direction);
        return true;
    }

    private bool BuildCorridorBetweenExits(
        RoomData A, ConnectionPoint aExit,
        RoomData B, ConnectionPoint bExit,
        HashSet<Vector2Int> blocked,
        out CorridorData corridorData)
    {
        corridorData = new CorridorData();
        List<(List<Vector2Int> path, int priority)> options = new();

        Vector2Int start = A.WorldPosition + aExit.LocalPosition + DirectionUtils.ToVector2Int(aExit.Direction);
        Vector2Int end = B.WorldPosition + bExit.LocalPosition + DirectionUtils.ToVector2Int(bExit.Direction);

        // Пробуем разные типы коридоров в порядке приоритета
        if (TryStraight(start, end, blocked, out var straightPath))
        {
            options.Add((straightPath, 0)); // Прямой - самый приоритетный
        }

        if (TryL(start, end, aExit.Direction, bExit.Direction, blocked, out var lPath))
        {
            options.Add((lPath, 1)); // L-коридор
        }

        // Z-коридор только для противоположных направлений
        if (DirectionUtils.Opposite(aExit.Direction) == bExit.Direction)
        {
            if (TryZ(start, end, aExit.Direction, blocked, out var zPath))
            {
                options.Add((zPath, 2)); // Z-коридор
            }
        }

        if (options.Count > 0)
        {
            // Выбираем лучший вариант
            var best = options
                .OrderBy(o => o.priority) // Сначала по типу
                .ThenBy(o => o.path.Count) // Потом по длине
                .First();

            corridorData.Path = best.path;
            return corridorData.Path.Count <= MaxCorridorLength;
        }

        return false;
    }

    private bool AreDirectlyAdjacent(
        Vector2Int aExitWorld,
        Direction aDir,
        Vector2Int bExitWorld,
        Direction bDir)
    {
        if (DirectionUtils.Opposite(aDir) != bDir)
            return false;

        int manhattan =
            Mathf.Abs(aExitWorld.x - bExitWorld.x) +
            Mathf.Abs(aExitWorld.y - bExitWorld.y);

        if (manhattan != 1)
            return false;

        Vector2Int dirA = DirectionUtils.ToVector2Int(aDir);
        Vector2Int dirB = DirectionUtils.ToVector2Int(bDir);

        bool aLooksAtB = aExitWorld + dirA == bExitWorld;
        bool bLooksAtA = bExitWorld + dirB == aExitWorld;

        return aLooksAtB && bLooksAtA;
    }

    private bool TryStraight(Vector2Int a, Vector2Int b,
        HashSet<Vector2Int> blocked, out List<Vector2Int> path)
    {
        path = null;

        if (a.x != b.x && a.y != b.y)
            return false;

        path = a.x == b.x
            ? BuildLineY(a, b)
            : BuildLineX(a, b);

        return IsClear(path, blocked);
    }

    private bool TryZ(Vector2Int a, Vector2Int b, Direction dir,
        HashSet<Vector2Int> blocked, out List<Vector2Int> path)
    {
        path = null;

        List<Vector2Int> possiblePath = null;

        if (dir.IsVertical())
        {
            int minY = Mathf.Min(a.y, b.y) + 1;
            int maxY = Mathf.Max(a.y, b.y) - 1;

            for (int midY = minY; midY <= maxY; midY++)
            {
                Vector2Int c1 = new Vector2Int(a.x, midY);
                Vector2Int c2 = new Vector2Int(b.x, midY);

                if (TryComposite(a, c1, c2, b, blocked, out var tempPath))
                {
                    possiblePath = tempPath;
                    break;
                }
            }
        }
        else
        {
            int minX = Mathf.Min(a.x, b.x) + 1;
            int maxX = Mathf.Max(a.x, b.x) - 1;

            for (int midX = minX; midX <= maxX; midX++)
            {
                Vector2Int c1 = new Vector2Int(midX, a.y);
                Vector2Int c2 = new Vector2Int(midX, b.y);

                if (TryComposite(a, c1, c2, b, blocked, out var tempPath))
                {
                    possiblePath = tempPath;
                    break;
                }
            }
        }

        if (possiblePath != null && possiblePath.Count > 0)
        {
            path = possiblePath;
            return true;
        }

        return false;
    }

    private bool TryL(Vector2Int a, Vector2Int b,
      Direction aDir, Direction bDir,
      HashSet<Vector2Int> blocked,
      out List<Vector2Int> path)
    {
        path = null;
        List<List<Vector2Int>> possiblePaths = new List<List<Vector2Int>>();

        // Вариант 1: сначала по направлению выхода A, потом поворот
        Vector2Int corner1;
        if (aDir.IsVertical())
            corner1 = new Vector2Int(a.x, b.y);
        else
            corner1 = new Vector2Int(b.x, a.y);

        if (TryComposite(a, corner1, corner1, b, blocked, out var path1))
        {
            possiblePaths.Add(path1);
        }

        // Вариант 2: сначала перпендикулярно, потом по направлению выхода B
        Vector2Int corner2;
        if (aDir.IsVertical())
            corner2 = new Vector2Int(b.x, a.y);
        else
            corner2 = new Vector2Int(a.x, b.y);

        if (TryComposite(a, corner2, corner2, b, blocked, out var path2))
        {
            possiblePaths.Add(path2);
        }

        if (possiblePaths.Count > 0)
        {
            // Выбираем самый короткий
            path = possiblePaths.OrderBy(p => p.Count).First();
            return true;
        }

        return false;
    }

    private bool TryComposite(
        Vector2Int a,
        Vector2Int c1,
        Vector2Int c2,
        Vector2Int b,
        HashSet<Vector2Int> blocked,
        out List<Vector2Int> path)
    {
        path = new List<Vector2Int>();

        // Первый сегмент
        path.AddRange(a.x != c1.x ? BuildLineX(a, c1) : BuildLineY(a, c1));
        if (path.Count > 1) path.RemoveAt(path.Count - 1); // Убираем последнюю точку (она будет началом следующего)

        // Второй сегмент (если есть)
        if (c1 != c2)
        {
            path.AddRange(c1.x != c2.x ? BuildLineX(c1, c2) : BuildLineY(c1, c2));
            if (path.Count > 1) path.RemoveAt(path.Count - 1);
        }

        // Третий сегмент
        path.AddRange(c2.x != b.x ? BuildLineX(c2, b) : BuildLineY(c2, b));

        return IsClear(path, blocked);
    }

    private List<Vector2Int> BuildLineX(Vector2Int from, Vector2Int to)
    {
        List<Vector2Int> path = new List<Vector2Int>();
        Vector2Int cur = from;
        path.Add(cur);

        int step = cur.x < to.x ? 1 : -1;
        while (cur.x != to.x)
        {
            cur.x += step;
            path.Add(cur);
        }

        return path;
    }

    private List<Vector2Int> BuildLineY(Vector2Int from, Vector2Int to)
    {
        List<Vector2Int> path = new List<Vector2Int>();
        Vector2Int cur = from;
        path.Add(cur);

        int step = cur.y < to.y ? 1 : -1;
        while (cur.y != to.y)
        {
            cur.y += step;
            path.Add(cur);
        }

        return path;
    }

    private bool IsClear(List<Vector2Int> path, HashSet<Vector2Int> blocked)
    {
        // Проверяем все точки пути кроме первой и последней (они рядом с комнатами)
        for (int i = 1; i < path.Count - 1; i++)
        {
            if (blocked.Contains(path[i]))
                return false;
        }

        return true;
    }

    private void AnalyzeCorridorSegments(CorridorData data, Direction startRoomExitDir, Direction endRoomExitDir)
    {
        data.Directions.Clear();
        data.SegmentTypes.Clear();

        if (data.Path.Count == 0) return; // Пустой коридор для смежных комнат

        if (data.Path.Count == 1)
        {
            // Для одного тайла определяем, как он ориентирован
            // Если выходы комнат противоположные по горизонтали - коридор горизонтальный
            // Если противоположные по вертикали - вертикальный

            bool exitsAreOpposite = DirectionUtils.Opposite(startRoomExitDir) == endRoomExitDir;

            if (exitsAreOpposite)
            {
                // Выходы смотрят друг на друга
                if (startRoomExitDir.IsHorizontal())
                {
                    data.Directions.Add(Direction.East); // или West, не важно
                    data.SegmentTypes.Add(SegmentType.Horizontal);
                }
                else
                {
                    data.Directions.Add(Direction.North); // или South
                    data.SegmentTypes.Add(SegmentType.Vertical);
                }
            }
            else
            {
                // Выходы перпендикулярные - это поворот!
                // Определяем тип поворота
                if ((startRoomExitDir == Direction.South && endRoomExitDir == Direction.East) ||
                    (startRoomExitDir == Direction.West && endRoomExitDir == Direction.North))
                {
                    data.Directions.Add(Direction.East);
                    data.SegmentTypes.Add(SegmentType.Turn_SouthEast);
                }
                else if ((startRoomExitDir == Direction.South && endRoomExitDir == Direction.West) ||
                         (startRoomExitDir == Direction.East && endRoomExitDir == Direction.North))
                {
                    data.Directions.Add(Direction.West);
                    data.SegmentTypes.Add(SegmentType.Turn_SouthWest);
                }
                else if ((startRoomExitDir == Direction.North && endRoomExitDir == Direction.East) ||
                         (startRoomExitDir == Direction.West && endRoomExitDir == Direction.South))
                {
                    data.Directions.Add(Direction.East);
                    data.SegmentTypes.Add(SegmentType.Turn_NorthEast);
                }
                else if ((startRoomExitDir == Direction.North && endRoomExitDir == Direction.West) ||
                         (startRoomExitDir == Direction.East && endRoomExitDir == Direction.South))
                {
                    data.Directions.Add(Direction.West);
                    data.SegmentTypes.Add(SegmentType.Turn_NorthWest);
                }
                else
                {
                    // По умолчанию горизонтальный
                    data.Directions.Add(Direction.East);
                    data.SegmentTypes.Add(SegmentType.Horizontal);
                }
            }
            return;
        }

        // Определяем направление движения для каждого сегмента
        for (int i = 0; i < data.Path.Count; i++)
        {
            Direction dir;

            if (i == 0)
            {
                // Первая точка - используем направление выхода
                dir = startRoomExitDir;
            }
            else if (i == data.Path.Count - 1)
            {
                // Последняя точка - используем обратное направление к выходу
                dir = DirectionUtils.Opposite(endRoomExitDir);
            }
            else
            {
                // Средние точки - определяем по движению к следующей точке
                dir = GetDirectionFromTo(data.Path[i], data.Path[i + 1]);
            }

            data.Directions.Add(dir);
        }

        // Определяем тип каждого сегмента
        for (int i = 0; i < data.Path.Count; i++)
        {
            SegmentType type;

            if (data.Path.Count == 1)
            {
                type = SegmentType.DeadEnd;
            }
            else
            {
                Direction? inDir = null;
                Direction? outDir = null;

                // Определяем входящее направление
                if (i == 0)
                {
                    inDir = startRoomExitDir;
                }
                else
                {
                    inDir = GetDirectionFromTo(data.Path[i - 1], data.Path[i]);
                }

                // Определяем исходящее направление
                if (i == data.Path.Count - 1)
                {
                    outDir = DirectionUtils.Opposite(endRoomExitDir);
                }
                else
                {
                    outDir = GetDirectionFromTo(data.Path[i], data.Path[i + 1]);
                }

                type = DetermineSegmentType(inDir, outDir);
            }

            data.SegmentTypes.Add(type);
        }
    }

    private SegmentType DetermineSegmentType(Direction? inDir, Direction? outDir)
    {
        if (!inDir.HasValue && outDir.HasValue)
        {
            return outDir.Value.IsHorizontal() ? SegmentType.Horizontal : SegmentType.Vertical;
        }

        if (inDir.HasValue && !outDir.HasValue)
        {
            return inDir.Value.IsHorizontal() ? SegmentType.Horizontal : SegmentType.Vertical;
        }

        if (inDir.HasValue && outDir.HasValue)
        {
            if (inDir.Value == outDir.Value)
            {
                return inDir.Value.IsHorizontal() ? SegmentType.Horizontal : SegmentType.Vertical;
            }

            // Определяем тип поворота
            if ((inDir.Value == Direction.South && outDir.Value == Direction.East) ||
                (inDir.Value == Direction.West && outDir.Value == Direction.North))
                return SegmentType.Turn_SouthEast;

            if ((inDir.Value == Direction.South && outDir.Value == Direction.West) ||
                (inDir.Value == Direction.East && outDir.Value == Direction.North))
                return SegmentType.Turn_SouthWest;

            if ((inDir.Value == Direction.North && outDir.Value == Direction.East) ||
                (inDir.Value == Direction.West && outDir.Value == Direction.South))
                return SegmentType.Turn_NorthEast;

            if ((inDir.Value == Direction.North && outDir.Value == Direction.West) ||
                (inDir.Value == Direction.East && outDir.Value == Direction.South))
                return SegmentType.Turn_NorthWest;
        }

        return SegmentType.Horizontal; // По умолчанию
    }

    private Direction GetDirectionFromTo(Vector2Int from, Vector2Int to)
    {
        if (to.x > from.x) return Direction.East;
        if (to.x < from.x) return Direction.West;
        if (to.y > from.y) return Direction.North;
        if (to.y < from.y) return Direction.South;
        return Direction.North;
    }

    // Спавн префабов коридоров в мире
    public void SpawnCorridorPrefabs(List<CorridorData> corridors, List<(RoomData, RoomData)> roomPairs)
    {
        ClearExistingCorridors();

        if (corridors.Count != roomPairs.Count)
        {
            Debug.LogError($"Несоответствие: {corridors.Count} коридоров, {roomPairs.Count} пар комнат");
            return;
        }

        for (int corridorIndex = 0; corridorIndex < corridors.Count; corridorIndex++)
        {
            var corridor = corridors[corridorIndex];
            var roomPair = roomPairs[corridorIndex];

            RoomData roomA = roomPair.Item1;
            RoomData roomB = roomPair.Item2;

            // РЕГИСТРИРУЕМ СВЯЗИ МЕЖДУ ТАЙЛАМИ КОРИДОРА
            for (int i = 0; i < corridor.Path.Count - 1; i++)
            {
                GridManager.RegisterTileConnection(corridor.Path[i], corridor.Path[i + 1]);
            }

            // РЕГИСТРИРУЕМ СВЯЗЬ МЕЖДУ КОМНАТОЙ И КОРИДОРОМ
            // Нужно получить первый тайл коридора и тайл выхода из комнаты
            if (corridor.Path.Count > 0)
            {
                // Получаем выходы комнат
                var exitA = GetExitTileForRoom(roomA, corridor);
                var exitB = GetExitTileForRoom(roomB, corridor);

                if (exitA != default)
                    GridManager.RegisterTileConnection(exitA, corridor.Path[0]);

                if (exitB != default && corridor.Path.Count > 0)
                    GridManager.RegisterTileConnection(exitB, corridor.Path[corridor.Path.Count - 1]);
            }

            for (int i = 0; i < corridor.Path.Count; i++)
            {
                GameObject prefab = GetCorridorPrefabByZone(
                    corridor.SegmentTypes[i],
                    roomA.ZoneType,
                    roomB.ZoneType
                );

                if (prefab == null)
                {
                    Debug.LogWarning($"Не найден префаб для типа {corridor.SegmentTypes[i]}, зоны: {roomA.ZoneType}-{roomB.ZoneType}");
                    continue;
                }

                Vector3 pos = new Vector3(
                    corridor.Path[i].x * TileWorldSize,
                    corridor.Path[i].y * TileWorldSize,
                    0f);

                var corridorObj = Instantiate(prefab, pos, Quaternion.identity);
                RoomVisibilityManager.Instance.RegisterRoom(corridorObj);
                corridorObj.name = $"Corridor_{roomA.ZoneType}-{roomB.ZoneType}_{corridor.SegmentTypes[i]}_{i}";
                spawnedCorridors.Add(corridorObj);
            }
        }

        Debug.Log($"Создано {spawnedCorridors.Count} сегментов коридоров");
    }

    public void SpawnWallRemovers(List<RoomData> rooms)
    {
        ClearExistingWallRemovers();

        GameObject wallRemoverPrefab = CreateWallRemoverPrefab("Wall");
        GameObject extraRemoverPrefab = CreateWallRemoverPrefab("Obstacle");

        foreach (var room in rooms)
        {
            foreach (var conn in room.Connections)
            {
                if (conn.IsUsed)
                {
                    Vector2Int exitWorldPos = room.WorldPosition + conn.LocalPosition;
                    Vector2Int directionOffset = DirectionUtils.ToVector2Int(conn.Direction);

                    // Основной удалитель стен
                    Vector3 wallRemovePos = new Vector3(
                        (exitWorldPos.x + directionOffset.x * 0.2f) * TileWorldSize,
                        (exitWorldPos.y + directionOffset.y * 0.2f) * TileWorldSize,
                        0f);

                    var wallRemoverObj = Instantiate(wallRemoverPrefab, wallRemovePos, Quaternion.identity);
                    wallRemoverObj.GetComponent<BoxCollider2D>().size = new Vector2(1f, 1f);
                    wallRemoverObj.name = $"WallRemover_{room.WorldPosition}_{conn.Direction}";
                    spawnedWallRemovers.Add(wallRemoverObj);

                    // Дополнительный удалитель для большей зоны
                    Vector3 extraRemovePos = new Vector3(
                        (exitWorldPos.x + directionOffset.x * 0.3f) * TileWorldSize,
                        (exitWorldPos.y + directionOffset.y * 0.3f) * TileWorldSize,
                        0f);

                    var extraRemoverObj = Instantiate(extraRemoverPrefab, extraRemovePos, Quaternion.identity);
                    var extraCollider = extraRemoverObj.GetComponent<BoxCollider2D>();

                    if (conn.Direction.IsVertical())
                    {
                        extraCollider.size = new Vector2(3f, 1f);
                    }
                    else
                    {
                        extraCollider.size = new Vector2(1f, 3f);
                    }

                    extraRemoverObj.name = $"ExtraRemover_{room.WorldPosition}_{conn.Direction}";
                    spawnedWallRemovers.Add(extraRemoverObj);
                }
            }
        }

        // Очищаем временные префабы
        Destroy(wallRemoverPrefab);
        Destroy(extraRemoverPrefab);

        Debug.Log($"Создано {spawnedWallRemovers.Count} удалителей стен");
    }

    private GameObject CreateWallRemoverPrefab(string targetTag)
    {
        GameObject prefab = new GameObject($"WallRemover_{targetTag}");
        var remover = prefab.AddComponent<WallRemover>();
        remover.TargetTag = targetTag;

        var collider = prefab.AddComponent<BoxCollider2D>();
        collider.isTrigger = true;

        var rb = prefab.AddComponent<Rigidbody2D>();
        rb.isKinematic = true;
        rb.simulated = true;

        return prefab;
    }

    private GameObject GetCorridorPrefabByZone(SegmentType type, RoomZoneType zoneA, RoomZoneType zoneB)
    {
        if (zoneA == RoomZoneType.Electro || zoneB == RoomZoneType.Electro)
        {
            // Electro зона приоритетнее
            return GetElectroCorridorPrefab(type);
        }
        else if (zoneA == RoomZoneType.Med || zoneB == RoomZoneType.Med)
        {
            // Med зона
            return GetMedCorridorPrefab(type);
        }
        else
        {
            // Base зона (или обе Base)
            return GetBaseCorridorPrefab(type);
        }
    }

    private GameObject GetBaseCorridorPrefab(SegmentType type)
    {
        return type switch
        {
            SegmentType.Horizontal => CorridorHorizontal,
            SegmentType.Vertical => CorridorVertical,
            SegmentType.Turn_NorthEast => CorridorTurnNE,
            SegmentType.Turn_NorthWest => CorridorTurnNW,
            SegmentType.Turn_SouthEast => CorridorTurnSE,
            SegmentType.Turn_SouthWest => CorridorTurnSW,
            _ => CorridorHorizontal
        };
    }

    private GameObject GetMedCorridorPrefab(SegmentType type)
    {
        return type switch
        {
            SegmentType.Horizontal => CorridorHorizontalMed,
            SegmentType.Vertical => CorridorVerticalMed,
            SegmentType.Turn_NorthEast => CorridorTurnNEMed,
            SegmentType.Turn_NorthWest => CorridorTurnNWMed,
            SegmentType.Turn_SouthEast => CorridorTurnSEMed,
            SegmentType.Turn_SouthWest => CorridorTurnSWMed,
            _ => CorridorHorizontalMed
        };
    }

    private GameObject GetElectroCorridorPrefab(SegmentType type)
    {
        return type switch
        {
            SegmentType.Horizontal => CorridorHorizontalElec,
            SegmentType.Vertical => CorridorVerticalElec,
            SegmentType.Turn_NorthEast => CorridorTurnNEElec,
            SegmentType.Turn_NorthWest => CorridorTurnNWElec,
            SegmentType.Turn_SouthEast => CorridorTurnSEElec,
            SegmentType.Turn_SouthWest => CorridorTurnSWElec,
            _ => CorridorHorizontalElec
        };
    }

    public void ClearAllSpawnedObjects()
    {
        ClearExistingCorridors();
        ClearExistingWallRemovers();
    }

    private void ClearExistingCorridors()
    {
        foreach (var corridor in spawnedCorridors)
        {
            if (corridor != null) Destroy(corridor);
        }
        spawnedCorridors.Clear();
    }

    private void ClearExistingWallRemovers()
    {
        foreach (var remover in spawnedWallRemovers)
        {
            if (remover != null) Destroy(remover);
        }
        spawnedWallRemovers.Clear();
    }

    public bool CanConnectRooms(RoomData roomA, RoomData roomB, HashSet<Vector2Int> occupiedTiles)
    {
        // Создаем временные копии выходов для проверки (чтобы не портить оригинальные)
        List<ConnectionPoint> tempExitsA = CloneConnectionPoints(roomA.Connections);
        List<ConnectionPoint> tempExitsB = CloneConnectionPoints(roomB.Connections);

        foreach (var exitA in tempExitsA)
        {
            foreach (var exitB in tempExitsB)
            {
                Vector2Int aWorld = roomA.WorldPosition + exitA.LocalPosition;
                Vector2Int bWorld = roomB.WorldPosition + exitB.LocalPosition;

                // Проверяем смежные комнаты (без коридора)
                int manhattan = Mathf.Abs(aWorld.x - bWorld.x) + Mathf.Abs(aWorld.y - bWorld.y);
                if (manhattan == 1)
                {
                    bool areOpposite = DirectionUtils.Opposite(exitA.Direction) == exitB.Direction;
                    if (areOpposite)
                    {
                        // Комнаты смежные - соединение возможно
                        return true;
                    }
                    continue;
                }

                // Пробуем построить коридор
                Vector2Int start = roomA.WorldPosition + exitA.LocalPosition + DirectionUtils.ToVector2Int(exitA.Direction);
                Vector2Int end = roomB.WorldPosition + exitB.LocalPosition + DirectionUtils.ToVector2Int(exitB.Direction);

                // Пробуем разные типы коридоров
                if (CanBuildStraight(start, end, occupiedTiles))
                    return true;

                if (CanBuildL(start, end, exitA.Direction, exitB.Direction, occupiedTiles))
                    return true;

                // Z-коридор только для противоположных направлений
                if (DirectionUtils.Opposite(exitA.Direction) == exitB.Direction)
                {
                    if (CanBuildZ(start, end, exitA.Direction, occupiedTiles))
                        return true;
                }
            }
        }

        return false;
    }

    // Упрощенные методы проверки (без создания полного пути)
    private bool CanBuildStraight(Vector2Int a, Vector2Int b, HashSet<Vector2Int> blocked)
    {
        if (a.x != b.x && a.y != b.y)
            return false;

        List<Vector2Int> path = a.x == b.x ? BuildLineY(a, b) : BuildLineX(a, b);
        return IsClear(path, blocked);
    }

    private bool CanBuildL(Vector2Int a, Vector2Int b, Direction aDir, Direction bDir, HashSet<Vector2Int> blocked)
    {
        // Вариант 1
        Vector2Int corner1 = aDir.IsVertical() ? new Vector2Int(a.x, b.y) : new Vector2Int(b.x, a.y);
        if (CanBuildComposite(a, corner1, corner1, b, blocked))
            return true;

        // Вариант 2
        Vector2Int corner2 = aDir.IsVertical() ? new Vector2Int(b.x, a.y) : new Vector2Int(a.x, b.y);
        if (CanBuildComposite(a, corner2, corner2, b, blocked))
            return true;

        return false;
    }

    private bool CanBuildZ(Vector2Int a, Vector2Int b, Direction dir, HashSet<Vector2Int> blocked)
    {
        if (dir.IsVertical())
        {
            int minY = Mathf.Min(a.y, b.y) + 1;
            int maxY = Mathf.Max(a.y, b.y) - 1;

            for (int midY = minY; midY <= maxY; midY++)
            {
                Vector2Int c1 = new Vector2Int(a.x, midY);
                Vector2Int c2 = new Vector2Int(b.x, midY);

                if (CanBuildComposite(a, c1, c2, b, blocked))
                    return true;
            }
        }
        else
        {
            int minX = Mathf.Min(a.x, b.x) + 1;
            int maxX = Mathf.Max(a.x, b.x) - 1;

            for (int midX = minX; midX <= maxX; midX++)
            {
                Vector2Int c1 = new Vector2Int(midX, a.y);
                Vector2Int c2 = new Vector2Int(midX, b.y);

                if (CanBuildComposite(a, c1, c2, b, blocked))
                    return true;
            }
        }

        return false;
    }

    private bool CanBuildComposite(Vector2Int a, Vector2Int c1, Vector2Int c2, Vector2Int b, HashSet<Vector2Int> blocked)
    {
        List<Vector2Int> path = new List<Vector2Int>();

        path.AddRange(a.x != c1.x ? BuildLineX(a, c1) : BuildLineY(a, c1));
        if (path.Count > 1) path.RemoveAt(path.Count - 1);

        if (c1 != c2)
        {
            path.AddRange(c1.x != c2.x ? BuildLineX(c1, c2) : BuildLineY(c1, c2));
            if (path.Count > 1) path.RemoveAt(path.Count - 1);
        }

        path.AddRange(c2.x != b.x ? BuildLineX(c2, b) : BuildLineY(c2, b));

        return IsClear(path, blocked);
    }

    private List<ConnectionPoint> CloneConnectionPoints(List<ConnectionPoint> original)
    {
        List<ConnectionPoint> clone = new List<ConnectionPoint>();
        foreach (var point in original)
        {
            clone.Add(new ConnectionPoint
            {
                LocalPosition = point.LocalPosition,
                Direction = point.Direction,
                IsUsed = false
            });
        }
        return clone;
    }

    private Vector2Int GetExitTileForRoom(RoomData room, CorridorData corridor)
    {
        foreach (var conn in room.Connections)
        {
            if (conn.IsUsed)
            {
                Vector2Int exitTile = room.WorldPosition + conn.LocalPosition;
                // Проверяем, является ли этот тайл соседним с коридором
                foreach (var corridorTile in corridor.Path)
                {
                    if (Mathf.Abs(exitTile.x - corridorTile.x) + Mathf.Abs(exitTile.y - corridorTile.y) == 1)
                    {
                        return exitTile;
                    }
                }
            }
        }
        return default;
    }
}