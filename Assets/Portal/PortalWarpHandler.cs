// PortalWarpHandler.cs
using UnityEngine;

public class PortalWarpHandler : MonoBehaviour
{
    [SerializeField] private TilemapController tilemapController;
    [SerializeField] private int maxSearchCells = 20;

    private Player _player;
    private MovementComponent _movement;
    private Vector2Int _lastMoveDirection;

    public void Initialize(Player player, MovementComponent movement) // MovementComponentで受け取る
    {
        _player = player;
        _movement = movement;
    }
    public void OnEnteredCell(Vector2Int cell, Vector2Int moveDirection)
    {
        var worldPos = tilemapController.GetCellCenterWorld(cell);
        var hits = Physics.OverlapSphere(worldPos, 0.4f);
        Portal portal = null;
        foreach (var col in hits)
        {
            if (col.TryGetComponent<Portal>(out var p))
            {
                portal = p;
                break;
            }
        }

        if (portal == null) return;
        if (!portal.IsActive) return;
        if (portal.TargetPortal == null) return;

        // ここが抜けていた
        Vector2Int destCell = portal.TargetPortal.GridPosition;
        Vector3 destWorld = tilemapController.GetCellCenterWorld(destCell);

        portal.ForceOccupy(_movement);
        portal.TargetPortal.ForceOccupy(_movement);

        _movement.ForceSetCell(destCell, destWorld);
        _player.transform.position = destWorld;

        if (_movement is PlayerMovement linear)
        {
            Vector2Int? newDest = ResolveWall(moveDirection, destCell);
            if (newDest == null)
            {
                _movement.ForceStop();
                return;
            }
           // linear.ForceSetDestination(newDest.Value);
        }
        else
        {
            _movement.ForceStop();
        }
    }

    private Vector2Int? ResolveWall(Vector2Int direction, Vector2Int from)
    {
        Vector2Int next = from;
        for (int i = 0; i < maxSearchCells; i++)
        {
            Vector2Int candidate = next + direction;
            if (!tilemapController.IsWalkable(candidate)) break;
            next = candidate;
        }
        if (next == from) return null;
        return next;
    }
}