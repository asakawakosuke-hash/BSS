// Player.cs
using UnityEngine;
using UnityEngine.InputSystem;

public class Player : MonoBehaviour, IBeatable
{
    [SerializeField] private Metronome metronome;
    [SerializeField] private TilemapController tilemapController;
    [SerializeField] private float beatWindowSeconds = 0.083f;
    [SerializeField] private PortalWarpHandler portalWarpHandler;
    [SerializeField] private SlashHandler slashHandler;

    private PlayerMovement _movement;

    // 補間状態
    private bool _isMoving;
    private bool _isJustMove;
    private Vector3 _moveFrom;
    private Vector3 _moveTo;
    private float _speed;

    // ビートタイミング
    private float _lastBeatTime = -999f;
    private float _delayTimer;
    private float _delayDuration;
    private bool _isDelaying;

    // セル踏み込み検出
    private Vector2Int _lastCheckedCell;

    private void OnEnable() => metronome.Register(this);
    private void OnDisable() => metronome.Unregister(this);

    private void Start()
    {
        var startCell = tilemapController.WorldToCell(transform.position);
        _movement = new PlayerMovement();
        _movement.Initialize(tilemapController, startCell);
        _lastCheckedCell = startCell;
        portalWarpHandler.Initialize(this, _movement);
    }

    private void Update()
    {
        if (_isMoving)
        {
            UpdateMovement();
            return;
        }

        if (Keyboard.current == null) return;
        if (Keyboard.current.upArrowKey.wasPressedThisFrame) TryMove(Vector2Int.up);
        if (Keyboard.current.downArrowKey.wasPressedThisFrame) TryMove(Vector2Int.down);
        if (Keyboard.current.leftArrowKey.wasPressedThisFrame) TryMove(Vector2Int.left);
        if (Keyboard.current.rightArrowKey.wasPressedThisFrame) TryMove(Vector2Int.right);
    }

    private void UpdateMovement()
    {
        // タメ中
        if (_isDelaying)
        {
            _delayTimer += Time.deltaTime;
            if (_delayTimer < _delayDuration) return;
            _isDelaying = false;
        }

        Vector3 next = Vector3.MoveTowards(
            transform.position,
            _moveTo,
            _speed * Time.deltaTime
        );
        transform.position = next;

        // セル踏み込み検出（ジャスト移動のみ）
        if (_isJustMove)
        {
            Vector2Int nowCell = tilemapController.WorldToCell(next);
            if (nowCell != _lastCheckedCell)
            {
                Vector3 cellWorld = tilemapController.GetCellCenterWorld(nowCell);
                portalWarpHandler.OnEnteredCell(nowCell, _movement.LastMoveDirection);
                slashHandler.OnEnteredCell(cellWorld);
                _lastCheckedCell = nowCell;
            }
        }

        // 到達
        if (Vector3.Distance(next, _moveTo) < 0.001f)
        {
            transform.position = _moveTo;
            _isMoving = false;
            _movement.OnReachedCurrentTarget();

            if (_isJustMove)
                slashHandler.OnSlashEnd(transform.position);
        }
    }

    public void OnBeat(int beat, int totalBeat)
    {
        _lastBeatTime = Time.time;
    }

    private void TryMove(Vector2Int direction)
    {
        bool isOnBeat = (Time.time - _lastBeatTime) <= beatWindowSeconds;
        if (!_movement.SetDirection(direction)) return;

        _moveFrom = transform.position;
        _moveTo = _movement.GetNextPosition();
        float dist = Vector3.Distance(_moveFrom, _moveTo);

        _isJustMove = isOnBeat;

        if (isOnBeat)
        {
            float moveDuration = metronome.BeatInterval * 0.5f;
            _speed = dist / moveDuration;
            _delayDuration = metronome.BeatInterval * 0.5f;
            _delayTimer = 0f;
            _isDelaying = true;
            slashHandler.OnSlashStart();
        }
        else
        {
            _speed = dist / (metronome.BeatInterval * 4f);
            _isDelaying = false;
        }

        _lastCheckedCell = tilemapController.WorldToCell(_moveFrom);
        _isMoving = true;
    }
}