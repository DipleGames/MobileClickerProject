using UnityEditor;
using UnityEngine;

/// <summary>선택한 행동이 실제로 판정하는 필터만 표시한다.</summary>
[CustomEditor(typeof(ArtifactConfig))]
public sealed class ArtifactConfigEditor : Editor
{
    /// <summary>조건별 필터와 보유 효과를 그리고 등급 기준을 벗어난 설정을 알린다.</summary>
    public override void OnInspectorGUI()
    {
        serializedObject.Update();
        DrawPropertiesExcluding(serializedObject, "m_Script", "condition", "effects");
        EditorGUILayout.Space();
        EditorGUILayout.LabelField("획득 조건", EditorStyles.boldLabel);
        SerializedProperty condition = serializedObject.FindProperty("condition");
        SerializedProperty type = condition.FindPropertyRelative("conditionType");
        EditorGUILayout.PropertyField(type, new GUIContent("행동"));
        var kind = (ArtifactConditionType)type.intValue;
        if (kind == ArtifactConditionType.AttackHit)
        {
            DrawField(condition, "source", "공격 출처");
            DrawField(condition, "criticalOnly", "치명타만");
        }
        if (kind == ArtifactConditionType.SkillCast)
        {
            DrawField(condition, "skill", "사용 스킬");
            DrawField(condition, "maxHealth", "적 체력 상한 (%)");
            if (condition.FindPropertyRelative("skill").objectReferenceValue == null)
            {
                EditorGUILayout.HelpBox("시전 조건에는 스킬 설정이 필요합니다.", MessageType.Warning);
            }
        }
        if (kind is ArtifactConditionType.AttackHit or ArtifactConditionType.SkillCast)
        {
            DrawField(condition, "target", "대상");
            DrawField(condition, "curses", "필수 저주 (모두)");
            DrawField(condition, "minGrade", "최소 각성 단계");
        }
        if (kind is ArtifactConditionType.RageTap or ArtifactConditionType.AttackHit or ArtifactConditionType.SkillCast)
        {
            DrawField(condition, "minRage", "최소 분노 (%)");
        }
        if (kind == ArtifactConditionType.CurseCombination)
        {
            DrawField(condition, "curseCount", "동시 저주 종류 수");
        }
        DrawField(condition, "requiredValue", "목표 횟수 또는 단계");
        EditorGUILayout.PropertyField(serializedObject.FindProperty("effects"), new GUIContent("보유 효과"), true);
        serializedObject.ApplyModifiedProperties();
        var config = (ArtifactConfig)target;
        if (config.effects == null)
        {
            return;
        }
        foreach (ArtifactEffect effect in config.effects)
        {
            if (effect == null)
            {
                continue;
            }
            bool recommended = ArtifactRecommendations.IsRecommended(config.rarity, effect, out string range);
            string message = $"{ArtifactText.GetEffectName(effect.effectType)}  ·  {config.rarity} 권장 {range}";
            EditorGUILayout.HelpBox(message, recommended ? MessageType.Info : MessageType.Warning);
        }
    }

    /// <summary>직렬화된 조건 필드에 한글 이름을 붙인다.</summary>
    private static void DrawField(SerializedProperty condition, string field, string label)
    {
        EditorGUILayout.PropertyField(condition.FindPropertyRelative(field), new GUIContent(label));
    }
}

/// <summary>치명타 확률은 %p, 나머지 효과는 백분율로 편집한다.</summary>
[CustomPropertyDrawer(typeof(ArtifactEffect))]
public sealed class ArtifactEffectDrawer : PropertyDrawer
{
    /// <summary>효과 종류와 수치를 각 한 줄씩 배치한다.</summary>
    public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
    {
        return EditorGUIUtility.singleLineHeight * 2 + EditorGUIUtility.standardVerticalSpacing;
    }

    /// <summary>사용자가 수정한 경우에만 표시값을 내부 저장 단위로 환산한다.</summary>
    public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
    {
        EditorGUI.BeginProperty(position, label, property);
        position.height = EditorGUIUtility.singleLineHeight;
        SerializedProperty type = property.FindPropertyRelative("effectType");
        EditorGUI.PropertyField(position, type, new GUIContent("효과"));
        position.y += position.height + EditorGUIUtility.standardVerticalSpacing;
        var kind = (ArtifactEffectType)type.intValue;
        string unit = kind == ArtifactEffectType.CriticalChance ? "%p" : "%";
        SerializedProperty value = property.FindPropertyRelative("value");
        EditorGUI.BeginChangeCheck();
        string direction = kind == ArtifactEffectType.SkillCooldown ? "감소량" : "증가량";
        double displayed = EditorGUI.DoubleField(position, $"{direction} ({unit})", value.doubleValue * 100d);
        if (EditorGUI.EndChangeCheck())
        {
            value.doubleValue = displayed / 100d;
        }
        EditorGUI.EndProperty();
    }
}
