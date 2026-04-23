using System.Collections.Generic;
using UnityEngine;

public class CorridorData
{
    public List<Vector2Int> Path = new List<Vector2Int>();
    public List<Direction> Directions = new List<Direction>();
    public List<SegmentType> SegmentTypes = new List<SegmentType>();
}

public enum SegmentType
{
    Horizontal,
    Vertical,
    Turn_NorthEast,
    Turn_NorthWest, 
    Turn_SouthEast,
    Turn_SouthWest,
    DeadEnd
}