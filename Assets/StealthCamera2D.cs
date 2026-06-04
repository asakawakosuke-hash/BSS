using UnityEngine;

public class StealthCamera2D : MonoBehaviour
{
    [Header("追従対象")]
    public Transform target;

    [Header("追従速度")]
    [Range(1f, 20f)]
    public float followSpeed = 6f;       // 基本追従速度（Lerp係数）
    [Range(1f, 20f)]
    public float catchUpSpeed = 12f;     // デッドゾーン外に出たときの加速

    [Header("デッドゾーン（この範囲内はカメラ静止）")]
    public Vector2 deadZoneSize = new Vector2(2f, 1f);

    [Header("先読みオフセット（進行方向を少し先に映す）")]
    public float lookAheadDistance = 2f;
    public float lookAheadSpeed = 4f;    // オフセットが変化するスムーズさ

    [Header("Z固定（2Dなので）")]
    public float cameraZ = -10f;

    // --- 内部変数 ---
    private Vector3 _currentVelocity;   // SmoothDampで使う
    private Vector2 _currentLookAhead;
    private Vector2 _lastTargetPos;

    void LateUpdate()
    {
        if (target == null) return;

        Vector2 targetPos = target.position;
        Vector2 camPos = transform.position;

        // --- 1. 先読みオフセットの計算 ---
        Vector2 moveDir = (targetPos - _lastTargetPos).normalized;
        if (moveDir.magnitude > 0.01f)
        {
            Vector2 desiredLookAhead = moveDir * lookAheadDistance;
            _currentLookAhead = Vector2.Lerp(
                _currentLookAhead,
                desiredLookAhead,
                lookAheadSpeed * Time.deltaTime
            );
        }
        else
        {
            // 止まったら先読みを緩やかに戻す
            _currentLookAhead = Vector2.Lerp(
                _currentLookAhead,
                Vector2.zero,
                lookAheadSpeed * 0.5f * Time.deltaTime
            );
        }
        _lastTargetPos = targetPos;

        // --- 2. 追従目標位置 = プレイヤー + 先読み ---
        Vector2 desiredPos = targetPos + _currentLookAhead;

        // --- 3. デッドゾーン判定 ---
        Vector2 delta = desiredPos - camPos;
        float speed = followSpeed;

        bool outsideDeadZone =
            Mathf.Abs(delta.x) > deadZoneSize.x * 0.5f ||
            Mathf.Abs(delta.y) > deadZoneSize.y * 0.5f;

        if (outsideDeadZone)
        {
            // デッドゾーン外 → 追いつきを加速（ステルスの即死対策）
            speed = catchUpSpeed;
        }

        // --- 4. スムーズに移動（SmoothDamp方式が自然） ---
        Vector3 desired3D = new Vector3(desiredPos.x, desiredPos.y, cameraZ);
        float smoothTime = 1f / speed;  // speedを時間に変換

        transform.position = Vector3.SmoothDamp(
            transform.position,
            desired3D,
            ref _currentVelocity,
            smoothTime
        );
    }

    // デッドゾーンをSceneビューで確認できるギズモ
    void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(0f, 1f, 0.5f, 0.3f);
        Gizmos.DrawCube(transform.position, new Vector3(deadZoneSize.x, deadZoneSize.y, 0));
        Gizmos.color = new Color(0f, 1f, 0.5f, 1f);
        Gizmos.DrawWireCube(transform.position, new Vector3(deadZoneSize.x, deadZoneSize.y, 0));
    }
}