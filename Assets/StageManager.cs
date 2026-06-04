using UnityEngine;
using UnityEngine.SceneManagement;
using VisionSystem;

/// <summary>
/// ステージ開始時に各オブジェクトへ依存を注入する。
/// ScoreManager / UIManager / VisionController を知っているのはここだけ。
/// </summary>
public class StageManager : MonoBehaviour
{
    private void Start()
    {
        var score = ScoreManager.Instance;
        var ui = UIManager.Instance;

        // 回収物に注入
        var collectibles = FindObjectsByType<Collectible>(FindObjectsSortMode.None);
        score.StartStage(collectibles.Length);
        foreach (var c in collectibles)
            c.Initialize(score, ui);

        // ゴールに注入
        foreach (var g in FindObjectsByType<Goal>(FindObjectsSortMode.None))
            g.Initialize(score);

        // 視界コントローラー全件購読
        foreach (var v in FindObjectsByType<VisionController>(FindObjectsSortMode.None))
            v.OnPlayerDetected += HandlePlayerDetected;
    }

    private void HandlePlayerDetected(VisionComponent source)
    {
        ScoreManager.Instance?.NotifyPlayerDetected();
        LoadScene(SceneManager.GetActiveScene().name, preserveScore: true);
    }

    /// <summary>
    /// シーンを読み込む。
    /// preserveScore = true  → ScoreManager の判定状態を持ち越す（発見されたまま再挑戦など）
    /// preserveScore = false → リセットして読み込む（セレクト画面経由での再挑戦など）
    /// デフォルトは false。
    /// </summary>
    public static void LoadScene(string sceneName, bool preserveScore = false)
    {
        if (preserveScore)
            ScoreManager.Instance?.PreserveState();
        else
            ScoreManager.Instance?.ResetState();

        SceneManager.LoadScene(sceneName);
    }
}