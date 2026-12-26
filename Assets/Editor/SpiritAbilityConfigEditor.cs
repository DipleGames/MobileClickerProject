using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>초월 설정에서 직렬화 가능한 발동 조건과 공격 방식을 골라 필요한 필드만 편집한다.</summary>
[CustomEditor(typeof(SpiritAbilityConfig))]
public sealed class SpiritAbilityConfigEditor : Editor
{
    /// <summary>평타 대체 능력에서는 별도의 추가타 설정을 숨긴다.</summary>
    public override void OnInspectorGUI()
    {
        serializedObject.Update();
        DrawPropertiesExcluding(serializedObject, "m_Script", "_trigger", "_action");
        DrawStrategy<ISpiritAbilityTrigger>("_trigger", "발동 조건");
        if (serializedObject.FindProperty("_trigger").managedReferenceValue is not ISpiritBasicModifier)
        {
            DrawStrategy<SpiritAbilityAction>("_action", "공격 방식");
        }
        serializedObject.ApplyModifiedProperties();
    }

    /// <summary>새로 추가한 구현도 별도 목록 등록 없이 선택할 수 있도록 타입 캐시에서 후보를 찾는다.</summary>
    private void DrawStrategy<T>(string path, string label)
    {
        SerializedProperty property = serializedObject.FindProperty(path);
        Type current = property.managedReferenceValue?.GetType();
        EditorGUILayout.Space();
        Rect field = EditorGUI.PrefixLabel(EditorGUILayout.GetControlRect(), new GUIContent(label));
        if (EditorGUI.DropdownButton(field, new GUIContent(current?.Name ?? "선택"), FocusType.Keyboard))
        {
            GenericMenu menu = new();
            foreach (Type type in TypeCache.GetTypesDerivedFrom<T>().OrderBy(item => item.Name))
            {
                if (type.IsAbstract || type.ContainsGenericParameters || !type.IsDefined(typeof(SerializableAttribute), false)
                    || type.GetConstructor(Type.EmptyTypes) == null || typeof(UnityEngine.Object).IsAssignableFrom(type))
                {
                    continue;
                }
                menu.AddItem(new GUIContent(type.Name), type == current, () => SetStrategy(path, type));
            }
            menu.DropDown(field);
        }

        if (current == null)
        {
            EditorGUILayout.HelpBox($"{label}을 선택하세요.", MessageType.Warning);
            return;
        }
        using (new EditorGUI.IndentLevelScope())
        {
            SerializedProperty child = property.Copy();
            SerializedProperty end = property.GetEndProperty();
            bool hasChild = child.NextVisible(true);
            while (hasChild && !SerializedProperty.EqualContents(child, end) && child.depth > property.depth)
            {
                EditorGUILayout.PropertyField(child, true);
                hasChild = child.NextVisible(false);
            }
        }
    }

    /// <summary>다른 전략을 고르면 해당 설정만 새 인스턴스로 바꾸고 인스펙터에서 실행 취소를 지원한다.</summary>
    private void SetStrategy(string path, Type type)
    {
        serializedObject.Update();
        SerializedProperty property = serializedObject.FindProperty(path);
        if (property.managedReferenceValue?.GetType() == type)
        {
            return;
        }
        property.managedReferenceValue = Activator.CreateInstance(type);
        serializedObject.ApplyModifiedProperties();
    }
}
