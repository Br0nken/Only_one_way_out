using System.Collections.Generic;
using UnityEngine;

public class LevelDebugGizmos : MonoBehaviour
{
    public List<RoomData> Rooms = new();
    public List<CorridorData> Corridors = new(); // Изменено на CorridorData

    public float TileSize = 1f;

    private void OnDrawGizmos()
    {
        if (Rooms == null) return;

        DrawRooms();
        DrawConnections();
        DrawCorridors();
    }

    void DrawRooms()
    {
        foreach (var room in Rooms)
        {
            Gizmos.color = GetRoomColor(room.ZoneType);

            foreach (var tile in room.OccupiedTiles)
            {
                Vector3 worldPos = ToWorld(tile + room.WorldPosition);
                Gizmos.DrawCube(worldPos, Vector3.one * TileSize * 0.95f);
            }
        }
    }

    Color GetRoomColor(RoomZoneType type)
    {
        return type switch
        {
            RoomZoneType.Base => new Color(0.7f, 0.7f, 0.7f),
            RoomZoneType.Med => new Color(0.7f, 0.2f, 0.2f),
            RoomZoneType.Electro => new Color(0.2f, 0.6f, 0.9f),
            _ => Color.white
        };
    }

    void DrawConnections()
    {
        foreach (var room in Rooms)
        {
            foreach (var conn in room.Connections)
            {
                Vector2Int worldTile = room.WorldPosition + conn.LocalPosition;
                Vector3 pos = ToWorld(worldTile);

                Gizmos.color = conn.IsUsed ? Color.red : Color.green;
                Gizmos.DrawSphere(pos, TileSize * 0.2f);

                Vector3 dir = DirectionUtils.ToVector3(conn.Direction);
                Gizmos.DrawLine(
                    pos,
                    pos + dir * TileSize * 0.8f
                );
            }
        }
    }

    void DrawCorridors()
    {
        foreach (var corridor in Corridors)
        {
            for (int i = 0; i < corridor.Path.Count; i++)
            {
                Vector3 pos = ToWorld(corridor.Path[i]);

                // Разные цвета для разных типов сегментов
                Gizmos.color = GetSegmentColor(corridor.SegmentTypes[i]);
                Gizmos.DrawCube(pos, Vector3.one * TileSize * 0.6f);

                // Подпись типа (опционально)
#if UNITY_EDITOR
                UnityEditor.Handles.color = Color.white;
                UnityEditor.Handles.Label(pos, GetSegmentShortName(corridor.SegmentTypes[i]));
#endif

                if (i > 0)
                {
                    Gizmos.color = Color.yellow;
                    Vector3 prev = ToWorld(corridor.Path[i - 1]);
                    Gizmos.DrawLine(prev, pos);
                }
            }
        }
    }

    Color GetSegmentColor(SegmentType type)
    {
        return type switch
        {
            SegmentType.Horizontal => Color.red,
            SegmentType.Vertical => Color.blue,
            SegmentType.Turn_NorthEast => Color.green,
            SegmentType.Turn_NorthWest => Color.cyan,
            SegmentType.Turn_SouthEast => Color.magenta,
            SegmentType.Turn_SouthWest => Color.yellow,
            SegmentType.DeadEnd => Color.gray,
            _ => Color.white
        };
    }

    string GetSegmentShortName(SegmentType type)
    {
        return type switch
        {
            SegmentType.Horizontal => "H",
            SegmentType.Vertical => "V",
            SegmentType.Turn_NorthEast => "NE",
            SegmentType.Turn_NorthWest => "NW",
            SegmentType.Turn_SouthEast => "SE",
            SegmentType.Turn_SouthWest => "SW",
            SegmentType.DeadEnd => "DE",
            _ => "?"
        };
    }

    Vector3 ToWorld(Vector2Int gridPos)
    {
        return new Vector3(
            gridPos.x * TileSize,
            gridPos.y * TileSize,
            0f
        );
    }
}