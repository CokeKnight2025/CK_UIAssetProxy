using UnityEngine;
using UnityEngine.UI;
namespace UnityEditor.UI
{
    static class AssetKeyField
    {
        internal static void Draw<T>(SerializedProperty target) where T : Object
        {
            EditorGUILayout.PropertyField(target);
            EditorGUI.showMixedValue = target.hasMultipleDifferentValues;
            var current = AssetPreviewKey.Load<T>(target.stringValue);
            EditorGUI.BeginChangeCheck();
            var value = EditorGUILayout.ObjectField("Preview", current, typeof(T), false);
            if (EditorGUI.EndChangeCheck())
            {
                string key = value == null ? "" : AssetPreviewKey.Resolve(value);
                if (key != null) target.stringValue = key;
                else Debug.LogWarning("Use a Single Sprite PNG under Assets/Atlas or a texture under Resources.");
            }
            EditorGUI.showMixedValue = false;
            if (!target.hasMultipleDifferentValues && !string.IsNullOrEmpty(target.stringValue) && !current)
                EditorGUILayout.HelpBox("No local preview for this key.", MessageType.Info);
        }
    }
}
