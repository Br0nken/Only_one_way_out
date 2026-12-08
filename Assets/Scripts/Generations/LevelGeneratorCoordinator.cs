using System.Collections;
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

    [Header("Загрузка")]
    [Tooltip("Разносить генерацию по кадрам, чтобы первый кадр сцены не ждал весь уровень")]
    public bool SpreadOverFrames = true;
    [Tooltip("Сколько миллисекунд генерации допускается за один кадр")]
    public float FrameBudgetMs = 8f;
    [Tooltip("Не 0 = фиксирует Random. Для сравнения версий используйте вместе с SpreadOverFrames = false")]
    public int DebugSeed = 0;

    public LootManager lootManager;
    public List<RoomData> GeneratedRooms { get; private set; }
    public List<CorridorData> GeneratedCorridors { get; private set; }

    /// <summary>true, когда уровень полностью сгенерирован и все системы инициализированы.</summary>
    public bool IsReady { get; private set; }
    public event System.Action OnLevelGenerated;

    public static LevelGeneratorCoordinator Instance;

    /// <summary>true, пока координатор существует и уровень ещё не готов. Для защиты в Update других скриптов.</summary>
    public static bool IsLevelLoading => Instance != null && !Instance.IsReady;

    private float _sliceStart;

    private void Awake()
    {
        Instance = this;
    }

    private IEnumerator Start()
    {
        yield return GenerateCompleteLevelRoutine(SpreadOverFrames);
    }

    /// <summary>Синхронная генерация целиком, как было раньше.</summary>
    public void GenerateCompleteLevel()
    {
        var routine = GenerateCompleteLevelRoutine(false);
        while (routine.MoveNext()) { }
    }

    public void Regenerate()
    {
        GenerateCompleteLevel();
    }

    /// <summary>Перегенерация с разнесением по кадрам.</summary>
    public Coroutine RegenerateOverFrames()
    {
        return StartCoroutine(GenerateCompleteLevelRoutine(true));
    }

    private void BeginSlice()
    {
        _sliceStart = Time.realtimeSinceStartup;
    }

    private bool OverBudget()
    {
        return (Time.realtimeSinceStartup - _sliceStart) * 1000f >= FrameBudgetMs;
    }

    private IEnumerator GenerateCompleteLevelRoutine(bool spread)
    {
        IsReady = false;
        if (DebugSeed != 0) Random.InitState(DebugSeed);
        BeginSlice();

        LevelGenLog.Log("=== НАЧАЛО ГЕНЕРАЦИИ УРОВНЯ ===");

        if (corridorConnector == null) corridorConnector = GetComponent<CorridorConnector>();

        // Шаг 1: Очистка предыдущего состояния
        ClearPreviousLevel();

        // Шаг 2: Генерация расположения комнат (до 100 попыток; между попытками отдаём кадр)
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
                LevelGenLog.Log($"Успешная генерация с попытки {attempt + 1}");
                break;
            }

            LevelGenLog.Log($"Попытка {attempt + 1}: создано {placer.placedRooms.Count} из {expectedRoomCount} комнат");

            if (spread && OverBudget()) { yield return null; BeginSlice(); }
        }

        if (placer == null || placer.placedRooms.Count != expectedRoomCount)
        {
            Debug.LogError("Не удалось сгенерировать нужное количество комнат!");
            GeneratedRooms = placer?.placedRooms ?? new List<RoomData>();
            GeneratedCorridors = new List<CorridorData>();
            yield break; // IsReady остаётся false: уровень непригоден
        }
        else
        {
            roomPlacer = placer;
            GeneratedRooms = placer.placedRooms;
        }

        if (spread && OverBudget()) { yield return null; BeginSlice(); }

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

        if (spread && OverBudget()) { yield return null; BeginSlice(); }

        // Шаг 8: Спавн всех объектов в мире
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

            if (spread && OverBudget()) { yield return null; BeginSlice(); }
        }

        corridorConnector.SpawnCorridorPrefabs(GeneratedCorridors, roomPlacer.roomPairsToConnect);
        if (spread && OverBudget()) { yield return null; BeginSlice(); }

        corridorConnector.SpawnWallRemovers(GeneratedRooms);
        if (spread && OverBudget()) { yield return null; BeginSlice(); }

        if (lootManager != null)
        {
            lootManager.GenerateLoot(GeneratedRooms);
        }
        if (spread && OverBudget()) { yield return null; BeginSlice(); }

        if (MinimapManager.Instance != null)
        {
            MinimapManager.Instance.Generate(
                GeneratedRooms,
                GeneratedCorridors,
                corridorConnector.TileWorldSize
            );
        }

        LevelGenLog.Log("[LevelGen] Все объекты созданы");

        if (spread && OverBudget()) { yield return null; BeginSlice(); }

        // Шаг 9: Инициализация игровых систем
        InitializeGameSystems();

        IsReady = true;
        LevelGenLog.Log($"=== УРОВЕНЬ СГЕНЕРИРОВАН: {GeneratedRooms.Count} комнат, {GeneratedCorridors.Count} коридоров ===");
        OnLevelGenerated?.Invoke();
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

    private void RegisterRoomsInGrid()
    {
        foreach (var room in GeneratedRooms)
        {
            GridManager.RegisterRoom(room);
        }
        LevelGenLog.Log($"[LevelGen] Зарегистрировано {GeneratedRooms.Count} комнат в GridManager");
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

        LevelGenLog.Log($"[LevelGen] Построено {corridors.Count} коридоров");
        return corridors;
    }

    private void RegisterCorridorsInGrid()
    {
        foreach (var corridor in GeneratedCorridors)
        {
            GridManager.RegisterCorridor(corridor);
        }
        LevelGenLog.Log($"[LevelGen] Зарегистрировано {GeneratedCorridors.Count} коридоров в GridManager");
    }

    private void RegisterAllConnections()
    {
        // КРИТИЧЕСКИЙ ШАГ: регистрируем все соединения между тайлами
        GridManager.AutoRegisterAllConnections(GeneratedRooms, GeneratedCorridors);

        // Статистика для отладки (вырезается без LEVELGEN_LOGS)
        GridManager.DebugPrintConnections();

        LevelGenLog.Log($"[LevelGen] Все соединения зарегистрированы. Всего соединений: {GridManager.TileConnections.Count}");
    }

    private void BuildRoomGraph()
    {
        if (RoomGraph.Instance != null)
        {
            RoomGraph.Instance.BuildGraph(GeneratedRooms, roomPlacer.roomPairsToConnect);
            LevelGenLog.Log("[LevelGen] Граф комнат построен");
        }
    }

    private void InitializeGameSystems()
    {
        // Регистрируем комнаты для Day/Night цикла
        RegisterRoomsToDayNight();

        // Инициализируем монстра (теперь все соединения уже зарегистрированы)
        if (MonsterManager.Instance != null)
        {
            MonsterManager.Instance.SetGeneratedRooms(GeneratedRooms);
            LevelGenLog.Log("[LevelGen] Монстр инициализирован");
        }

        if (RoomVisibilityManager.Instance != null)
        {
            RoomVisibilityManager.Instance.Initialize();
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

    private IEnumerator ForceRemoveWallsCoroutine(GameObject room)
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
                LevelGenLog.Log($"[ForceRemove] Удалена стена {hit.name} с тегом {tag} на позиции {hit.transform.position}");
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
}
