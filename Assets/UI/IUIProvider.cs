using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// UIウィジェットへのアクセス口。
/// Collectible 等が UIManager を直接知らずに済むよう抽象化する。
/// </summary>
public interface IUIProvider
{
    void Show(string id);
    void Hide(string id);
    bool TryGetWidget(string id, out GameObject widget);

    /// <summary>
    /// 指定PanelIDの子にアイコンを追加し、Spriteを差し替えて返す。
    /// </summary>
    Image RegisterIcon(string panelID, Sprite icon);
}
