using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class OutlineGlitchBurstController : MonoBehaviour, IBeatable
{
    [Header("Target Renderers")]
    [Tooltip("空のまま = 自身の Renderer を自動取得。")]
    public List<Renderer> targetRenderers = new List<Renderer>();

    [Header("Metronome")]
    public Metronome metronome;

    [Header("Beat Pattern")]
    public BeatPattern burstPattern = new BeatPattern
    {
        division = BeatPattern.Division.Four,
        beats = new bool[] { true, false, false, false }
    };

    [Header("Burst Mode")]
    [Tooltip("ON = 一定強度で点灯し続ける / OFF = Attack-Hold-Release でアニメーション")]
    public bool constantBurst = false;
    [Tooltip("constantBurst ON 時の強度")]
    [Range(0f, 1f)] public float constantIntensity = 1f;

    [Header("Burst Shape (constantBurst OFF 時のみ有効)")]
    [Range(0.01f, 0.49f)] public float attackRatio = 0.08f;
    [Range(0.1f, 0.9f)] public float holdEndRatio = 0.5f;

    [Header("Idle Glow")]
    [Range(0f, 0.3f)] public float idleIntensity = 0.04f;

    // ── Private ───────────────────────────────────────────────────
    private List<Material> _mats = new List<Material>();
    private float _current;
    private float _burstTarget;
    private bool _initialized;
    private Coroutine _burstRoutine;

    private static readonly int PropBurst = Shader.PropertyToID("_BurstIntensity");

    // ──────────────────────────────────────────────────────────────

    void Awake()
    {
        if (targetRenderers == null || targetRenderers.Count == 0)
        {
            var r = GetComponent<Renderer>();
            if (r != null) targetRenderers.Add(r);
        }
        if (targetRenderers.Count == 0)
        {
            Debug.LogWarning($"[OutlineGlitchBurstController] '{name}' に Renderer がありません。", this);
            enabled = false;
            return;
        }
        foreach (var rend in targetRenderers)
            if (rend != null) _mats.Add(rend.material);

        _current = idleIntensity;
        _burstTarget = 0f;
        _initialized = true;

        if (constantBurst) _burstTarget = constantIntensity;
    }

    void OnEnable() => metronome?.Register(this);
    void OnDisable() => metronome?.Unregister(this);

    // ── IBeatable ─────────────────────────────────────────────────

    public void OnBeat(int beat, int totalBeat)
    {
        if (!_initialized) return;
        if (constantBurst) return;
        if (!burstPattern.IsActive(beat, totalBeat)) return;

        float stepDuration = burstPattern.GetBeatDuration(metronome.BeatInterval);
        StartBurst(stepDuration);
    }

    // ── Update ────────────────────────────────────────────────────

    void Update()
    {
        if (!_initialized || _mats.Count == 0) return;

        if (constantBurst) _burstTarget = constantIntensity;

        _current = Mathf.Lerp(idleIntensity, 1f, _burstTarget);

        foreach (var mat in _mats)
            if (mat != null) mat.SetFloat(PropBurst, _current);
    }

    // ── バースト制御 ──────────────────────────────────────────────

    private void StartBurst(float stepDuration)
    {
        if (_burstRoutine != null) StopCoroutine(_burstRoutine);
        _burstRoutine = StartCoroutine(BurstRoutine(stepDuration));
    }

    private IEnumerator BurstRoutine(float stepDuration)
    {
        float attackTime = stepDuration * attackRatio;
        float holdTime = stepDuration * (holdEndRatio - attackRatio);
        float releaseTime = stepDuration * (1f - holdEndRatio);

        float elapsed = 0f;
        while (elapsed < attackTime)
        {
            elapsed += Time.deltaTime;
            _burstTarget = Mathf.Clamp01(elapsed / attackTime);
            yield return null;
        }
        _burstTarget = 1f;

        yield return new WaitForSeconds(holdTime);

        elapsed = 0f;
        while (elapsed < releaseTime)
        {
            elapsed += Time.deltaTime;
            _burstTarget = Mathf.Clamp01(1f - elapsed / releaseTime);
            yield return null;
        }
        _burstTarget = 0f;
        _burstRoutine = null;
    }

    // ── 公開 API ─────────────────────────────────────────────────

    /// <summary>constantBurst モードを切り替える</summary>
    public void SetConstantBurst(bool enable, float intensity = -1f)
    {
        constantBurst = enable;
        if (intensity >= 0f) constantIntensity = intensity;

        if (!enable)
        {
            _burstTarget = 0f;
            if (_burstRoutine != null) { StopCoroutine(_burstRoutine); _burstRoutine = null; }
        }
    }

    public void TriggerBurst(float duration = -1f)
    {
        if (constantBurst) return;
        float d = duration > 0f ? duration : metronome.BeatInterval;
        StartBurst(d);
    }

    public void AddRenderer(Renderer r)
    {
        if (r == null || targetRenderers.Contains(r)) return;
        targetRenderers.Add(r);
        _mats.Add(r.material);
    }

    void OnDestroy()
    {
        foreach (var mat in _mats)
            if (mat != null) Destroy(mat);
        _mats.Clear();
    }
}