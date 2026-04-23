using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class RoomData
{
    public Vector2Int WorldPosition;
    public List<Vector2Int> OccupiedTiles;
    public List<ConnectionPoint> Connections;

    public RoomZoneType ZoneType;
    public RoomInteractiveType Interactive;

    public int LootDensity;

    public RoomDataHolder PrefabSource;
    public GameObject RoomObject;

    public int ConnectionCount =>
        Connections.Count(c => c.IsUsed);
}

public enum RoomZoneType
{
    Base,
    Med,
    Electro
}

public enum RoomInteractiveType
{
    None,
    Workbench,
    QuotaTerminal,
    LightSwitch,
    Capsule
}
