using System;
using UnityEngine;
using VisionSystem;

[Serializable]
public class MetronomeRotatingVision : RotatingVision
{
    [SerializeField] private float[] _angles = { 0f, 90f, -90f, 180f }; // 拍ごとの角度
    private int _index = 0;

    public override void OnBeat(int beat, int totalBeat)
    {
        if (_angles.Length == 0) return;
        RotationAngle = _angles[_index % _angles.Length];
        _index++;
    }
}