using UnityEditor;
using UnityEngine;

/// <summary>패턴 종류에 따라 실제 전투에서 읽는 값과 비율의 기준을 보여 준다.</summary>
[CustomEditor(typeof(BossPattern), true)]
public sealed class BossPatternEditor : Editor
{
    /// <summary>시전 시간과 효과음은 공통으로 표시하고 수치는 버프와 디버프에 맞춰 표시한다.</summary>
    public override void OnInspectorGUI()
    {
        serializedObject.Update();
        DrawField(nameof(BossPattern.displayName), "표시 이름");
        DrawField(nameof(BossPattern.windup), "시전 준비 (초)");
        DrawField(nameof(BossPattern.recovery), "자세 복귀 (초)");
        DrawField(nameof(BossPattern.sound), "발동 효과음");
        EditorGUILayout.Space();

        if (target is CounterPattern counter)
        {
            DrawCounter(counter);
        }
        else if (target is DebuffPattern)
        {
            DrawDebuff();
        }
        else
        {
            DrawBuff();
        }
        serializedObject.ApplyModifiedProperties();
    }

    /// <summary>대응에 필요한 수치와 설정 오류만 현재 종류에 맞춰 표시한다.</summary>
    private void DrawCounter(CounterPattern counter)
    {
        var kind = (CounterKind)DrawField(nameof(CounterPattern.kind), "공용 대응").intValue;
        DrawField(nameof(BossPattern.duration), "제한 시간 (초)");
        DrawField(nameof(CounterPattern.resultDuration), "결과 연출 (초)");
        switch (kind)
        {
            case CounterKind.SpiritChain:
                DrawField(nameof(CounterPattern.chainStatus), "구속 상태");
                EditorGUILayout.HelpBox("연결한 상태에서 해제 횟수와 총 구속 시간을 설정합니다. 실패하면 남은 시간만큼 구속됩니다.", MessageType.Info);
                break;
            case CounterKind.RageTheft:
                DrawField(nameof(CounterPattern.flameCount), "불꽃 개수");
                DrawField(nameof(CounterPattern.minimumRage), "필요 분노 비율");
                DrawField(nameof(CounterPattern.flameSheet), "불꽃 시트 (7×4)");
                DrawField(nameof(CounterPattern.tapSound), "터치 효과음");
                break;
            case CounterKind.ManaCharge:
                DrawField(nameof(BossPattern.ratio), "실패 시 최대 체력 회복 비율");
                break;
            case CounterKind.Rift:
                DrawField(nameof(CounterPattern.targetTime), "원 일치 시각 (초)");
                DrawField(nameof(CounterPattern.perfectWindow), "Perfect 오차 (초)");
                DrawField(nameof(CounterPattern.goodWindow), "Good 오차 (초)");
                DrawField(nameof(CounterPattern.perfectDamage), "Perfect 평타 배수");
                DrawField(nameof(CounterPattern.goodDamage), "Good 평타 배수");
                break;
        }
        if (kind != CounterKind.SpiritChain)
        {
            DrawField(nameof(CounterPattern.successSound), "성공 효과음");
        }
        if (!counter.IsConfigured)
        {
            EditorGUILayout.HelpBox("선택 제외 상태입니다. 시간, 구속 상태, 판정 범위를 확인하세요.", MessageType.Warning);
        }
    }

    /// <summary>디버프 설명과 종류별 설정을 편집하고 설명에 넣을 수 있는 수치 표기를 안내한다.</summary>
    private void DrawDebuff()
    {
        var kind = (DebuffKind)DrawField(nameof(DebuffPattern.kind), "공용 디버프").intValue;
        DrawField(nameof(DebuffPattern.icon), "상태 아이콘");
        DrawField(nameof(DebuffPattern.description), "효과 설명");
        DrawField(nameof(BossPattern.duration), "지속 시간 (초)");
        switch (kind)
        {
            case DebuffKind.SpiritChain:
                DrawField(nameof(DebuffPattern.chainHits), "해제 터치 횟수");
                EditorGUILayout.HelpBox("설명에 {횟수}를 넣으면 해제 터치 횟수로 표시됩니다.", MessageType.Info);
                break;
            case DebuffKind.Weakness:
            case DebuffKind.SpiritWeakness:
            case DebuffKind.ManaDisruption:
            case DebuffKind.TimeDistortion:
                DrawField(nameof(BossPattern.ratio), "감소 비율");
                EditorGUILayout.HelpBox("설명에 {비율}을 넣으면 감소 비율이 % 단위로 표시됩니다.", MessageType.Info);
                break;
        }
    }

    /// <summary>보호막과 시간 회귀는 즉시 적용하고 나머지 강화에는 지속 시간을 표시한다.</summary>
    private void DrawBuff()
    {
        var kind = (BuffKind)DrawField(nameof(BuffPattern.kind), "보스 강화").intValue;
        DrawField(nameof(BuffPattern.applyOnCast), "시전 시작에 적용");
        if (kind != BuffKind.Shield && kind != BuffKind.TimeRewind)
        {
            string label = kind == BuffKind.Purify ? "정화 후 면역 (초)" : "지속 시간 (초)";
            DrawField(nameof(BossPattern.duration), label);
        }

        switch (kind)
        {
            case BuffKind.IronSkin:
            case BuffKind.SkillResistance:
                DrawField(nameof(BossPattern.ratio), "피해 감소 비율");
                break;
            case BuffKind.AttackAbsorption:
                DrawField(nameof(BuffPattern.blockCount), "막을 평타 횟수");
                break;
            case BuffKind.Shield:
                DrawField(nameof(BossPattern.ratio), "최대 체력 대비 보호막");
                break;
            case BuffKind.SoulFeast:
                DrawField(nameof(BossPattern.ratio), "최대 체력 대비 회복 한도");
                break;
            case BuffKind.Regeneration:
                DrawField(nameof(BossPattern.ratio), "최대 체력 대비 초당 회복");
                break;
            case BuffKind.TimeRewind:
                DrawField(nameof(BuffPattern.rewindSeconds), "회귀 시점 (초 전)");
                DrawField(nameof(BossPattern.ratio), "최대 체력 대비 회복 한도");
                break;
            case BuffKind.ReverseMana:
                DrawField(nameof(BossPattern.ratio), "스킬당 보호막 비율");
                DrawField(nameof(BuffPattern.shieldLimit), "보호막 상한 비율");
                break;
        }
    }

    /// <summary>직렬화된 속성을 그려 변경 사항을 에디터의 실행 취소 기록에 남긴다.</summary>
    private SerializedProperty DrawField(string fieldName, string label)
    {
        SerializedProperty property = serializedObject.FindProperty(fieldName);
        EditorGUILayout.PropertyField(property, new GUIContent(label));
        return property;
    }
}
