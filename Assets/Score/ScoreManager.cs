using System;
using UnityEngine;

public class ScoreManager : MonoBehaviour, IScoreReceiver
{
    [Header("クリアタイム上限(秒)")]
    [SerializeField] private float timeLimitSeconds = 60f;

    public enum Rank { C, B, A, S }

    public event Action OnCleared;

    public static ScoreManager Instance { get; private set; }

    // ---- 内部状態 ----

    private bool _neverDetected = true;
    private bool _allCollected = false;
    private bool _withinTimeLimit = false;
    private int _totalCollectibles = 0;
    private int _collectedCount = 0;
    private float _elapsedTime = 0f;
    private bool _isRunning = false;

    /// <summary>
    /// LoadScene をまたいで判定を持ち越すためのスナップショット。
    /// PreserveState() で保存、StartStage() 冒頭で復元後にクリアする。
    /// </summary>
    private bool _preserved = false;
    private bool _savedNeverDetected;
    private int _savedCollectedCount;

    // ---- 公開プロパティ ----

    public Rank CurrentRank => CalcRank();
    public float ElapsedTime => _elapsedTime;
    public bool NeverDetected => _neverDetected;
    public bool AllCollected => _allCollected;
    public bool WithinTimeLimit => _withinTimeLimit;

    // ---- Unity ライフサイクル ----

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    private void Update()
    {
        if (_isRunning) _elapsedTime += Time.deltaTime;
    }

    // ---- ステージ開始 ----

    public void StartStage(int totalCollectibles)
    {
        _totalCollectibles = totalCollectibles;
        _elapsedTime = 0f;
        _withinTimeLimit = false;
        _isRunning = true;

        // 持ち越しがあれば復元、なければ初期化
        if (_preserved)
        {
            _neverDetected = _savedNeverDetected;
            _collectedCount = _savedCollectedCount;
            _allCollected = (_collectedCount >= _totalCollectibles);
            _preserved = false;
        }
        else
        {
            _neverDetected = true;
            _collectedCount = 0;
            _allCollected = false;
        }
    }

    // ---- 持ち越し / リセット ----

    /// <summary>
    /// LoadScene 前に呼ぶ。判定状態をスナップショットとして保持する。
    /// </summary>
    public void PreserveState()
    {
        _savedNeverDetected = _neverDetected;
        _savedCollectedCount = _collectedCount;
        _preserved = true;
    }

    /// <summary>
    /// LoadScene 前に呼ぶ。次の StartStage で完全リセットする。
    /// </summary>
    public void ResetState()
    {
        _preserved = false;
    }

    // ---- IScoreReceiver ----

    public void NotifyCollectibleCollected()
    {
        _collectedCount++;
        _allCollected = (_collectedCount >= _totalCollectibles);
    }

    public void NotifyPlayerDetected()
    {
        _neverDetected = false;
    }

    public void NotifyStageClear()
    {
        if (!_isRunning) return;
        _isRunning = false;
        _withinTimeLimit = (_elapsedTime <= timeLimitSeconds);

        Debug.Log($"[ScoreManager] クリア rank={CalcRank()} time={_elapsedTime:F1}s");
        OnCleared?.Invoke();
    }

    // ---- 内部 ----

    private Rank CalcRank()
    {
        int score = (_neverDetected ? 1 : 0)
                  + (_allCollected ? 1 : 0)
                  + (_withinTimeLimit ? 1 : 0);
        return score switch { 1 => Rank.B, 2 => Rank.A, 3 => Rank.S, _ => Rank.C };
    }
}