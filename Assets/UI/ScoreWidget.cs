using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// ステージクリア結果を表示するUIウィジェット。
/// ScoreManager.OnStageClear() から Display() が呼ばれる。
///
/// Inspector でスロットを割り当てること:
///   rankText        … "S" などランク文字
///   star1/2/3       … ★ アイコン (Image)
///   label1/2/3      … 各達成条件のラベル (TextMeshProUGUI)
/// </summary>
public class ScoreWidget : MonoBehaviour
{
    // ---- Inspector ----

    [Header("ランク文字")]
    [SerializeField] private TextMeshProUGUI rankText;

    [Header("★ アイコン (Image × 3)")]
    [SerializeField] private Image star1;
    [SerializeField] private Image star2;
    [SerializeField] private Image star3;

    [Header("達成条件ラベル (TextMeshProUGUI × 3)")]
    [SerializeField] private TextMeshProUGUI label1; // 未発見
    [SerializeField] private TextMeshProUGUI label2; // 全回収
    [SerializeField] private TextMeshProUGUI label3; // 時間内

    [Header("達成色 (金)")]
    [SerializeField] private Color achievedColor = new Color(1f, 0.84f, 0f);

    [Header("未達成色 (黒)")]
    [SerializeField] private Color notAchievedColor = Color.black;

    // ---- 定数 ----

    private static readonly string[] RankLabels = { "C", "B", "A", "S" };

    // ---- 公開API ----

    /// <summary>
    /// 結果を受け取って各UIに反映する。
    /// </summary>
    public void Display(
        ScoreManager.Rank rank,
        bool neverDetected,
        bool allCollected,
        bool withinTimeLimit)
    {
        // ランク文字
        if (rankText != null)
            rankText.text = RankLabels[(int)rank];

        // ★ と ラベルの達成状況に応じた色変更
        //  達成した項目数だけ ★ を金色に、残りは黒に
        int achieved = (neverDetected ? 1 : 0)
                     + (allCollected ? 1 : 0)
                     + (withinTimeLimit ? 1 : 0);

        ApplyStar(star1, achieved >= 1);
        ApplyStar(star2, achieved >= 2);
        ApplyStar(star3, achieved >= 3);

        // ラベルは各条件に対応
        ApplyLabel(label1, "一度も見つかっていない", neverDetected);
        ApplyLabel(label2, "全回収物を回収した", allCollected);
        ApplyLabel(label3, "規定時間内にクリア", withinTimeLimit);
    }

    // ---- 内部処理 ----

    private void ApplyStar(Image star, bool achieved)
    {
        if (star == null) return;
        star.color = achieved ? achievedColor : notAchievedColor;
    }

    private void ApplyLabel(TextMeshProUGUI label, string text, bool achieved)
    {
        if (label == null) return;
        label.text = text;
        label.color = achieved ? achievedColor : notAchievedColor;
    }
}