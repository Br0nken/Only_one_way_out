using System.Collections.Generic;
using UnityEngine;

public class LevelGeneratorCoordinator : MonoBehaviour
{
    [Header("Префабы комнат")]
    public List<RoomDataHolder> RoomPrefabs;

    [Header("Компоненты генерации")]
    public RoomPlacer roomPlacer;
    public CorridorConnector corridorConnector;
    public LevelDebugGizmos debugGizmos;

    [Header("Настройки")]
    public int MainBranchCount = 5;
    public int BranchCount = 3;
    public int BranchLength = 2;
    public int MicroBranchCount = 2;
    public int MicroBranchLength = 2;

    [Header("Под-зоны")]
    public int SubZoneMainCount = 4;
    public int SubZoneBranchCount = 3;
    public int SubZoneBranchLength = 2;

    public LootManager lootManager;
    public List<RoomData> GeneratedRooms { get; private set; }
    public List<CorridorData> GeneratedCorridors { get; private set; }

    public static LevelGeneratorCoordinator Instance;

    private void Awake()
    {
        Instance = this;
    }

    void Start()
    {
        GenerateCompleteLevel();
    }

    public void GenerateCompleteLevel()
    {
        Debug.Log("=== НАЧАЛО ГЕНЕРАЦИИ УРОВНЯ ===");

        if (corridorConnector == null) corridorConnector = GetComponent<CorridorConnector>();

        // Шаг 1: Очистка предыдущего состояния
        ClearPreviousLevel();

        // Шаг 2: Генерация расположения комнат
        GeneratedRooms = GenerateRoomLayout();

        // Шаг 3: Регистрация комнат в GridManager
        RegisterRoomsInGrid();

        // Шаг 4: Построение коридоров между комнатами
        GeneratedCorridors = BuildCorridors();

        // Шаг 5: Регистрация коридоров в GridManager
        RegisterCorridorsInGrid();

        // Шаг 6: ВАЖНЕЙШИЙ ШАГ - регистрация всех соединений до спавна объектов
        RegisterAllConnections();

        // Шаг 7: Построение графа комнат для навигации
        BuildRoomGraph();

        // Шаг 8: Спавн всех объектов в мире
        SpawnAllObjects();

        // Шаг 9: Инициализация игровых систем
        InitializeGameSystems();

        Debug.Log($"=== УРОВЕНЬ СГЕНЕРИРОВАН: {GeneratedRooms.Count} комнат, {GeneratedCorridors.Count} коридоров ===");
    }

    private void ClearPreviousLevel()
    {
        // Очищаем кэш поиска пути
        if (MonsterPathfinder.Instance != null)
        {
            MonsterPathfinder.Instance.ClearCache();
        }

        // Очищаем граф комнат
        if (RoomGraph.Instance != null)
        {
            RoomGraph.Instance.Clear();
        }

        // Очищаем старые объекты
        if (corridorConnector != null)
        {
            corridorConnector.ClearAllSpawnedObjects();
        }

        // Уничтожаем старые комнаты
        if (GeneratedRooms != null)
        {
            foreach (var room in GeneratedRooms)
            {
                if (room.RoomObject != null)
                {
                    Destroy(room.RoomObject);
                }
            }
        }

        // Очищаем грид
        GridManager.ClearGrid();
    }

    private List<RoomData> GenerateRoomLayout()
    {
        int expectedRoomCount = MainBranchCount + BranchCount * BranchLength +
                       MicroBranchCount * MicroBranchLength +
                       2 * (SubZoneMainCount + SubZoneBranchCount * SubZoneBranchLength) +
                       2;

        RoomPlacer placer = null;

        for (int attempt = 0; attempt < 100; attempt++)
        {
            placer = new RoomPlacer
            {
                subZoneMainCount = SubZoneMainCount,
                subZoneBranchCount = SubZoneBranchCount,
                subZoneBranchLength = SubZoneBranchLength,
                mainBranchCount = MainBranchCount,
                branchCount = BranchCount,
                branchLength = BranchLength,
                microBranchesCount = MicroBranchCount,
                microBranchLength = MicroBranchLength
            };

            placer.GenerateLayout(RoomPrefabs);

            if (placer.placedRooms.Count == expectedRoomCount)
            {
                Debug.Log($"Успешная генерация с попытки {attempt + 1}");
                break;
            }

            Debug.Log($"Попытка {attempt + 1}: создано {placer.placedRooms.Count} из {expectedRoomCount} комнат");
        }

        if (placer == null || placer.placedRooms.Count != expectedRoomCount)
        {
            Debug.LogError("Не удалось сгенерировать нужное количество комнат!");
            return placer?.placedRooms ?? new List<RoomData>();
        }

        roomPlacer = placer;
        return placer.placedRooms;
    }

