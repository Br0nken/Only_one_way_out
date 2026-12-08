using System.Collections.Generic;
using UnityEngine;

public class MonsterPathfinder : MonoBehaviour
{
    public static MonsterPathfinder Instance;

    [Header("Настройки")]
    public float TileSize = 6f;

    private Dictionary<Vector2Int, PathNode> nodeCache = new Dictionary<Vector2Int, PathNode>();

    void Awake()
    {
        Instance = this;
    }

    public void ClearCache()
    {
        nodeCache.Clear();
        LevelGenLog.Log("[Pathfinder] Кэш очищен");
    }

    public bool IsTileWalkable(Vector2Int gridPos)
    {
        bool isWalkable = GridManager.RoomTiles.Contains(gridPos) ||
                         GridManager.CorridorTiles.Contains(gridPos);

        return isWalkable;
    }

    public List<Vector2Int> FindPath(Vector2Int start, Vector2Int target)
    {
        if (start == target)
            return new List<Vector2Int>();

        if (!IsTileWalkable(start))
        {
            LevelGenLog.Warn($"[Pathfinder] Старт {start} не проходим! В комнате: {GridManager.RoomTiles.Contains(start)}, В коридоре: {GridManager.CorridorTiles.Contains(start)}");
            return null;
        }

        if (!IsTileWalkable(target))
        {
            LevelGenLog.Warn($"[Pathfinder] Цель {target} не проходима! В комнате: {GridManager.RoomTiles.Contains(target)}, В коридоре: {GridManager.CorridorTiles.Contains(target)}");
            return null;
        }

        PathNode startNode = GetOrCreateNode(start);
        PathNode targetNode = GetOrCreateNode(target);

        startNode.GCost = 0;
        startNode.HCost = GetDistance(start, target);
        startNode.Parent = null;

        Heap<PathNode> openSet = new Heap<PathNode>(2000);
        HashSet<PathNode> closedSet = new HashSet<PathNode>();

        openSet.Add(startNode);

        while (openSet.Count > 0)
        {
            PathNode current = openSet.RemoveFirst();
            closedSet.Add(current);

            if (current == targetNode)
            {
                List<Vector2Int> path = RetracePath(startNode, targetNode);

                // Валидация пути
                path = ValidatePath(path, start, target);

                if (path != null && path.Count > 0)
                {
                    LevelGenLog.Log($"[Pathfinder] Путь найден! Шагов: {path.Count}");
                    return path;
                }
                else
                {
                    LevelGenLog.Warn($"[Pathfinder] Путь не прошёл валидацию!");
                    return null;
                }
            }

            foreach (Vector2Int neighbourPos in GetNeighbours(current.GridPosition))
            {
                if (!IsTileWalkable(neighbourPos))
                    continue;

                // Проверяем что между тайлами есть зарегистрированное соединение
                // Это гарантирует что путь идёт только через двери/коридоры, а не через стены
                if (!GridManager.HasTileConnection(current.GridPosition, neighbourPos))
                {
                    continue;
                }

                PathNode neighbour = GetOrCreateNode(neighbourPos);

                if (closedSet.Contains(neighbour))
                    continue;

                float newGCost = current.GCost + GetDistance(current.GridPosition, neighbourPos);

                if (newGCost < neighbour.GCost || !openSet.Contains(neighbour))
                {
                    neighbour.GCost = newGCost;
                    neighbour.HCost = GetDistance(neighbourPos, target);
                    neighbour.Parent = current;

                    if (!openSet.Contains(neighbour))
                        openSet.Add(neighbour);
                    else
                        openSet.UpdateItem(neighbour);
                }
            }
        }

        LevelGenLog.Warn($"[Pathfinder] Путь не найден от {start} до {target}");
        return null;
    }

