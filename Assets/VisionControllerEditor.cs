#if UNITY_EDITOR
using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace VisionSystem.Editor
{
    [CustomEditor(typeof(VisionController))]
    public class VisionControllerEditor : UnityEditor.Editor
    {
        private Type[] _visionTypes;
        private string[] _typeNames;

        private void OnEnable()
        {
            _visionTypes = AppDomain.CurrentDomain.GetAssemblies()
                .SelectMany(a => a.GetTypes())
                .Where(t => t.IsSubclassOf(typeof(VisionComponent)) && !t.IsAbstract)
                .ToArray();

            _typeNames = _visionTypes.Select(t => t.Name).Prepend("None").ToArray();
        }

        public override void OnInspectorGUI()
        {
            serializedObject.Update();

            // _vision 以外のフィールドを手動で描画
            var prop = serializedObject.GetIterator();
            prop.NextVisible(true); // "m_Script" へ移動

            while (prop.NextVisible(false))
            {
                if (prop.name == "_vision") continue; // _vision はスキップ
                EditorGUILayout.PropertyField(prop, true);
            }

            // _vision を SerializeReference として描画
            var visionProp = serializedObject.FindProperty("_vision");

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("判定", EditorStyles.boldLabel);

            var currentType = visionProp.managedReferenceValue?.GetType();
            int currentIndex = currentType == null
                ? 0
                : Array.IndexOf(_visionTypes, currentType) + 1;

            int selected = EditorGUILayout.Popup("Implementation", currentIndex, _typeNames);

            if (selected != currentIndex)
            {
                visionProp.managedReferenceValue = selected == 0
                    ? null
                    : Activator.CreateInstance(_visionTypes[selected - 1]);
            }

            if (visionProp.managedReferenceValue != null)
            {
                EditorGUI.indentLevel++;
                EditorGUILayout.PropertyField(visionProp, GUIContent.none, true);
                EditorGUI.indentLevel--;
            }

            serializedObject.ApplyModifiedProperties();
        }
    }
}
#endif