    private void RegisterRoomsInGrid()
    {
        foreach (var room in GeneratedRooms)
        {
            GridManager.RegisterRoom(room);
        }
        Debug.Log($"[LevelGen] Зарегистрировано {GeneratedRooms.Count} комнат в GridManager");
    }

    private List<CorridorData> BuildCorridors()
    {
        HashSet<Vector2Int> occupiedTiles = new HashSet<Vector2Int>();
        foreach (var room in GeneratedRooms)
        {
            foreach (var tile in room.OccupiedTiles)
            {
                occupiedTiles.Add(tile + room.WorldPosition);
            }
        }

        var corridors = corridorConnector.ConnectRooms(
            roomPlacer.roomPairsToConnect,
            occupiedTiles
        );

        Debug.Log($"[LevelGen] Построено {corridors.Count} коридоров");
        return corridors;
    }

    private void RegisterCorridorsInGrid()
    {
        foreach (var corridor in GeneratedCorridors)
        {
            GridManager.RegisterCorridor(corridor);
        }
        Debug.Log($"[LevelGen] Зарегистрировано {GeneratedCorridors.Count} коридоров в GridManager");
    }

    private void RegisterAllConnections()
    {
        // КРИТИЧЕСКИЙ ШАГ: регистрируем все соединения между тайлами
        GridManager.AutoRegisterAllConnections(GeneratedRooms, GeneratedCorridors);

        // Выводим статистику для отладки
        GridManager.DebugPrintConnections();

        Debug.Log($"[LevelGen] Все соединения зарегистрированы. Всего соединений: {GridManager.TileConnections.Count}");
    }

    private void BuildRoomGraph()
    {
        if (RoomGraph.Instance != null)
        {
            RoomGraph.Instance.BuildGraph(GeneratedRooms, roomPlacer.roomPairsToConnect);
            Debug.Log("[LevelGen] Граф комнат построен");
        }
    }

    private void SpawnAllObjects()
    {
        // Спавним комнаты
        SpawnRoomsInWorld();

        // Спавним коридоры
        corridorConnector.SpawnCorridorPrefabs(GeneratedCorridors, roomPlacer.roomPairsToConnect);

        // Спавним удалители стен
        corridorConnector.SpawnWallRemovers(GeneratedRooms);

        // Генерируем лут
        if (lootManager != null)
        {
            lootManager.GenerateLoot(GeneratedRooms);
        }

        if (MinimapManager.Instance != null)
        {
            MinimapManager.Instance.Generate(
                GeneratedRooms,
                GeneratedCorridors,
                corridorConnector.TileWorldSize
            );
        }

        Debug.Log("[LevelGen] Все объекты созданы");
    }

    private void InitializeGameSystems()
    {
        // Регистрируем комнаты для Day/Night цикла
        RegisterRoomsToDayNight();

        // Инициализируем монстра (теперь все соединения уже зарегистрированы)
        if (MonsterManager.Instance != null)
        {
            MonsterManager.Instance.SetGeneratedRooms(GeneratedRooms);
            Debug.Log("[LevelGen] Монстр инициализирован");
        }

        // Инициализируем RoomVisibilityManager ПОСЛЕ всей генерации
        if (RoomVisibilityManager.Instance != null)
        {
            RoomVisibilityManager.Instance.Initialize();
        }
    }

