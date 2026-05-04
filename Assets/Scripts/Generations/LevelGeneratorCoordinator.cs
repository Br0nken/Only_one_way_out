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
        if (corridorConnector == null) corridorConnector = GetComponent<CorridorConnector>();

        if (MonsterPathfinder.Instance != null)
        {
            MonsterPathfinder.Instance.ClearCache();
        }

        if (RoomGraph.Instance != null)
        {
            RoomGraph.Instance.Clear();
        }

        GridManager.ClearGrid();

        while (true)
        {
            roomPlacer = new RoomPlacer();
            roomPlacer.subZoneMainCount = SubZoneMainCount;
            roomPlacer.subZoneBranchCount = SubZoneBranchCount;
            roomPlacer.subZoneBranchLength = SubZoneBranchLength;

            roomPlacer.mainBranchCount = MainBranchCount;
            roomPlacer.branchCount = BranchCount;
            roomPlacer.branchLength = BranchLength;
            roomPlacer.microBranchesCount = MicroBranchCount;
            roomPlacer.microBranchLength = MicroBranchLength;

            roomPlacer.GenerateLayout(RoomPrefabs);
            if (roomPlacer.placedRooms.Count == MainBranchCount + BranchCount*BranchLength + MicroBranchCount*MicroBranchLength + 2 * (SubZoneMainCount + SubZoneBranchCount * SubZoneBranchLength))
            {
                break;
            }
        }

        GeneratedRooms = roomPlacer.placedRooms;

        // 4. Соединение комнат коридорами
        HashSet<Vector2Int> occupiedTiles = new HashSet<Vector2Int>();
        foreach (var room in GeneratedRooms)
        {
            foreach (var tile in room.OccupiedTiles)
            {
                occupiedTiles.Add(tile + room.WorldPosition);
            }
        }

        GeneratedCorridors = corridorConnector.ConnectRooms(
            roomPlacer.roomPairsToConnect,
            occupiedTiles
        );

        // 5. Спавн объектов в мире
        SpawnRoomsInWorld();
        corridorConnector.SpawnCorridorPrefabs(GeneratedCorridors, roomPlacer.roomPairsToConnect);
        corridorConnector.SpawnWallRemovers(GeneratedRooms);

        lootManager.GenerateLoot(GeneratedRooms);

        RegisterRoomsToDayNight();

        RoomGraph.Instance.BuildGraph(GeneratedRooms, roomPlacer.roomPairsToConnect);

        if (MonsterManager.Instance != null)
        {
            MonsterManager.Instance.SetGeneratedRooms(GeneratedRooms);
        }

        // 6. Отладка
        if (debugGizmos != null)
        {
            debugGizmos.Rooms = GeneratedRooms;
            debugGizmos.Corridors = GeneratedCorridors;
        }

        Debug.Log($"Уровень сгенерирован: {GeneratedRooms.Count} комнат, {GeneratedCorridors.Count} коридоров");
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

                RoomVisibilityManager.Instance.RegisterRoom(roomObj);
            }
        }
    }

    private void RegisterRoomsToDayNight()
    {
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

    public void Regenerate()
    {
        GenerateCompleteLevel();
    }
}