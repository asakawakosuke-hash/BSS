// PlayerMovement.cs
using UnityEngine;

[System.Serializable]
public class PlayerMovement : MovementComponent
{
    [SerializeField] private int maxSearchCells = 100;

    public Vector2Int LastMoveDirection { get; private set; }

    private Vector2Int _pendingDestination;
    private bool _hasDestination;

    protected override void OnInitialize(Vector2Int startCell) { }

    public bool SetDirection(Vector2Int direction)
    {
        LastMoveDirection = direction;
        Vector2Int? destination = ResolveWall(direction);
        if (destination == null) return false;

        _pendingDestination = destination.Value;
        _hasDestination = true;
        CurrentCell = destination.Value;
        return true;
    }

    public override Vector3 GetNextPosition()
    {
        if (!_hasDestination)
            return Provider.GetCellCenterWorld(CurrentCell);
        return Provider.GetCellCenterWorld(_pendingDestination);
    }

    public override void OnReachedCurrentTarget()
    {
        _hasDestination = false;
    }

    private Vector2Int? ResolveWall(Vector2Int direction)
    {
        Vector2Int next = CurrentCell;
        for (int i = 0; i < maxSearchCells; i++)
        {
            Vector2Int candidate = next + direction;
            if (!Provider.IsWalkable(candidate)) break;
            next = candidate;
            if (i == maxSearchCells - 1) return null;
        }
        if (next == CurrentCell) return null;
        return next;
    }

    protected override void OnForcedCellSet(Vector2Int newCell, Vector3 newWorldPos)
    {
        _hasDestination = false;
    }

    protected override void OnForcedStop()
    {
        _hasDestination = false;
    }
}