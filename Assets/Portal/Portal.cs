using UnityEngine;

public class Portal : MonoBehaviour
{
    [Header("接続設定")]
    [SerializeField] private Portal targetPortal;
    [SerializeField] private TilemapController _tilemapController;

    public Portal TargetPortal => targetPortal;
    public Vector2Int GridPosition => _gridPosition;

    private Vector2Int _gridPosition;
    private Coroutine _occupyCheckCoroutine;

    private bool IsWatching => _occupyCheckCoroutine != null;
    public bool IsActive => !IsWatching && (targetPortal == null || !targetPortal.IsWatching);

    private void Start()
    {
        _gridPosition = _tilemapController.WorldToCell(transform.position);
        transform.position = _tilemapController.GetCellCenterWorld(_gridPosition);
    }

    public void ForceOccupy(MovementComponent movement)
    {
        if (_occupyCheckCoroutine != null)
            StopCoroutine(_occupyCheckCoroutine);

        _occupyCheckCoroutine = StartCoroutine(OccupyCheckTick(movement));
    }

    private System.Collections.IEnumerator OccupyCheckTick(MovementComponent movement)
    {
        yield return null;

        while (movement != null && movement.CurrentCell == _gridPosition)
            yield return null;

        _occupyCheckCoroutine = null;
    }

    private void OnDisable()
    {
        if (_occupyCheckCoroutine != null)
        {
            StopCoroutine(_occupyCheckCoroutine);
            _occupyCheckCoroutine = null;
        }
    }
}