using UnityEngine;

/// <summary>보스와 관계없이 사용하는 일반·대응 목록과 기본 주기를 설정한다.</summary>
[CreateAssetMenu(menuName = "LayerBoss/Common Pattern Set")]
public sealed class CommonPatternSet : ScriptableObject
{
    [Min(0f)] public float firstImpact = 3f; // 전투가 시작된 뒤 첫 공용 패턴이 적중할 시각
    [Min(0.1f)] public float interval = 5f; // 공통 패턴 적중 사이의 기본 간격
    [Header("일반 공용 패턴")]
    public DebuffPattern[] patterns; // 적중 시 바로 적용할 일반 디버프
    [Header("대응 공용 패턴")]
    public CounterPattern[] counters; // 성공·실패 판정이 필요한 패턴
}
