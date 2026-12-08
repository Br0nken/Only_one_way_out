// MinimapRoomData.cs — без изменений
using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class MinimapRoomData
{
    public Vector2Int gridPos;
    public Vector2 worldCenter;
    public RoomZoneType zoneType;
    public RoomInteractiveType interactiveType;
    public bool isRevealed;
    public bool isVisited;
    public List<MinimapRoomData> connectedRooms = new();
    public GameObject minimapSprite;
}

public class MinimapManager : MonoBehaviour
{
    public static MinimapManager Instance;

    [Header("Room Colors")]
    public Color baseRoomColor = new Color(0.5f, 0.5f, 0.5f);
    public Color medRoomColor = new Color(0.8f, 0.3f, 0.3f);
    public Color electroRoomColor = new Color(0.3f, 0.5f, 0.9f);
    public Color corridorColor = new Color(0.25f, 0.25f, 0.25f);

    [Header("Special Room Colors")]
    public Color workstationColor = Color.yellow;
    public Color terminalColor = Color.green;
    public Color capsuleColor = new Color(1f, 0.5f, 0f);
    public Color lightSwitchColor = Color.cyan;

    [Header("Player Icon")]
    public Color playerIconColor = Color.white;
    public float playerIconSize = 2f;

    [Header("Settings")]
    public float tileSize = 6f;
    public float tileIconScale = 0.8f;

    [Header("Material")]
    public Material minimapMaterial;

    private Dictionary<Vector2Int, GameObject> roomTiles = new();
    private Dictionary<Vector2Int, GameObject> corridorTiles = new();
    private Dictionary<Vector2Int, RoomData> tileToRoom = new();
    private HashSet<Vector2Int> revealedTiles = new();

    private GameObject minimapParent;
    private GameObject playerIcon;
    private Transform player;

    void Awake()
    {
        Instance = this;
    }

    void Start()
    {
        player = GameObject.FindGameObjectWithTag("Player")?.transform;
        CreatePlayerIcon();
    }

    void Update()
    {
        if (player == null) return;

        UpdatePlayerIcon();

        if (tileToRoom.Count == 0) return;

        Vector2Int playerTile = MonsterPathfinder.Instance.WorldToGrid(player.position);

        // Открываем тайл на котором стоит игрок
        RevealTile(playerTile);

        // Если это комната — открываем всю комнату
        if (tileToRoom.ContainsKey(playerTile))
        {
            RoomData currentRoom = tileToRoom[playerTile];
            RevealRoomTiles(currentRoom);
        }
    }

    private void CreatePlayerIcon()
    {
        playerIcon = GameObject.CreatePrimitive(PrimitiveType.Quad);
        playerIcon.name = "PlayerIcon";
        playerIcon.layer = LayerMask.NameToLayer("Minimap");

        var renderer = playerIcon.GetComponent<MeshRenderer>();
        renderer.material = new Material(minimapMaterial);
        renderer.material.color = playerIconColor;

        Destroy(playerIcon.GetComponent<Collider>());
        playerIcon.transform.localScale = Vector3.one * playerIconSize;
    }

    private void UpdatePlayerIcon()
    {
        Vector3 pos = player.position;
        pos.z = -1f;
        playerIcon.transform.position = pos;
    }

    public void Generate(List<RoomData> rooms, List<CorridorData> corridors, float worldTileSize)
    {
        tileSize = worldTileSize;

        minimapParent = new GameObject("Minimap_Tiles");
        minimapParent.layer = LayerMask.NameToLayer("Minimap");

        foreach (var room in rooms)
        {
            foreach (var localTile in room.OccupiedTiles)
            {
                Vector2Int worldTile = room.WorldPosition + localTile;
                Vector3 worldPos = new Vector3(worldTile.x * tileSize, worldTile.y * tileSize, 0f);

                GameObject tileObj = CreateTileQuad($"RoomTile_{worldTile}", worldPos, GetRoomColor(room));
                tileObj.SetActive(false);

                roomTiles[worldTile] = tileObj;
                tileToRoom[worldTile] = room;
            }
        }

        foreach (var corridor in corridors)
        {
            foreach (var tile in corridor.Path)
            {
                Vector3 worldPos = new Vector3(tile.x * tileSize, tile.y * tileSize, 0f);

                GameObject tileObj = CreateTileQuad($"CorridorTile_{tile}", worldPos, corridorColor);
                tileObj.SetActive(false);

                corridorTiles[tile] = tileObj;
            }
        }

        LevelGenLog.Log($"[Minimap] Created {roomTiles.Count} room tiles + {corridorTiles.Count} corridor tiles");
    }

    private GameObject CreateTileQuad(string name, Vector3 position, Color color)
    {
        GameObject quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
        quad.name = name;
        quad.transform.position = position;
        quad.layer = LayerMask.NameToLayer("Minimap");
        quad.transform.SetParent(minimapParent.transform);

        var renderer = quad.GetComponent<MeshRenderer>();
        renderer.material = new Material(minimapMaterial);
        renderer.material.color = color;

        Destroy(quad.GetComponent<Collider>());
        quad.transform.localScale = Vector3.one * tileSize * tileIconScale;

        return quad;
    }

    private void RevealTile(Vector2Int tile)
    {
        if (revealedTiles.Contains(tile)) return;

        // Коридор
        if (corridorTiles.ContainsKey(tile))
        {
            corridorTiles[tile].SetActive(true);
            revealedTiles.Add(tile);
        }
        // Комната (один тайл, на всякий случай)
        else if (roomTiles.ContainsKey(tile))
        {
            roomTiles[tile].SetActive(true);
            revealedTiles.Add(tile);
        }
    }

    private void RevealRoomTiles(RoomData room)
    {
        foreach (var localTile in room.OccupiedTiles)
        {
            Vector2Int worldTile = room.WorldPosition + localTile;

            if (roomTiles.ContainsKey(worldTile) && !revealedTiles.Contains(worldTile))
            {
                roomTiles[worldTile].SetActive(true);
                revealedTiles.Add(worldTile);
                // Цвет не меняем — остаётся оригинальный цвет комнаты
            }
        }
    }

    private Color GetRoomColor(RoomData room)
    {
        switch (room.Interactive)
        {
            case RoomInteractiveType.Workbench: return workstationColor;
            case RoomInteractiveType.QuotaTerminal: return terminalColor;
            case RoomInteractiveType.Capsule: return capsuleColor;
            case RoomInteractiveType.LightSwitch: return lightSwitchColor;
        }

        return room.ZoneType switch
        {
            RoomZoneType.Base => baseRoomColor,
            RoomZoneType.Med => medRoomColor,
            RoomZoneType.Electro => electroRoomColor,
            _ => baseRoomColor
        };
    }
}