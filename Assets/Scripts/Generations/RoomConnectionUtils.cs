using System.Linq;
using UnityEngine;

public static class RoomConnectionUtils
{
    public static bool TryGetConnectionPoints(
        RoomData a,
        RoomData b,
        out ConnectionPoint pointA,
        out ConnectionPoint pointB)
    {
        pointA = null;
        pointB = null;

        var freeA = a.Connections.Where(c => !c.IsUsed).ToList();
        var freeB = b.Connections.Where(c => !c.IsUsed).ToList();

        if (freeA.Count == 0 || freeB.Count == 0)
            return false;

        pointA = freeA[Random.Range(0, freeA.Count)];
        pointB = freeB[Random.Range(0, freeB.Count)];

        return true;
    }
}
