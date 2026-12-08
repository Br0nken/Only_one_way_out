using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class MonsterManager : MonoBehaviour
{
    public static MonsterManager Instance;

    [SerializeField] private GameObject monsterObject;

    [Header("Настройки спавна")]
    [SerializeField] private int minRoomsFromPlayer = 1;
    [SerializeField] private int maxRoomsFromPlayer = 2;

    private GameObject currentMonster;
    private List<RoomData> allRooms = new List<RoomData>();

    private void Awake()
    {
        Instance = this;
    }

    public void EnableMonster()
    {
        StartCoroutine(EnableMonsterCoroutine());
    }

    // ДОБАВЬ НОВЫЙ МЕТОД:
    private IEnumerator EnableMonsterCoroutine()
    {
        // Уровень ещё генерируется: комнат и графа пока нет
        if (LevelGeneratorCoordinator.IsLevelLoading) yield break;

        // Кадр 1: даём завершиться другим операциям (свет, звуки)
        yield return null;

        // Уничтожаем старого монстра если есть
        if (currentMonster != null)
        {
            Destroy(currentMonster);
            currentMonster = null;
        }

        if (allRooms == null || allRooms.Count == 0)
        {
            LevelGenLog.Warn("Нет комнат для спавна монстра");
            yield break;
        }

        // Заполняем GridManager если нужно
        EnsureGridManagerIsFilled();

        // Кадр 2
        yield return null;

        Transform player = GameObject.FindGameObjectWithTag("Player")?.transform;
        if (player == null) yield break;

        Vector2Int playerTile = MonsterPathfinder.Instance.WorldToGrid(player.position);

        // Находим комнату игрока
        RoomData playerRoom = FindPlayerRoom(playerTile);

        if (playerRoom == null)
        {
            LevelGenLog.Warn("Игрок не в комнате, беру случайную");
            playerRoom = allRooms[Random.Range(0, allRooms.Count)];
        }

        // Находим комнату для спавна
        RoomData spawnRoom = FindSpawnRoom(playerRoom);

        if (spawnRoom == null) yield break;

        // Находим свободный тайл
        Vector2Int spawnTile = FindFreeTileInRoom(spawnRoom);

        if (spawnTile == default)
        {
            var firstTile = spawnRoom.OccupiedTiles.FirstOrDefault();
            spawnTile = spawnRoom.WorldPosition + firstTile;
        }

        // Спавним монстра
        SpawnMonsterAtTile(spawnTile, spawnRoom);

        // Кадр 3: даём монстру проинициализироваться
        yield return null;

        // ПРОГРЕВ КЭША ПАССФАЙНДЕРА — строим тестовый путь
        Vector2Int warmupTarget = GetWarmupTarget(spawnRoom, playerRoom);
        if (warmupTarget != default)
        {
            List<Vector2Int> testPath = MonsterPathfinder.Instance.FindPath(spawnTile, warmupTarget);
            LevelGenLog.Log($"[Monster] Прогрев кэша: путь из {testPath?.Count ?? 0} шагов");
        }

        LevelGenLog.Log("[Monster] Спавн завершён без лагов");
    }

    private Vector2Int GetWarmupTarget(RoomData spawnRoom, RoomData playerRoom)
    {
        // Ищем комнату подальше от спавна для прогрева
        var farRooms = RoomGraph.Instance.GetRoomsAtDistance(spawnRoom, 3);

        if (farRooms != null && farRooms.Count > 0)
        {
            var targetRoom = farRooms[Random.Range(0, farRooms.Count)];
            return targetRoom.WorldPosition + targetRoom.OccupiedTiles[0];
        }

        // Если нет дальних — берём комнату игрока
        if (playerRoom != null && playerRoom != spawnRoom)
        {
            return playerRoom.WorldPosition + playerRoom.OccupiedTiles[0];
        }

        // Вообще любой тайл
        return allRooms[Random.Range(0, allRooms.Count)].WorldPosition;
    }

    private void EnsureGridManagerIsFilled()
    {
        if (GridManager.RoomTiles.Count > 0) return;

        LevelGenLog.Log("Заполняем GridManager вручную...");

        foreach (var room in allRooms)
        {
            foreach (var localTile in room.OccupiedTiles)
            {
                Vector2Int worldTile = room.WorldPosition + localTile;
                GridManager.RoomTiles.Add(worldTile);
                GridManager.OccupiedTiles.Add(worldTile);
            }
        }

        // Добавляем коридоры из генератора
        if (LevelGeneratorCoordinator.Instance != null && LevelGeneratorCoordinator.Instance.GeneratedCorridors != null)
        {
            foreach (var corridor in LevelGeneratorCoordinator.Instance.GeneratedCorridors)
            {
                foreach (var tile in corridor.Path)
                {
                    if (!GridManager.CorridorTiles.Contains(tile))
                    {
                        GridManager.CorridorTiles.Add(tile);
                        GridManager.OccupiedTiles.Add(tile);
                    }
                }
            }
        }

        LevelGenLog.Log($"GridManager заполнен: RoomTiles={GridManager.RoomTiles.Count}, CorridorTiles={GridManager.CorridorTiles.Count}");
    }

    RoomData FindPlayerRoom(Vector2Int playerTile)
    {
        RoomData room = RoomGraph.Instance.GetRoomAtTile(playerTile);
        if (room != null) return room;

        RoomData nearest = null;
        int minDist = int.MaxValue;

        foreach (var checkRoom in allRooms)
        {
            foreach (var localTile in checkRoom.OccupiedTiles)
            {
                Vector2Int roomTile = checkRoom.WorldPosition + localTile;
                int dist = Mathf.Abs(playerTile.x - roomTile.x) + Mathf.Abs(playerTile.y - roomTile.y);
                if (dist < minDist)
                {
                    minDist = dist;
                    nearest = checkRoom;
                }
            }
        }

        return nearest;
    }

    RoomData FindSpawnRoom(RoomData playerRoom)
    {
        for (int dist = minRoomsFromPlayer; dist <= maxRoomsFromPlayer; dist++)
        {
            var roomsAtDist = RoomGraph.Instance.GetRoomsAtDistance(playerRoom, dist);
            if (roomsAtDist.Count > 0)
            {
                return roomsAtDist[Random.Range(0, roomsAtDist.Count)];
            }
        }

        return allRooms.FirstOrDefault(r => r != playerRoom);
    }

    Vector2Int FindFreeTileInRoom(RoomData room)
    {
        if (room == null || room.OccupiedTiles.Count == 0) return default;

        var localTile = room.OccupiedTiles[Random.Range(0, room.OccupiedTiles.Count)];
        return room.WorldPosition + localTile;
    }

    private void SpawnMonsterAtTile(Vector2Int tile, RoomData room)
    {
        Vector3 worldPos = MonsterPathfinder.Instance.GridToWorld(tile);
        LevelGenLog.Log($"Спавн монстра: тайл {tile}, позиция {worldPos}, комната {room.WorldPosition}");

        currentMonster = Instantiate(monsterObject, worldPos, Quaternion.identity);

        var monsterAI = currentMonster.GetComponent<MonsterAI>();
        if (monsterAI != null)
        {
            monsterAI.SetHomeRoom(room);
        }

        var rb = currentMonster.GetComponent<Rigidbody2D>();
        if (rb != null)
        {
            rb.gravityScale = 0;
            rb.freezeRotation = true;
        }
    }

    public void DisableMonster()
    {
        if (currentMonster != null)
        {
            Destroy(currentMonster);
            currentMonster = null;
        }
    }

    public void StunMonster(float duration)
    {
        if (currentMonster != null)
        {
            var ai = currentMonster.GetComponent<MonsterAI>();
            if (ai != null)
            {
                //ai.Stun(duration);
            }
        }
    }

    public void SetGeneratedRooms(List<RoomData> rooms)
    {
        allRooms = rooms;
        LevelGenLog.Log($"MonsterManager получил {rooms.Count} комнат");
    }
}