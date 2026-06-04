// ============================================================
//  BGM定義  ―  1曲 = 複数のAudioSourceトラック（インタラクティブ用）
// ============================================================

using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class BGMTrack
{
    public string trackName;          // 例 "Drum", "Guitar", "Bass"
    public AudioClip clip;
    [Range(0f, 1f)] public float defaultVolume = 1f;
}

[System.Serializable]
public class BGMData
{
    public string id;                 // BGM識別ID
    public float bpm = 120f;
    public int beatsPerBar = 4;       // 拍子の分子
    public int subdivision = 4;       // Metronomeに渡す細分割（16分音符なら4）

    [Header("ループ区間（秒）― 最初のデフォルト値")]
    public float loopStart = 0f;
    public float loopEnd = 0f;        // 0 = クリップ末尾

    [Header("トラック一覧（インタラクティブ用）")]
    public List<BGMTrack> tracks = new();
}

// ============================================================
//  SE定義
// ============================================================

[System.Serializable]
public class SEData
{
    public string id;
    public AudioClip clip;
    [Range(0f, 1f)] public float defaultVolume = 1f;
}

// ============================================================
//  ループ区間プリセット（ステージ進行で切り替える単位）
// ============================================================

[System.Serializable]
public class LoopSection
{
    public string label;              // "Intro", "Phase2" など
    public float loopStart;
    public float loopEnd;
}
