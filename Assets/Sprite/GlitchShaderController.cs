using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class GlitchShaderController : MonoBehaviour, IBeatable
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

    [Header("Glitch Intensity")]
    [Range(0f, 1f)] public float burstIntensity = 0.9f;
    [Range(0f, 1f)] public float idleIntensity = 0.15f;

    [Header("Chromatic Aberration Animation")]
    public bool animateChroma = true;
    [Range(0f, 0.05f)] public float chromaMin = 0.005f;
    [Range(0f, 0.1f)] public float chromaMax = 0.04f;
    public float chromaAnimSpeed = 1.5f;

    [Header("Color Cycling")]
    public bool cycleGlowColor = true;
    public Gradient glowColorGradient;

    // ── Private ───────────────────────────────────────────────────
    private List<Material> _mats = new List<Material>();
    private float _currentIntensity;
    private float _burstTarget;   // 0〜1（BurstRoutine が直接書き換える）
    private float _colorCycleTime;
    private bool _initialized;
    private Coroutine _burstRoutine;

    private static readonly int PropIntensity = Shader.PropertyToID("_GlitchIntensity");
    private static readonly int PropChroma = Shader.PropertyToID("_ChromaticAberration");
    private static readonly int PropGlowColor = Shader.PropertyToID("_GlowColor");
    private static readonly int PropScanSpeed = Shader.PropertyToID("_ScanLineSpeed");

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
            Debug.LogWarning($"[GlitchShaderController] '{name}' に Renderer がありません。", this);
            enabled = false;
            return;
        }
        foreach (var rend in targetRenderers)
            if (rend != null) _mats.Add(rend.material);

        if (glowColorGradient == null || glowColorGradient.colorKeys.Length < 2)
            glowColorGradient = BuildDefaultGradient();

        _currentIntensity = idleIntensity;
        _initialized = true;

        // constantBurst の初期状態を反映
        if (constantBurst) _burstTarget = constantIntensity;
    }

    void OnEnable() => metronome?.Register(this);
    void OnDisable() => metronome?.Unregister(this);

    // ── IBeatable ─────────────────────────────────────────────────

    public void OnBeat(int beat, int totalBeat)
    {
        if (!_initialized) return;

        // constantBurst モードはビートで強度を変えない
        if (constantBurst) return;

        if (!burstPattern.IsActive(beat, totalBeat)) return;

        float stepDuration = burstPattern.GetBeatDuration(metronome.BeatInterval);
        StartBurst(stepDuration);
    }

    // ── Update ────────────────────────────────────────────────────

    void Update()
    {
        if (!_initialized || _mats.Count == 0) return;

        float dt = Time.deltaTime;
        float now = Time.time;

        // constantBurst モード中は _burstTarget を毎フレーム上書き
        if (constantBurst) _burstTarget = constantIntensity;

        _currentIntensity = Mathf.Lerp(idleIntensity, burstIntensity, _burstTarget);

        float scanTarget = _burstTarget > 0.5f ? 8f : 1f;

        float chroma = 0f;
        if (animateChroma)
        {
            float t = (Mathf.Sin(now * chromaAnimSpeed) + 1f) * 0.5f;
            float boost = _burstTarget > 0.5f ? 1.5f : 1f;
            chroma = Mathf.Lerp(chromaMin, chromaMax, t) * boost;
        }

        Color glowCol = Color.white;
        if (cycleGlowColor)
        {
            _colorCycleTime = (_colorCycleTime + dt * 0.15f) % 1f;
            glowCol = glowColorGradient.Evaluate(_colorCycleTime);
        }

        foreach (var mat in _mats)
        {
            if (mat == null) continue;
            mat.SetFloat(PropIntensity, _currentIntensity);
            mat.SetFloat(PropScanSpeed,
                Mathf.Lerp(mat.GetFloat(PropScanSpeed), scanTarget, dt * 4f));
            if (animateChroma) mat.SetFloat(PropChroma, chroma);
            if (cycleGlowColor) mat.SetColor(PropGlowColor, glowCol);
        }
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
            // 通常モードに戻る際はコルーチンもリセット
            _burstTarget = 0f;
            if (_burstRoutine != null) { StopCoroutine(_burstRoutine); _burstRoutine = null; }
        }
    }

    public void TriggerBurst(float duration = -1f)
    {
        if (constantBurst) return; // 一定モード中は手動発火を無視
        float d = duration > 0f ? duration : metronome.BeatInterval;
        StartBurst(d);
    }

    public void SetGlitchEnabled(bool enable)
    {
        idleIntensity = enable ? 0.15f : 0f;
        if (!enable)
        {
            constantBurst = false;
            _burstTarget = 0f;
            if (_burstRoutine != null) { StopCoroutine(_burstRoutine); _burstRoutine = null; }
        }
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

    private static Gradient BuildDefaultGradient()
    {
        var g = new Gradient();
        g.SetKeys(
            new GradientColorKey[]
            {
                new GradientColorKey(new Color(0.5f, 0f,  1f),  0f),
                new GradientColorKey(new Color(0f,  0.8f, 1f),  0.33f),
                new GradientColorKey(new Color(1f,  0f,  0.8f), 0.66f),
                new GradientColorKey(new Color(0.5f, 0f,  1f),  1f),
            },
            new GradientAlphaKey[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) }
        );
        return g;
    }
}