using UnityEngine;
using UnityEngine.UI;

public class Collectible : MonoBehaviour, IHittable
{
    [SerializeField] private int ownerID;
    [SerializeField] private Sprite icon;

    private const string panelID = UIWidgetID.CollectiblePanel;

    private IScoreReceiver _scoreReceiver;
    private Image _iconImage;   // RegisterIcon から受け取った Image を保持

    public void Initialize(IScoreReceiver scoreReceiver, IUIProvider uiProvider)
    {
        _scoreReceiver = scoreReceiver;
        _iconImage = uiProvider.RegisterIcon(panelID, icon);
    }

    // ---- IHittable ----

    public int OwnerID => ownerID;

    public void Hit(int hitObjectID) => Collect();

    // ---- Unity ライフサイクル ----

    private void Start() => SnapToTilemap();

    // ---- 内部処理 ----

    private void Collect()
    {
        if (!gameObject.activeSelf) return;

        _scoreReceiver?.NotifyCollectibleCollected();

        // Image を直接操作、UIManager も panelID も知らなくていい
        if (_iconImage != null)
            _iconImage.color = Color.white;

        gameObject.SetActive(false);
    }

    private void SnapToTilemap()
    {
        var provider = FindFirstObjectByType<TilemapController>() as ITilemapProvider;
        if (provider == null) return;

        var cell = provider.WorldToCell(transform.position);
        if (!provider.IsWalkable(cell))
        {
            Debug.LogError($"[Collectible] ID={ownerID}: セル {cell} は壁です。");
            return;
        }

        var center = provider.GetCellCenterWorld(cell);
        transform.position = new Vector3(center.x, center.y, transform.position.z);
    }
}