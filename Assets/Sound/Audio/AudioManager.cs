using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class AudioManager : MonoBehaviour
{
    // ─── シングルトン ───────────────────────────────────────
    public static AudioManager Instance { get; private set; }

    // ─── Inspector登録 ─────────────────────────────────────
    [Header("BGM リスト")]
    [SerializeField] private List<BGMData> bgmList = new();

    [Header("SE リスト")]
    [SerializeField] private List<SEData> seList = new();

    [Header("SE用 AudioSource プール数")]
    [SerializeField] private int sePoolSize = 8;

    [Header("依存")]
    [SerializeField] private Metronome metronome;

    // ─── 内部状態 ───────────────────────────────────────────

    // BGM: id → データ
    private readonly Dictionary<string, BGMData> _bgmMap = new();
    // SE: id → データ
    private readonly Dictionary<string, SEData> _seMap = new();

    // 現在再生中のBGM
    private BGMData _currentBgm;
    // BGMトラック名 → AudioSource（同一GameObjectにアタッチ）
    private readonly Dictionary<string, AudioSource> _trackSources = new();
    // ループ監視コルーチン
    private Coroutine _loopCoroutine;

    // 現在のループ区間
    private float _loopStart;
    private float _loopEnd;

    // SEプール
    private AudioSource[] _sePool;
    private int _sePoolIndex;

    // 「メイン」トラック（音ズレ基準）
    private AudioSource _mainSource;

    // ================================================================
    //  Unity ライフサイクル
    // ================================================================

    private void Awake()
    {
        // シングルトン
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        BuildMaps();
        BuildSePool();
    }

    // ─── マップ構築 ─────────────────────────────────────────

    private void BuildMaps()
    {
        foreach (var b in bgmList)
            if (!string.IsNullOrEmpty(b.id)) _bgmMap[b.id] = b;

        foreach (var s in seList)
            if (!string.IsNullOrEmpty(s.id)) _seMap[s.id] = s;
    }

    private void BuildSePool()
    {
        _sePool = new AudioSource[sePoolSize];
        for (int i = 0; i < sePoolSize; i++)
        {
            var go = new GameObject($"SE_Pool_{i}");
            go.transform.SetParent(transform);
            _sePool[i] = go.AddComponent<AudioSource>();
        }
    }

    // ================================================================
    //  BGM 再生 / 停止
    // ================================================================

    /// <summary>BGMをIDで再生。既に同一BGMが流れている場合は何もしない。</summary>
    public void PlayBgm(string id, bool forceRestart = false)
    {
        if (!_bgmMap.TryGetValue(id, out var data))
        {
            Debug.LogWarning($"[AudioManager] BGM ID not found: {id}");
            return;
        }

        if (_currentBgm == data && !forceRestart) return;

        StopBgmImmediate();
        _currentBgm = data;

        // ループ区間を初期値でセット
        _loopStart = data.loopStart;
        _loopEnd = (data.loopEnd > 0f) ? data.loopEnd : float.MaxValue;

        // 全トラック・Metronome共通の開始時刻（先に宣言して音ズレ防止）
        double dspStart = AudioSettings.dspTime + 0.1;

        // Metronome へ BPM / 拍子情報と音楽開始時刻を渡す
        if (metronome != null)
            metronome.SetBgmInfo(data.bpm, data.beatsPerBar, data.subdivision, dspStart);

        // トラックのAudioSourceを生成して再生
        _trackSources.Clear();
        _mainSource = null;

        foreach (var track in data.tracks)
        {
            var go = new GameObject($"BGM_{data.id}_{track.trackName}");
            go.transform.SetParent(transform);
            var src = go.AddComponent<AudioSource>();

            src.clip = track.clip;
            src.volume = track.defaultVolume;
            src.loop = false; // ループはコルーチンで制御
            src.playOnAwake = false;

            // 全トラックを同一dspTimeで開始 → 音ズレなし
            src.PlayScheduled(dspStart);

            _trackSources[track.trackName] = src;

            // 最初のトラックをメイン（再生時間の基準）にする
            if (_mainSource == null) _mainSource = src;
        }

        // ループ監視開始
        _loopCoroutine = StartCoroutine(LoopWatcher());
    }

    /// <summary>BGMを停止。</summary>
    public void StopBgm(float fadeTime = 0f)
    {
        if (fadeTime > 0f)
            StartCoroutine(FadeOutBgm(fadeTime));
        else
            StopBgmImmediate();
    }

    private void StopBgmImmediate()
    {
        if (_loopCoroutine != null) { StopCoroutine(_loopCoroutine); _loopCoroutine = null; }

        foreach (var kv in _trackSources)
        {
            if (kv.Value != null)
            {
                kv.Value.Stop();
                Destroy(kv.Value.gameObject);
            }
        }
        _trackSources.Clear();
        _mainSource = null;
        _currentBgm = null;
    }

    // ================================================================
    //  ループ区間制御
    // ================================================================

    /// <summary>ループ区間を秒単位で動的に変更（ステージ進行などから呼ぶ）</summary>
    public void SetLoopSection(float loopStart, float loopEnd)
    {
        _loopStart = loopStart;
        _loopEnd = (loopEnd > 0f) ? loopEnd : float.MaxValue;
    }

    ///// <summary>プリセットのLoopSectionで切り替える</summary>
    //public void SetLoopSection(LoopSection section)
    //    => SetLoopSection(section.loopStart, section.loopEnd);

    /// <summary>現在のメイントラック再生位置（秒）</summary>
    public float CurrentTime => _mainSource != null ? _mainSource.time : 0f;

    private IEnumerator LoopWatcher()
    {
        while (true)
        {
            yield return null; // 毎フレームチェック

            if (_mainSource == null) yield break;

            float t = _mainSource.time;

            // ループ終端を超えたら全トラックをloopStartへシーク
            if (t >= _loopEnd || (!_mainSource.isPlaying && t == 0f && _loopStart > 0f))
            {
                SeekAllTracks(_loopStart);
            }
        }
    }

    /// <summary>全トラックを指定秒数にシーク（メイン基準で揃える）</summary>
    private void SeekAllTracks(float targetTime)
    {
        foreach (var kv in _trackSources)
        {
            if (kv.Value != null)
                kv.Value.time = targetTime;
        }
    }

    // ================================================================
    //  インタラクティブミュージック ― トラック操作
    // ================================================================

    /// <summary>指定トラックのミュート切り替え</summary>
    public void SetTrackMute(string trackName, bool mute)
    {
        if (!_trackSources.TryGetValue(trackName, out var src)) return;

        // メイントラックの再生位置を基準に同期してからミュート解除
        if (!mute && _mainSource != null)
            src.time = _mainSource.time;

        src.mute = mute;
    }

    /// <summary>指定トラックの音量をフェード付きで変更</summary>
    public void SetTrackVolume(string trackName, float volume, float fadeTime = 0f)
    {
        if (!_trackSources.TryGetValue(trackName, out var src)) return;

        if (fadeTime > 0f)
            StartCoroutine(FadeTrackVolume(src, volume, fadeTime));
        else
            src.volume = volume;
    }

    /// <summary>全トラック名を取得（デバッグ・UI用）</summary>
    public IEnumerable<string> GetTrackNames() => _trackSources.Keys;

    // ================================================================
    //  SE 再生
    // ================================================================

    /// <summary>SEをIDで再生</summary>
    public void PlaySe(string id, float volumeScale = 1f)
    {
        if (!_seMap.TryGetValue(id, out var data))
        {
            Debug.LogWarning($"[AudioManager] SE ID not found: {id}");
            return;
        }

        var src = _sePool[_sePoolIndex];
        _sePoolIndex = (_sePoolIndex + 1) % _sePool.Length;

        src.volume = data.defaultVolume * volumeScale;
        src.PlayOneShot(data.clip);
    }

    // ================================================================
    //  フェード
    // ================================================================

    private IEnumerator FadeOutBgm(float duration)
    {
        float elapsed = 0f;
        var initialVolumes = new Dictionary<string, float>();
        foreach (var kv in _trackSources)
            initialVolumes[kv.Key] = kv.Value.volume;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = 1f - Mathf.Clamp01(elapsed / duration);
            foreach (var kv in _trackSources)
                if (kv.Value != null) kv.Value.volume = initialVolumes[kv.Key] * t;
            yield return null;
        }
        StopBgmImmediate();
    }

    private IEnumerator FadeTrackVolume(AudioSource src, float target, float duration)
    {
        float start = src.volume;
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            src.volume = Mathf.Lerp(start, target, elapsed / duration);
            yield return null;
        }
        src.volume = target;
    }

    // ================================================================
    //  ユーティリティ
    // ================================================================

    /// <summary>現在のBGM ID（再生中でなければ null）</summary>
    public string CurrentBgmId => _currentBgm?.id;

    /// <summary>メイントラックの再生進捗 0〜1（ループ区間内）</summary>
    public float LoopProgress
    {
        get
        {
            if (_mainSource == null) return 0f;
            float len = _loopEnd - _loopStart;
            if (len <= 0f) return 0f;
            return Mathf.Clamp01((_mainSource.time - _loopStart) / len);
        }
    }
}