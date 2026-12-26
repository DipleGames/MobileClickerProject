using UnityEngine;

/// <summary>한 보스 구간에서 사용할 원본 전투 데이터와 모션만 함께 불러온다.</summary>
[CreateAssetMenu(menuName = "Config/Stage Monster Group")]
public sealed class StageMonsterGroup : ScriptableObject
{
    [Tooltip("스테이지 순서대로 일반 몬스터 4종과 마지막 지역 보스 1종을 지정합니다.")]
    [SerializeField] private MonsterData[] _monsters = new MonsterData[StageProgression.StagesPerGroup]; // 읽기 전용 원본 편성이다.

    /// <summary>순환 횟수와 무관하게 현재 단계에 배치된 원본을 찾는다.</summary>
    public MonsterData GetTemplate(int stage)
    {
        int slot = (stage - 1) % StageProgression.StagesPerGroup;
        if (_monsters == null || _monsters.Length != StageProgression.StagesPerGroup ||
            _monsters[slot]?.monsterAOC == null)
        {
            throw new System.InvalidOperationException($"{name}의 {slot + 1}번째 몬스터 또는 모션이 누락되었습니다.");
        }
        return _monsters[slot];
    }
}
