// Enemy.cs
using UnityEngine;
using UnityEngine.Rendering;
using VisionSystem;

public class Enemy : MonoBehaviour, IBeatable, IHittable
{
    [SerializeField] private Metronome metronome;

    [SerializeField]
    private BeatPattern pattern = new BeatPattern();
    [SerializeField]
    private VisionSystem.VisionController _visionController;

    [SerializeField] private TilemapController _tilemapController;

    // IHittable
    [SerializeField] private int ownerID = 1; // 敵陣営ID（例: 1）
    public int OwnerID => ownerID;

    [SerializeReference]
    private MovementComponent _movement;
    private Vector3 _targetWorldPos;
    private bool _isMoving;

    private float _moveT;
    private float _moveDuration;
    private Vector3 _moveFrom;

    private void OnEnable() => metronome.Register(this);
    private void OnDisable() => metronome.Unregister(this);

    private void Start()
    {
        var startCell = _tilemapController.WorldToCell(transform.position);
        _movement.Initialize(_tilemapController, startCell);
        _targetWorldPos = transform.position;
    }

    private void Update()
    {
        if (!_isMoving) return;

        _moveT += Time.deltaTime / _moveDuration;
        float eased = Mathf.Pow(Mathf.Clamp01(_moveT), 1f / 3f); // EaseOutCubic
        transform.position = Vector3.Lerp(_moveFrom, _targetWorldPos, eased);

        if (_moveT >= 1f)
        {
            transform.position = _targetWorldPos;
            _isMoving = false;
        }
    }

    public void OnBeat(int beat, int totalBeat)
    {
        if (pattern == null || !pattern.IsActive(beat, totalBeat)) return;
        StartMove();
    }

    private void StartMove()
    {
        _moveFrom = transform.position;
        _targetWorldPos = _movement.GetNextPosition();
        _movement.OnReachedCurrentTarget();

        // セル座標で差分を取る → 必ず軸平行の整数ベクトル
        var fromCell = _tilemapController.WorldToCell(_moveFrom);
        var toCell = _tilemapController.WorldToCell(_targetWorldPos);
        var delta = toCell - fromCell;
        _visionController.SetFacing(DeltaToFacing(delta));

        _moveDuration = pattern.GetBeatDuration(metronome.BeatInterval);
        _moveT = 0f;
        _isMoving = true;
    }

    private DirectionFlags DeltaToFacing(Vector2Int delta)
    {
        if (delta.x > 0) return DirectionFlags.Right;
        if (delta.x < 0) return DirectionFlags.Left;
        if (delta.y > 0) return DirectionFlags.Up;
        return DirectionFlags.Down;
    }

    /// <summary>
    /// 攻撃を受けた時の処理
    /// </summary>
    public void Hit(int attackerID)
    {
        // フレンドリーファイアチェック（同陣営なら無効）
        if (attackerID == ownerID) return;

        Explode();
    }

    private void Explode()
    {
        // TODO: 爆散エフェクト再生
        // Instantiate(explodeEffect, transform.position, Quaternion.identity);
        Debug.Log($"{gameObject.name} が爆散！");
        Destroy(gameObject);
    }
}