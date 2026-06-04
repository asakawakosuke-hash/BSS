#if UNITY_EDITOR
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

/// <summary>
/// UIManager の WidgetEntries から UIWidgetID.cs を自動生成する EditorWindow。
/// Tools > UI Widget ID Generator から開く。
/// </summary>
public class UIWidgetIDGenerator : EditorWindow
{
    // 生成先パス（Assets/ からの相対パス）
    private const string OutputPath = "Assets/Scripts/UI/Generated/UIWidgetID.cs";

    [MenuItem("Tools/UI Widget ID Generator")]
    public static void Open()
    {
        GetWindow<UIWidgetIDGenerator>("UI Widget ID Generator");
    }

    private void OnGUI()
    {
        EditorGUILayout.LabelField("UIWidgetID.cs ジェネレータ", EditorStyles.boldLabel);
        EditorGUILayout.Space();
        EditorGUILayout.LabelField($"出力先: {OutputPath}", EditorStyles.miniLabel);
        EditorGUILayout.Space();

        if (GUILayout.Button("生成する", GUILayout.Height(40)))
            Generate();
    }

    private static void Generate()
    {
        // シーン上またはPrefabの UIManager を取得
        var uiManager = FindUIManager();
        if (uiManager == null)
        {
            EditorUtility.DisplayDialog(
                "エラー",
                "UIManager がシーン上に見つかりません。\nシーンに配置してから実行してください。",
                "OK");
            return;
        }

        // SerializedObject 経由で widgetEntries を取得
        var so = new SerializedObject(uiManager);
        var entries = so.FindProperty("widgetEntries");
        if (entries == null || !entries.isArray)
        {
            EditorUtility.DisplayDialog("エラー", "widgetEntries が取得できませんでした。", "OK");
            return;
        }

        // ID 収集
        var ids = new System.Collections.Generic.List<string>();
        for (int i = 0; i < entries.arraySize; i++)
        {
            var idProp = entries.GetArrayElementAtIndex(i).FindPropertyRelative("id");
            if (idProp != null && !string.IsNullOrEmpty(idProp.stringValue))
                ids.Add(idProp.stringValue);
        }

        if (ids.Count == 0)
        {
            EditorUtility.DisplayDialog("警告", "WidgetEntries にIDが登録されていません。", "OK");
            return;
        }

        // ファイル生成
        WriteFile(ids);
        AssetDatabase.Refresh();

        EditorUtility.DisplayDialog(
            "完了",
            $"{ids.Count} 件のIDから UIWidgetID.cs を生成しました。\n{OutputPath}",
            "OK");

        Debug.Log($"[UIWidgetIDGenerator] 生成完了: {OutputPath}");
    }

    private static void WriteFile(System.Collections.Generic.List<string> ids)
    {
        var dir = Path.GetDirectoryName(OutputPath);
        if (!Directory.Exists(dir))
            Directory.CreateDirectory(dir);

        var sb = new StringBuilder();
        sb.AppendLine("// このファイルは UIWidgetIDGenerator によって自動生成されます。");
        sb.AppendLine("// 手動編集はしないでください。");
        sb.AppendLine($"// 生成日時: {System.DateTime.Now:yyyy-MM-dd HH:mm:ss}");
        sb.AppendLine();
        sb.AppendLine("public static class UIWidgetID");
        sb.AppendLine("{");

        foreach (var id in ids)
        {
            // const 名として使えるよう、スペース等を _ に変換
            var constName = SanitizeID(id);
            sb.AppendLine($"    public const string {constName} = \"{id}\";");
        }

        sb.AppendLine("}");

        File.WriteAllText(OutputPath, sb.ToString(), Encoding.UTF8);
    }

    private static string SanitizeID(string id)
    {
        var sb = new StringBuilder();
        foreach (var c in id)
            sb.Append(char.IsLetterOrDigit(c) ? c : '_');

        // 先頭が数字なら _ を付ける
        if (sb.Length > 0 && char.IsDigit(sb[0]))
            sb.Insert(0, '_');

        return sb.ToString();
    }

    private static UIManager FindUIManager()
    {
        // 通常シーン上から検索
        var found = FindFirstObjectByType<UIManager>();
        if (found != null) return found;

        // Prefab編集モード対応
        var stage = UnityEditor.SceneManagement.PrefabStageUtility.GetCurrentPrefabStage();
        if (stage != null)
            return stage.prefabContentsRoot.GetComponentInChildren<UIManager>();

        return null;
    }
}
#endif