    private List<Vector2Int> RetracePath(PathNode start, PathNode end)
    {
        List<Vector2Int> path = new List<Vector2Int>();
        PathNode current = end;

        while (current != start && current != null)
        {
            path.Add(current.GridPosition);
            current = current.Parent;
        }

        if (current == null)
        {
            Debug.LogError("[Pathfinder] Ошибка при восстановлении пути: потеряна связь с началом");
            return null;
        }

        path.Reverse();
        return path;
    }

    private List<Vector2Int> ValidatePath(List<Vector2Int> path, Vector2Int start, Vector2Int target)
    {
        if (path == null || path.Count == 0)
            return null;

        // Проверяем что все соседние точки в пути соединены
        List<Vector2Int> validPath = new List<Vector2Int>();
        validPath.Add(start);

        Vector2Int currentPos = start;

        for (int i = 0; i < path.Count; i++)
        {
            Vector2Int nextPos = path[i];

            // Проверяем что расстояние между точками = 1 (соседние)
            int distance = Mathf.Abs(currentPos.x - nextPos.x) + Mathf.Abs(currentPos.y - nextPos.y);

            if (distance != 1)
            {
                Debug.LogError($"[Pathfinder] Несоседние точки в пути: {currentPos} -> {nextPos}, дистанция: {distance}");
                return null;
            }

            // Проверяем что между точками есть соединение
            if (!GridManager.HasTileConnection(currentPos, nextPos))
            {
                Debug.LogError($"[Pathfinder] Нет соединения между {currentPos} и {nextPos}");
                return null;
            }

            validPath.Add(nextPos);
            currentPos = nextPos;
        }

        return validPath;
    }

    private PathNode GetOrCreateNode(Vector2Int pos)
    {
        if (nodeCache.TryGetValue(pos, out PathNode node))
            return node;

        node = new PathNode(pos, IsTileWalkable(pos));
        nodeCache[pos] = node;
        return node;
    }

    private List<Vector2Int> GetNeighbours(Vector2Int pos)
    {
        return new List<Vector2Int>
        {
            new Vector2Int(pos.x + 1, pos.y),
            new Vector2Int(pos.x - 1, pos.y),
            new Vector2Int(pos.x, pos.y + 1),
            new Vector2Int(pos.x, pos.y - 1)
        };
    }

    private float GetDistance(Vector2Int a, Vector2Int b)
    {
        return Mathf.Abs(a.x - b.x) + Mathf.Abs(a.y - b.y);
    }

    public Vector2Int WorldToGrid(Vector3 worldPos)
    {
        return new Vector2Int(
            Mathf.RoundToInt(worldPos.x / TileSize),
            Mathf.RoundToInt(worldPos.y / TileSize)
        );
    }

    public Vector3 GridToWorld(Vector2Int gridPos)
    {
        return new Vector3(gridPos.x * TileSize, gridPos.y * TileSize, 0f);
    }

    void OnDrawGizmos()
    {
        // Визуализация зарегистрированных соединений
        if (GridManager.TileConnections.Count > 0)
        {
            Gizmos.color = Color.green;
            foreach (var conn in GridManager.TileConnections)
            {
                Vector3 from = GridToWorld(conn.Item1);
                Vector3 to = GridToWorld(conn.Item2);
                Gizmos.DrawLine(from, to);
            }
        }
    }
}

public class PathNode : IHeapItem<PathNode>
{
    public Vector2Int GridPosition;
    public bool IsWalkable;
    public float GCost;
    public float HCost;
    public float FCost => GCost + HCost;
    public PathNode Parent;
    public int HeapIndex { get; set; }

    public PathNode(Vector2Int pos, bool walkable)
    {
        GridPosition = pos;
        IsWalkable = walkable;
        GCost = 0;
        HCost = 0;
    }

    public int CompareTo(PathNode other)
    {
        int compare = FCost.CompareTo(other.FCost);
        if (compare == 0)
            compare = HCost.CompareTo(other.HCost);
        return -compare;
    }
}