    private void SpawnRoomsInWorld()
    {
        foreach (var room in GeneratedRooms)
        {
            if (room.PrefabSource != null)
            {
                Vector3 pos = new Vector3(
                    room.WorldPosition.x * corridorConnector.TileWorldSize,
                    room.WorldPosition.y * corridorConnector.TileWorldSize,
                    0f);

                var roomObj = Instantiate(room.PrefabSource.gameObject, pos, Quaternion.identity);
                room.RoomObject = roomObj;

                if (RoomVisibilityManager.Instance != null)
                {
                    RoomVisibilityManager.Instance.RegisterRoom(roomObj);
                }
            }
        }
    }

    private void RegisterRoomsToDayNight()
    {
        if (DayNightCycle.Instance == null) return;

        List<RoomDataHolder> holders = new List<RoomDataHolder>();

        foreach (var room in GeneratedRooms)
        {
            if (room.RoomObject != null)
            {
                var holder = room.RoomObject.GetComponent<RoomDataHolder>();
                if (holder != null)
                {
                    holders.Add(holder);
                }
            }
        }

        DayNightCycle.Instance.RegisterRooms(holders);
    }

    // ========== ПРИНУДИТЕЛЬНОЕ УДАЛЕНИЕ СТЕН ==========

    // Вызывается из RoomVisibilityManager при активации комнаты
    public void ForceRemoveWallsInRoom(GameObject room)
    {
        if (room == null) return;

        StartCoroutine(ForceRemoveWallsCoroutine(room));
    }

    private System.Collections.IEnumerator ForceRemoveWallsCoroutine(GameObject room)
    {
        // Ждём кадр, чтобы физика обновилась после активации
        yield return new WaitForFixedUpdate();

        // Находим все ConnectionPoint этой комнаты через RoomData
        RoomData roomData = GetRoomDataForObject(room);
        if (roomData == null) yield break;

        float tileSize = corridorConnector.TileWorldSize;

        foreach (var conn in roomData.Connections)
        {
            if (conn.IsUsed)
            {
                Vector2Int exitWorldPos = roomData.WorldPosition + conn.LocalPosition;
                Vector2Int directionOffset = DirectionUtils.ToVector2Int(conn.Direction);

                // Основной удалитель стен
                Vector3 wallCheckPos = new Vector3(
                    (exitWorldPos.x + directionOffset.x * 0.2f) * tileSize,
                    (exitWorldPos.y + directionOffset.y * 0.2f) * tileSize,
                    0f);

                ForceRemoveWallsAt(wallCheckPos, new Vector2(1f, 1f), "Wall");

                // Дополнительный удалитель препятствий
                Vector3 extraCheckPos = new Vector3(
                    (exitWorldPos.x + directionOffset.x * 0.3f) * tileSize,
                    (exitWorldPos.y + directionOffset.y * 0.3f) * tileSize,
                    0f);

                Vector2 extraSize;
                if (conn.Direction.IsVertical())
                    extraSize = new Vector2(3f, 1f);
                else
                    extraSize = new Vector2(1f, 3f);

                ForceRemoveWallsAt(extraCheckPos, extraSize, "Obstacle");
            }
        }
    }

    private void ForceRemoveWallsAt(Vector3 position, Vector2 size, string tag)
    {
        Collider2D[] hits = Physics2D.OverlapBoxAll(position, size, 0f);

        foreach (var hit in hits)
        {
            if (hit != null && hit.gameObject != null && hit.CompareTag(tag))
            {
                hit.gameObject.isStatic = false;
                Destroy(hit.gameObject);
                Debug.Log($"[ForceRemove] Удалена стена {hit.name} с тегом {tag} на позиции {hit.transform.position}");
            }
        }
    }

    private RoomData GetRoomDataForObject(GameObject roomObj)
    {
        if (GeneratedRooms == null) return null;

        foreach (var room in GeneratedRooms)
        {
            if (room.RoomObject == roomObj)
                return room;
        }
        return null;
    }

    public void Regenerate()
    {
        GenerateCompleteLevel();
    }
}