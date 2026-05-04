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
        // Уничтожаем старого
        if (currentMonster != null)
        {
            Destroy(currentMonster);
            currentMonster = null;
        }

        if (allRooms == null || allRooms.Count == 0)
        {
            Debug.LogWarning("Нет комнат для спавна монстра");
            return;
        }

        // Убеждаемся что GridManager заполнен
        EnsureGridManagerIsFilled();

        Transform player = GameObject.FindGameObjectWithTag("Player")?.transform;
        if (player == null) return;

        Vector2Int playerTile = MonsterPathfinder.Instance.WorldToGrid(player.position);

        // Находим комнату игрока
        RoomData playerRoom = FindPlayerRoom(playerTile);

        if (playerRoom == null)
        {
            Debug.LogWarning("Игрок не в комнате, беру случайную");
            playerRoom = allRooms[Random.Range(0, allRooms.Count)];
        }

        // Находим комнату для спавна
        RoomData spawnRoom = FindSpawnRoom(playerRoom);

        if (spawnRoom == null) return;

        // Находим свободный тайл
        Vector2Int spawnTile = FindFreeTileInRoom(spawnRoom);

        if (spawnTile == default)
        {
            var firstTile = spawnRoom.OccupiedTiles.FirstOrDefault();
            spawnTile = spawnRoom.WorldPosition + firstTile;
        }

        SpawnMonsterAtTile(spawnTile, spawnRoom);
    }

    private void EnsureGridManagerIsFilled()
    {
        if (GridManager.RoomTiles.Count > 0) return;

        Debug.Log("Заполняем GridManager вручную...");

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

        Debug.Log($"GridManager заполнен: RoomTiles={GridManager.RoomTiles.Count}, CorridorTiles={GridManager.CorridorTiles.Count}");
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
        List<Vector2Int> freeTiles = new List<Vector2Int>();

        foreach (var localTile in room.OccupiedTiles)
        {
            Vector2Int worldTile = room.WorldPosition + localTile;
            Vector3 worldPos = MonsterPathfinder.Instance.GridToWorld(worldTile);

            Collider2D[] hits = Physics2D.OverlapCircleAll(worldPos, 0.6f);
            bool hasObstacle = false;
            foreach (var hit in hits)
            {
                if (hit.GetComponent<Obstacle>() != null)
                {
                    hasObstacle = true;
                    break;
                }
            }

            if (!hasObstacle)
                freeTiles.Add(worldTile);
        }

        return freeTiles.Count > 0 ? freeTiles[Random.Range(0, freeTiles.Count)] : default;
    }

    private void SpawnMonsterAtTile(Vector2Int tile, RoomData room)
    {
        Vector3 worldPos = MonsterPathfinder.Instance.GridToWorld(tile);
        Debug.Log($"Спавн монстра: тайл {tile}, позиция {worldPos}, комната {room.WorldPosition}");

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
        Debug.Log($"MonsterManager получил {rooms.Count} комнат");
    }
}