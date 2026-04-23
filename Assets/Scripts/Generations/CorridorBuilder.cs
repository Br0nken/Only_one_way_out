using System.Collections.Generic;
using UnityEngine;

public static class CorridorBuilder
{
    public static List<Vector2Int> BuildCorridor(
        Vector2Int start,
        Direction startDir,
        Vector2Int end,
        Direction endDir,
        int exitLength = 2)
    {
        List<Vector2Int> path = new List<Vector2Int>();
        Vector2Int current = start;

        Vector2Int dirVec = DirectionUtils.ToVector2Int(startDir);
        for (int i = 0; i < exitLength; i++)
        {
            current += dirVec;
            path.Add(current);
        }

        Vector2Int preEnd = end - DirectionUtils.ToVector2Int(endDir) * exitLength;

        bool horizontalFirst = Random.value > 0.5f;

        if (horizontalFirst)
        {
            MoveX(ref current, preEnd.x, path);
            MoveY(ref current, preEnd.y, path);
        }
        else
        {
            MoveY(ref current, preEnd.y, path);
            MoveX(ref current, preEnd.x, path);
        }

        Vector2Int endDirVec = DirectionUtils.ToVector2Int(endDir);
        for (int i = 0; i < exitLength; i++)
        {
            current += endDirVec;
            path.Add(current);
        }

        return path;
    }

    private static void MoveX(ref Vector2Int current, int targetX, List<Vector2Int> path)
    {
        int step = current.x < targetX ? 1 : -1;
        while (current.x != targetX)
        {
            current += new Vector2Int(step, 0);
            path.Add(current);
        }
    }

    private static void MoveY(ref Vector2Int current, int targetY, List<Vector2Int> path)
    {
        int step = current.y < targetY ? 1 : -1;
        while (current.y != targetY)
        {
            current += new Vector2Int(0, step);
            path.Add(current);
        }
    }
}
