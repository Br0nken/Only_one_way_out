using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class TestLevelGenerator : MonoBehaviour
{
    public List<RoomDataHolder> RoomPrefabs;
    public LevelDebugGizmos Debug;

    public GameObject CorridorHorizontal;
    public GameObject CorridorVertical;
    public GameObject CorridorTurnNE;
    public GameObject CorridorTurnNW;
    public GameObject CorridorTurnSE;
    public GameObject CorridorTurnSW;

    public int RoomCount = 5;
    public int Radius = 10;
    public int MaxCorridorLength = 6;
    public float TileWorldSize = 6f;

    private List<GameObject> spawnedRooms = new List<GameObject>();
    private List<GameObject> spawnedCorridors = new List<GameObject>();

    void Start()
    {
        GenerateTestLevel();
        SpawnRealPrefabs();
    }

    void GenerateTestLevel()
    {
        List<RoomData> rooms = new();
        List<CorridorData> corridors = new();
        HashSet<Vector2Int> blocked = new();

        for (int i = 0; i < RoomCount; i++)
        {
            float a = Mathf.PI * 2 * i / RoomCount;
            Vector2Int pos = new(
                Mathf.RoundToInt(Mathf.Cos(a) * Radius),
                Mathf.RoundToInt(Mathf.Sin(a) * Radius)
            );

            var holder = RoomPrefabs[Random.Range(0, RoomPrefabs.Count)];
            var room = holder.GetRoomData(pos);
            room.PrefabSource = holder;

            rooms.Add(room);

            foreach (var t in room.OccupiedTiles)
                blocked.Add(t + room.WorldPosition);
        }

        for (int i = 0; i < rooms.Count; i++)
        {
            RoomData A = rooms[i];
            RoomData B = rooms[(i + 1) % rooms.Count];

            if (TryConnectRooms(A, B, blocked, out CorridorData corridor))
            {
                corridors.Add(corridor);
                foreach (var t in corridor.Path)
                    blocked.Add(t);
            }
        }

        Debug.Rooms = rooms;
        Debug.Corridors = corridors;
    }

    void SpawnRealPrefabs()
    {
        foreach (var room in Debug.Rooms)
        {
            Vector3 pos = new Vector3(
                room.WorldPosition.x * TileWorldSize,
                room.WorldPosition.y * TileWorldSize,
                0f);

            if (room.PrefabSource != null)
            {
                var roomObj = Instantiate(room.PrefabSource.gameObject, pos, Quaternion.identity);
                spawnedRooms.Add(roomObj);
            }
        }

        foreach (var corridor in Debug.Corridors)
        {
            for (int i = 0; i < corridor.Path.Count; i++)
            {
                GameObject prefab = GetCorridorPrefab(corridor.SegmentTypes[i]);
                if (prefab == null) continue;

                Vector3 pos = new Vector3(
                    corridor.Path[i].x * TileWorldSize,
                    corridor.Path[i].y * TileWorldSize,
                    0f);

                var corridorObj = Instantiate(prefab, pos, Quaternion.identity);
                spawnedCorridors.Add(corridorObj);
            }
        }

        SpawnWallRemovers();
    }

    void SpawnWallRemovers()
    {
        GameObject wallRemoverPrefab = CreateWallRemoverPrefab("Wall");

        GameObject extraRemoverPrefab = CreateWallRemoverPrefab("Obstacle");

        foreach (var room in Debug.Rooms)
        {
            foreach (var conn in room.Connections)
            {
                if (conn.IsUsed)
                {
                    Vector2Int exitWorldPos = room.WorldPosition + conn.LocalPosition;
                    Vector2Int directionOffset = DirectionUtils.ToVector2Int(conn.Direction);
                    Vector3 wallRemovePos = new Vector3(
                        (exitWorldPos.x + directionOffset.x * 0.2f) * TileWorldSize,
                        (exitWorldPos.y + directionOffset.y * 0.2f) * TileWorldSize,
                        0f);

                    var wallRemoverObj = Instantiate(wallRemoverPrefab, wallRemovePos, Quaternion.identity);
                    wallRemoverObj.GetComponent<BoxCollider2D>().size = new Vector2(1f, 1f);
                    spawnedCorridors.Add(wallRemoverObj);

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

                    spawnedCorridors.Add(extraRemoverObj);
                }
            }
        }

        Destroy(wallRemoverPrefab);
        Destroy(extraRemoverPrefab);
    }

    GameObject CreateWallRemoverPrefab(string targetTag)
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

    GameObject GetCorridorPrefab(SegmentType type)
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

    bool TryConnectRooms(
    RoomData A,
    RoomData B,
    HashSet<Vector2Int> blocked,
    out CorridorData result)
    {
        result = null;
        var options = new List<(CorridorData data, ConnectionPoint aExit, ConnectionPoint bExit)>();

        foreach (var aExit in A.Connections)
        {
            if (aExit.IsUsed) continue;

            foreach (var bExit in B.Connections)
            {
                if (bExit.IsUsed) continue;

                Vector2Int aWorld = A.WorldPosition + aExit.LocalPosition;
                Vector2Int bWorld = B.WorldPosition + bExit.LocalPosition;

                int manhattan = Mathf.Abs(aWorld.x - bWorld.x) + Mathf.Abs(aWorld.y - bWorld.y);
                if (manhattan == 1)
                {
                    bool areOpposite = DirectionUtils.Opposite(aExit.Direction) == bExit.Direction;
                    if (areOpposite && AreDirectlyAdjacent(aWorld, aExit.Direction, bWorld, bExit.Direction))
                    {
                        aExit.IsUsed = true;
                        bExit.IsUsed = true;
                        result = new CorridorData();
                        return true;
                    }
                    continue;
                }

                if (BuildCorridor(A, aExit, B, bExit, blocked, out CorridorData data))
                {
                    if (data.Path.Count <= MaxCorridorLength)
                    {
                        options.Add((data, aExit, bExit));
                    }
                }
            }
        }

        if (options.Count == 0)
        {
            return false;
        }

        int minLen = options.Min(o => o.data.Path.Count);
        var shortest = options.Where(o => o.data.Path.Count == minLen).ToList();
        var chosen = shortest[Random.Range(0, shortest.Count)];

        chosen.aExit.IsUsed = true;
        chosen.bExit.IsUsed = true;
        result = chosen.data;

        AnalyzeCorridorSegments(result, chosen.aExit.Direction, chosen.bExit.Direction);
        return true;
    }

    bool BuildCorridor(
    RoomData A, ConnectionPoint aExit,
    RoomData B, ConnectionPoint bExit,
    HashSet<Vector2Int> blocked,
    out CorridorData corridorData)
    {
        corridorData = new CorridorData();
        List<(List<Vector2Int> path, int priority)> options = new();

        Vector2Int start = A.WorldPosition + aExit.LocalPosition + DirectionUtils.ToVector2Int(aExit.Direction);
        Vector2Int end = B.WorldPosition + bExit.LocalPosition + DirectionUtils.ToVector2Int(bExit.Direction);

        if (TryStraight(start, end, blocked, out var straightPath))
        {
            options.Add((straightPath, 0));
        }

        if (TryL(start, end, aExit.Direction, bExit.Direction, blocked, out var lPath))
        {
            options.Add((lPath, 1));
        }

        if (DirectionUtils.Opposite(aExit.Direction) == bExit.Direction)
        {
            if (TryZ(start, end, aExit.Direction, blocked, out var zPath))
            {
                options.Add((zPath, 2));
            }
        }

        if (options.Count > 0)
        {
            var best = options
                .OrderBy(o => o.priority)
                .ThenBy(o => o.path.Count)
                .First();

            corridorData.Path = best.path;
            return corridorData.Path.Count <= MaxCorridorLength;
        }

        return false;
    }

    void AnalyzeCorridorSegments(CorridorData data, Direction startRoomExitDir, Direction endRoomExitDir)
    {
        data.Directions.Clear();
        data.SegmentTypes.Clear();

        if (data.Path.Count == 0) return;

        for (int i = 0; i < data.Path.Count; i++)
        {
            Direction dir = Direction.North;

            if (i == 0)
            {
                if (data.Path.Count > 1)
                    dir = GetDirectionFromTo(data.Path[0], data.Path[1]);
            }
            else if (i == data.Path.Count - 1)
            {
                dir = GetDirectionFromTo(data.Path[i - 1], data.Path[i]);
            }
            else
            {
                dir = GetDirectionFromTo(data.Path[i], data.Path[i + 1]);
            }

            data.Directions.Add(dir);
        }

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

                if (i == 0)
                {
                    inDir = startRoomExitDir;
                }
                else
                {
                    inDir = GetDirectionFromTo(data.Path[i - 1], data.Path[i]);
                }

                Direction? outDir = null;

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

    SegmentType DetermineSegmentType(Direction? inDir, Direction? outDir)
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

        return SegmentType.Horizontal;
    }

    Direction GetDirectionFromTo(Vector2Int from, Vector2Int to)
    {
        if (to.x > from.x) return Direction.East;
        if (to.x < from.x) return Direction.West;
        if (to.y > from.y) return Direction.North;
        if (to.y < from.y) return Direction.South;
        return Direction.North;
    }

    bool AreDirectlyAdjacent(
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

    bool TryStraight(Vector2Int a, Vector2Int b,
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

    bool TryZ(Vector2Int a, Vector2Int b, Direction dir,
    HashSet<Vector2Int> blocked, out List<Vector2Int> path)
    {
        path = null;

        List<Vector2Int> possiblePaths = new List<Vector2Int>();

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
                    possiblePaths.AddRange(tempPath);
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
                    possiblePaths.AddRange(tempPath);
                    break;
                }
            }
        }

        if (possiblePaths.Count > 0)
        {
            path = possiblePaths;
            return true;
        }

        return false;
    }

    bool TryL(Vector2Int a, Vector2Int b,
      Direction aDir, Direction bDir,
      HashSet<Vector2Int> blocked,
      out List<Vector2Int> path)
    {
        path = null;
        List<List<Vector2Int>> possiblePaths = new List<List<Vector2Int>>();

        Vector2Int corner1;
        if (aDir.IsVertical())
            corner1 = new Vector2Int(a.x, b.y);
        else
            corner1 = new Vector2Int(b.x, a.y);

        if (TryComposite(a, corner1, corner1, b, blocked, out var path1))
        {
            possiblePaths.Add(path1);
        }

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
            path = possiblePaths.OrderBy(p => p.Count).First();
            return true;
        }

        return false;
    }

    bool TryComposite(
        Vector2Int a,
        Vector2Int c1,
        Vector2Int c2,
        Vector2Int b,
        HashSet<Vector2Int> blocked,
        out List<Vector2Int> path)
    {
        path = new();

        path.AddRange(a.x != c1.x ? BuildLineX(a, c1) : BuildLineY(a, c1));
        path.RemoveAt(path.Count - 1);

        if (c1 != c2)
        {
            path.AddRange(c1.x != c2.x ? BuildLineX(c1, c2) : BuildLineY(c1, c2));
            path.RemoveAt(path.Count - 1);
        }

        path.AddRange(c2.x != b.x ? BuildLineX(c2, b) : BuildLineY(c2, b));

        return IsClear(path, blocked);
    }

    List<Vector2Int> BuildLineX(Vector2Int from, Vector2Int to)
    {
        List<Vector2Int> path = new();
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

    List<Vector2Int> BuildLineY(Vector2Int from, Vector2Int to)
    {
        List<Vector2Int> path = new();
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

    bool IsClear(List<Vector2Int> path, HashSet<Vector2Int> blocked)
    {
        for (int i = 1; i < path.Count - 1; i++)
            if (blocked.Contains(path[i]))
                return false;

        return true;
    }
}