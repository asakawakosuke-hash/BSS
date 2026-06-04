using System;
using UnityEngine;
using VisionSystem;

[Serializable]
public class MetronomeFlickerVision : FlickerVision, IBeatable
{
    [SerializeField] private BeatPattern _pattern = new BeatPattern();

    private Metronome _metronome;

    private void OnEnable() => _metronome.Register(this);
    private void OnDisable() => _metronome.Unregister(this);

    public override void Initialize(VisionInitContext ctx)
    {
        base.Initialize(ctx);
        IsEnd = false;
        _metronome = ctx.Metronome;
        _metronome.Register(this);
    }

    public override void OnBeat(int beat, int totalBeat)
    {
        if (_pattern == null) return;
        IsActive = _pattern.IsActive(beat, totalBeat);
    }

    public void Dispose()
    {
        _metronome?.Unregister(this);
    }
}