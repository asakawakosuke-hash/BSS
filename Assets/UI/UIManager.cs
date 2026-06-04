using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using static UnityEngine.Rendering.DebugUI;

public class UIManager : MonoBehaviour, IUIProvider
{
    [System.Serializable]
    public struct WidgetEntry
    {
        public string id;
        public GameObject prefab;
    }

    [Header("管理するウィジェット一覧")]
    [SerializeField] private List<WidgetEntry> widgetEntries = new();

    [Header("回収物アイコンの共通Prefab (Imageコンポーネント必須)")]
    [SerializeField] private GameObject iconPrefab;

    [Header("スコア表示ウィジェットID")]
    [SerializeField] private string scoreWidgetID = UIWidgetID.ScoreWidget;

    private readonly Dictionary<string, GameObject> _widgets = new();

    public static UIManager Instance { get; private set; }

    // ---- Unity ライフサイクル ----

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        ValidateWidgetIDs();
        InitializeWidgets();

        // シーンが読み込まれた瞬間に最速で動くイベントを登録
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    // 他のオブジェクトの Awake や Start よりも先に呼ばれる！
    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (TryGetWidget(UIWidgetID.CollectiblePanel, out GameObject panel))
        {
            Transform transform = panel.transform;
            for (int i = 0; i < transform.childCount; ++i)
            {
                Destroy(transform.GetChild(i).gameObject);
            }
        }
    }

    private void Start()
    {   
        if (ScoreManager.Instance != null)
            ScoreManager.Instance.OnCleared += HandleStageClear;
        else
            Debug.LogWarning("[UIManager] ScoreManager が見つかりません。");

        Show(UIWidgetID.CollectiblePanel);
    }

    private void OnDestroy()
    {
        if (ScoreManager.Instance != null)
            ScoreManager.Instance.OnCleared -= HandleStageClear;
    }

    // ---- 初期化 ----

    private void InitializeWidgets()
    {
        foreach (var entry in widgetEntries)
        {
            if (string.IsNullOrEmpty(entry.id) || entry.prefab == null) continue;
            if (_widgets.ContainsKey(entry.id)) continue;

            var instance = Instantiate(entry.prefab, transform);
            instance.SetActive(false);
            _widgets[entry.id] = instance;
        }
    }

    // ---- 差分チェック ----

    private void ValidateWidgetIDs()
    {
        var definedIDs = new HashSet<string>();
        foreach (var field in typeof(UIWidgetID).GetFields(
                     BindingFlags.Public | BindingFlags.Static | BindingFlags.FlattenHierarchy))
        {
            if (field.IsLiteral && !field.IsInitOnly && field.FieldType == typeof(string))
                definedIDs.Add((string)field.GetRawConstantValue());
        }

        var registeredIDs = new HashSet<string>();
        foreach (var entry in widgetEntries)
            if (!string.IsNullOrEmpty(entry.id))
                registeredIDs.Add(entry.id);

        foreach (var id in definedIDs)
            if (!registeredIDs.Contains(id))
                Debug.LogWarning($"[UIManager] UIWidgetID に定義された \"{id}\" が WidgetEntries に未登録です。");

        foreach (var id in registeredIDs)
            if (!definedIDs.Contains(id))
                Debug.LogWarning($"[UIManager] WidgetEntries の \"{id}\" が UIWidgetID に未定義です。再生成してください。");
    }

    // ---- IUIProvider ----

    public void Show(string id)
    {
        if (TryGetWidget(id, out var widget))
            widget.SetActive(true);
    }

    public void Hide(string id)
    {
        if (TryGetWidget(id, out var widget))
            widget.SetActive(false);
    }

    public bool TryGetWidget(string id, out GameObject widget)
    {
        if (_widgets.TryGetValue(id, out widget)) return true;
        Debug.LogWarning($"[UIManager] ID={id} が見つかりません。");
        return false;
    }

    /// <summary>
    /// 共通 iconPrefab を Panel の子に生成し、Sprite を差し替えて Image を返す。
    /// Collectible ごとに Prefab を用意する必要はなく、Sprite だけ渡せばよい。
    /// </summary>
    public Image RegisterIcon(string panelID, Sprite icon)
    {
        if (!TryGetWidget(panelID, out var panel)) return null;

        if (iconPrefab == null)
        {
            Debug.LogWarning("[UIManager] iconPrefab が設定されていません。");
            return null;
        }

        var iconObj = Instantiate(iconPrefab, panel.transform);
        var img = iconObj.GetComponent<Image>();

        if (img == null)
        {
            Debug.LogWarning("[UIManager] iconPrefab に Image コンポーネントがありません。");
            return null;
        }

        img.sprite = icon;
        img.color = Color.black;
        return img;
    }

    // ---- ScoreManager イベントハンドラ ----

    private void HandleStageClear()
    {
        var score = ScoreManager.Instance;

        Show(scoreWidgetID);

        if (TryGetWidget(scoreWidgetID, out var widgetObj))
        {
            widgetObj.GetComponent<ScoreWidget>()
                     ?.Display(score.CurrentRank, score.NeverDetected,
                               score.AllCollected, score.WithinTimeLimit);
        }
    }
}