using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class ConnectionPoint
{
    public Vector2Int LocalPosition;
    public Direction Direction;
    [HideInInspector] public bool IsUsed = false;

    public Vector2Int GetWorldPosition(Vector2Int roomWorldPos)
    {
        return roomWorldPos + LocalPosition;
    }
}
