using UnityEngine;
using UnityEngine.Tilemaps;

public class TilemapController : MonoBehaviour, ITilemapProvider
{
    [SerializeField] private Tilemap tilemap;

    public bool IsWalkable(Vector2Int cell)
    {
        return !tilemap.HasTile(new Vector3Int(cell.x, cell.y, 0));
    }

    public Vector3 GetCellCenterWorld(Vector2Int cell)
    {
        return tilemap.GetCellCenterWorld(new Vector3Int(cell.x, cell.y, 0));
    }

    public Vector2Int WorldToCell(Vector3 worldPosition)
    {
        var cell3 = tilemap.WorldToCell(worldPosition);
        return new Vector2Int(cell3.x, cell3.y);
    }

    /// <summary>
    /// Bresenhamの直線アルゴリズムで from→to の経路上に壁タイルがないか確認する。
    /// from / to 自体は除外（プレイヤーや敵のいるセルは壁ではない前提）
    /// </summary>
    public bool HasLineOfSight(Vector2Int from, Vector2Int to)
    {
        foreach (var cell in BresenhamLine(from, to))
        {
            // 端点は除外
            if (cell == from || cell == to) continue;

            if (!IsWalkable(cell)) return false; // 壁があった
        }
        return true;
    }

    // Bresenham直線上のセルを列挙
    private static System.Collections.Generic.IEnumerable<Vector2Int> BresenhamLine(
        Vector2Int a, Vector2Int b)
    {
        int x = a.x, y = a.y;
        int dx = Mathf.Abs(b.x - a.x), dy = Mathf.Abs(b.y - a.y);
        int sx = a.x < b.x ? 1 : -1;
        int sy = a.y < b.y ? 1 : -1;
        int err = dx - dy;

        while (true)
        {
            yield return new Vector2Int(x, y);
            if (x == b.x && y == b.y) break;

            int e2 = 2 * err;
            if (e2 > -dy) { err -= dy; x += sx; }
            if (e2 < dx) { err += dx; y += sy; }
        }
    }
}