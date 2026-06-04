// Editor/MovementComponentDrawer.cs
using UnityEditor;
using UnityEngine;
using System;
using System.Linq;

[CustomPropertyDrawer(typeof(MovementComponent))]
public class MovementComponentDrawer : PropertyDrawer
{
    // MovementComponent の全派生クラスを取得
    private static Type[] GetDerivedTypes()
    {
        return AppDomain.CurrentDomain.GetAssemblies()
            .SelectMany(a => a.GetTypes())
            .Where(t => t.IsSubclassOf(typeof(MovementComponent)) && !t.IsAbstract)
            .ToArray();
    }

    public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
    {
        var types = GetDerivedTypes();
        var typeNames = types.Select(t => t.Name).Prepend("None").ToArray();

        // 現在の型インデックスを取得
        var currentType = property.managedReferenceValue?.GetType();
        int currentIndex = currentType != null
            ? Array.IndexOf(types, currentType) + 1
            : 0;

        EditorGUI.BeginProperty(position, label, property);

        // ドロップダウンの描画エリア
        var dropdownRect = new Rect(position.x, position.y, position.width, EditorGUIUtility.singleLineHeight);
        int selectedIndex = EditorGUI.Popup(dropdownRect, label.text, currentIndex, typeNames);

        // 型が変わったらインスタンスを差し替え
        if (selectedIndex != currentIndex)
        {
            property.managedReferenceValue = selectedIndex == 0
                ? null
                : Activator.CreateInstance(types[selectedIndex - 1]);
        }

        // 子フィールドを描画
        if (property.managedReferenceValue != null)
        {
            EditorGUI.indentLevel++;
            var childRect = new Rect(position.x, position.y + EditorGUIUtility.singleLineHeight + 2,
                                     position.width, position.height);
            DrawChildren(childRect, property);
            EditorGUI.indentLevel--;
        }

        EditorGUI.EndProperty();
    }

    private void DrawChildren(Rect rect, SerializedProperty property)
    {
        var child = property.Copy();
        var end = property.GetEndProperty();
        float y = rect.y;

        if (child.NextVisible(true))
        {
            while (!SerializedProperty.EqualContents(child, end))
            {
                float height = EditorGUI.GetPropertyHeight(child, true);
                EditorGUI.PropertyField(new Rect(rect.x, y, rect.width, height), child, true);
                y += height + 2;
                if (!child.NextVisible(false)) break;
            }
        }
    }

    public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
    {
        float height = EditorGUIUtility.singleLineHeight;
        if (property.managedReferenceValue != null)
        {
            var child = property.Copy();
            var end = property.GetEndProperty();
            if (child.NextVisible(true))
            {
                while (!SerializedProperty.EqualContents(child, end))
                {
                    height += EditorGUI.GetPropertyHeight(child, true) + 2;
                    if (!child.NextVisible(false)) break;
                }
            }
        }
        return height;
    }
}