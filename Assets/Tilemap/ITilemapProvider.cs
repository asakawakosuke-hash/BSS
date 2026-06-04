using UnityEngine;

public interface ITilemapProvider
{
    bool IsWalkable(Vector2Int cell);
    Vector3 GetCellCenterWorld(Vector2Int cell);
    Vector2Int WorldToCell(Vector3 worldPosition);
    bool HasLineOfSight(Vector2Int from, Vector2Int to);
}