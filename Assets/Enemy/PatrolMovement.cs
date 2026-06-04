using UnityEngine;

[System.Serializable]
public class PatrolMovement : MovementComponent
{
    // [SerializeField] private → public に変更
    public Vector2Int[] Waypoints;

    // ランタイム状態なのでSerializeField不要
    private int _currentIndex;

    protected override void OnInitialize(Vector2Int startCell)
    {
        _currentIndex = 0;
    }

    public override Vector3 GetNextPosition()
    {
        if (Waypoints == null || Waypoints.Length == 0)
            return Provider.GetCellCenterWorld(CurrentCell);

        var target = Waypoints[_currentIndex];
        var next = StepToward(CurrentCell, target);

        if (!Provider.IsWalkable(next))
            return Provider.GetCellCenterWorld(CurrentCell);

        CurrentCell = next;
        return Provider.GetCellCenterWorld(next);
    }

    public override void OnReachedCurrentTarget()
    {
        if (Waypoints == null || Waypoints.Length == 0) return;

        if (CurrentCell == Waypoints[_currentIndex])
        {
            _currentIndex = (_currentIndex + 1) % Waypoints.Length;
        }
    }


    // マンハッタン距離で1マス進む（斜め移動なし）
    private static Vector2Int StepToward(Vector2Int from, Vector2Int to)
    {
        var delta = to - from;
        if (Mathf.Abs(delta.x) >= Mathf.Abs(delta.y))
            return from + new Vector2Int((int)Mathf.Sign(delta.x), 0);
        else
            return from + new Vector2Int(0, (int)Mathf.Sign(delta.y));
    }

    protected override void OnForcedCellSet(Vector2Int newCell, Vector3 newWorldPos)
    {

    }

    protected override void OnForcedStop()
    {

    }
}