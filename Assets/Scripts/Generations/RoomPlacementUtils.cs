using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public static class RoomPlacementUtils
{
    public static bool Intersects(RoomData a, RoomData b)
    {
        HashSet<Vector2Int> tilesA = new HashSet<Vector2Int>(
            a.OccupiedTiles.Select(t => t + a.WorldPosition)
        );

        foreach (var tile in b.OccupiedTiles)
        {
            Vector2Int worldTile = tile + b.WorldPosition;
            if (tilesA.Contains(worldTile))
                return true;
        }

        return false;
    }
}
