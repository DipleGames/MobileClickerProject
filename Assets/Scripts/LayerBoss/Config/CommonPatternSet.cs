using UnityEngine;

/// <summary>보스와 관계없이 사용하는 디버프 목록과 기본 주기를 설정한다.</summary>
[CreateAssetMenu(menuName = "LayerBoss/Common Pattern Set")]
public sealed class CommonPatternSet : ScriptableObject
{
    [Min(0f)] public float firstImpact = 3f; // 전투가 시작된 뒤 첫 디버프가 적중할 시각
    [Min(0.1f)] public float interval = 5f; // 공통 패턴 적중 사이의 기본 간격
    public DebuffPattern[] patterns; // 무작위로 선택할 디버프
}
