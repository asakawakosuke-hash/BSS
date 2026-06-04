// SlashHandler.cs（新設）
using UnityEngine;
using System.Collections.Generic;

public class SlashHandler : MonoBehaviour
{
    [SerializeField] private float detectRadius = 0.4f;
    [SerializeField] private int ownerID;

    private readonly HashSet<IHittable> _hitTargets = new();
    private bool _isSlashing;

    private readonly List<Vector3> _passedPositions = new();

    public void OnSlashStart()
    {
        _hitTargets.Clear();
        _passedPositions.Clear();
        _isSlashing = true;
    }

    public void OnEnteredCell(Vector3 worldPos)
    {
        if (!_isSlashing) return;
        _passedPositions.Add(worldPos);
        HitAtPosition(worldPos);
    }

    public void OnSlashEnd(Vector3 worldPos)
    {
        if (!_isSlashing) return;
        _passedPositions.Add(worldPos);

        // 通過セル全て再判定
        foreach (var pos in _passedPositions)
            HitAtPosition(pos);

        _isSlashing = false;
    }

    private void HitAtPosition(Vector3 worldPos)
    {
        var hits = Physics.OverlapSphere(worldPos, detectRadius);
        foreach (var col in hits)
        {
            if (col.gameObject == gameObject) continue;
            if (!col.TryGetComponent<IHittable>(out var hittable)) continue;
            if (_hitTargets.Contains(hittable)) continue;

            _hitTargets.Add(hittable);
            hittable.Hit(ownerID);
        }
    }
}