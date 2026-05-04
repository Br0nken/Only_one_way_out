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

    public bool IsTileWalkable(Vector2Int gridPos)
    {
        return GridManager.RoomTiles.Contains(gridPos) ||
               GridManager.CorridorTiles.Contains(gridPos);
    }

    public List<Vector2Int> FindPath(Vector2Int start, Vector2Int target)
    {
        if (start == target)
            return new List<Vector2Int>();

        if (!IsTileWalkable(start) || !IsTileWalkable(target))
            return null;

        PathNode startNode = GetOrCreateNode(start);
        PathNode targetNode = GetOrCreateNode(target);

        startNode.GCost = 0;
        startNode.HCost = GetDistance(start, target);
        startNode.Parent = null;

        Heap<PathNode> openSet = new Heap<PathNode>(1000);
        HashSet<PathNode> closedSet = new HashSet<PathNode>();

        openSet.Add(startNode);

        while (openSet.Count > 0)
        {
            PathNode current = openSet.RemoveFirst();
            closedSet.Add(current);

            if (current == targetNode)
            {
                List<Vector2Int> path = RetracePath(startNode, targetNode);

                // ПРОВЕРКА СОЕДИНЕНИЙ
                for (int i = 0; i < path.Count - 1; i++)
                {
                    if (!GridManager.HasTileConnection(path[i], path[i + 1]))
                    {
                        Debug.LogError($"НЕТ СОЕДИНЕНИЯ: {path[i]} -> {path[i + 1]}");
                        return null;
                    }
                }

                return path;
            }

            foreach (Vector2Int neighbourPos in GetNeighbours(current.GridPosition))
            {
                if (!IsTileWalkable(neighbourPos))
                    continue;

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

        return null;
    }

    private List<Vector2Int> RetracePath(PathNode start, PathNode end)
    {
        List<Vector2Int> path = new List<Vector2Int>();
        PathNode current = end;

        while (current != start)
        {
            path.Add(current.GridPosition);
            current = current.Parent;
        }

        path.Reverse();

        // ВАЖНО: Проверяем каждый переход в пути
        for (int i = 0; i < path.Count - 1; i++)
        {
            Vector2Int from = path[i];
            Vector2Int to = path[i + 1];

            // Если между тайлами нет соединения - путь невалидный
            if (!GridManager.HasTileConnection(from, to))
            {
                Debug.LogError($"НЕВАЛИДНЫЙ ПЕРЕХОД: {from} -> {to} нет соединения!");
                return null;
            }
        }

        return path;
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
        List<Vector2Int> neighbours = new List<Vector2Int>();

        Vector2Int[] directions = {
        new Vector2Int(1, 0),
        new Vector2Int(-1, 0),
        new Vector2Int(0, 1),
        new Vector2Int(0, -1)
    };

        foreach (var dir in directions)
        {
            Vector2Int neighbour = pos + dir;

            // Проверяем что тайл проходим (комната или коридор)
            if (!IsTileWalkable(neighbour))
                continue;

            // НОВОЕ: проверяем что есть соединение между тайлами
            if (!GridManager.HasTileConnection(pos, neighbour))
                continue;

            neighbours.Add(neighbour);
        }

        return neighbours;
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

    public void ClearCache()
    {
        nodeCache.Clear();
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