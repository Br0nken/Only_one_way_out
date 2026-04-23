using UnityEngine;

public static class DirectionUtils
{
    public static Vector2Int ToVector2Int(Direction dir)
    {
        return dir switch
        {
            Direction.North => Vector2Int.up,
            Direction.South => Vector2Int.down,
            Direction.East => Vector2Int.right,
            Direction.West => Vector2Int.left,
            _ => Vector2Int.zero
        };
    }

    public static Vector3 ToVector3(Direction dir)
    {
        Vector2Int v = ToVector2Int(dir);
        return new Vector3(v.x, v.y, 0f);
    }

    public static Direction Opposite(Direction d)
    {
        return d switch
        {
            Direction.North => Direction.South,
            Direction.South => Direction.North,
            Direction.East => Direction.West,
            Direction.West => Direction.East,
            _ => d
        };
    }

    public static bool IsVertical(this Direction d)
    {
        return d == Direction.North || d == Direction.South;
    }

    public static bool IsHorizontal(this Direction d)
    {
        return d == Direction.East || d == Direction.West;
    }

    public static bool IsPerpendicular(this Direction a, Direction b)
    {
        return (a.IsVertical() && b.IsHorizontal()) ||
               (a.IsHorizontal() && b.IsVertical());
    }

    public static Vector2Int RandomCardinal()
    {
        int r = Random.Range(0, 4);
        return r switch
        {
            0 => Vector2Int.up,
            1 => Vector2Int.down,
            2 => Vector2Int.right,
            3 => Vector2Int.left,
            _ => Vector2Int.zero
        };
    }
}


public enum Direction
{
    North,
    South,
    East,
    West
}
