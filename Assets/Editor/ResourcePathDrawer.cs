using UnityEditor;
using UnityEngine;

/// <summary>에셋을 직접 끌어 등록하되 씬이 로딩할 때는 경로만 남긴다.</summary>
[CustomPropertyDrawer(typeof(ResourcePathAttribute))]
public sealed class ResourcePathDrawer : PropertyDrawer
{
    /// <summary>Resources 내부의 지정 형식만 허용하고 확장자를 뺀 상대 경로를 저장한다.</summary>
    public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
    {
        var type = ((ResourcePathAttribute)attribute).AssetType;
        string key = property.stringValue;
        Object current = string.IsNullOrEmpty(key) ? null : Resources.Load(key, type);
        EditorGUI.BeginProperty(position, label, property);
        if (current == null && !string.IsNullOrEmpty(key))
        {
            label = new GUIContent($"누락된 경로 {key}", key);
        }
        EditorGUI.BeginChangeCheck();
        Object selected = EditorGUI.ObjectField(position, label, current, type, false);
        if (EditorGUI.EndChangeCheck())
        {
            string path = AssetDatabase.GetAssetPath(selected);
            const string folder = "/Resources/";
            int start = path.LastIndexOf(folder, System.StringComparison.Ordinal);
            if (selected == null)
            {
                property.stringValue = string.Empty;
            }
            else if (start < 0 || !AssetDatabase.IsMainAsset(selected))
            {
                Debug.LogWarning("Resources 폴더 안의 원본 설정 에셋을 선택해 주세요.", selected);
            }
            else
            {
                property.stringValue = path.Substring(start + folder.Length, path.LastIndexOf('.') - start - folder.Length);
            }
        }
        EditorGUI.EndProperty();
    }
}
