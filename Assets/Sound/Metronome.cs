using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// IBeatable は IBeatable.cs に定義済みのため、ここでは定義しない

public class Metronome : MonoBehaviour
{
    [SerializeField] private float bpm = 120f;

    private readonly List<IBeatable> _subscribers = new();
    private int _currentBeat;   // 0〜15
    private int _totalBeat;
    private float _interval;
    private Coroutine _tickCoroutine;

    // AudioManagerから渡される音楽開始dspTime
    private double _musicStartDspTime = -1.0;
    private bool _syncedToMusic = false;

    // --- 購読 ---
    public void Register(IBeatable beatable) => _subscribers.Add(beatable);
    public void Unregister(IBeatable beatable) => _subscribers.Remove(beatable);

    private void Start()
    {
        _interval = (60f / bpm) / 4f;
        _tickCoroutine = StartCoroutine(Tick());
    }

    private void OnDestroy()
    {
        if (_tickCoroutine != null) StopCoroutine(_tickCoroutine);
    }

    private IEnumerator Tick()
    {
        double nextTick;

        if (_syncedToMusic && _musicStartDspTime > 0.0)
            // 音楽開始時刻を0拍目として絶対時間でアライン
            nextTick = _musicStartDspTime + _interval;
        else
            nextTick = AudioSettings.dspTime + _interval;

        while (true)
        {
            while (AudioSettings.dspTime < nextTick)
                yield return null;

            Broadcast();
            nextTick += _interval;
        }
    }

    private void Broadcast()
    {
        for (int i = _subscribers.Count - 1; i >= 0; i--)
            _subscribers[i].OnBeat(_currentBeat, _totalBeat);

        _currentBeat = (_currentBeat + 1) % 16;
        _totalBeat++;
    }

    // BPM をランタイムで変えたい場合
    public void SetBpm(float newBpm)
    {
        bpm = newBpm;
        _interval = (60f / newBpm) / 4f;
    }

    /// <summary>AudioManagerがBGM再生時に呼ぶ。BPM・拍子・音楽開始時刻を受け取りTickを再起動する。</summary>
    public void SetBgmInfo(float newBpm, int beatsPerBar, int subdivision, double musicStartDspTime = -1.0)
    {
        bpm = newBpm;
        _interval = (60f / bpm) / subdivision;

        _currentBeat = 0;
        _totalBeat = 0;

        if (musicStartDspTime > 0.0)
        {
            _musicStartDspTime = musicStartDspTime;
            _syncedToMusic = true;
        }
        else
        {
            _syncedToMusic = false;
        }

        if (_tickCoroutine != null) StopCoroutine(_tickCoroutine);
        _tickCoroutine = StartCoroutine(Tick());
    }

    public float BeatInterval => _interval;
    public float Bpm => bpm;
}