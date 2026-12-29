using UnityEngine;
using UnityEngine.AddressableAssets;

[System.Serializable]
public class StageRegion
{
    public Sprite background;
    public Sprite ground;
}


[CreateAssetMenu(fileName = "StageConfig", menuName = "Config/StageConfig")]
public class StageConfig : ScriptableObject
{
    [Header("1계층 체력")]
    [Min(1)] public double hpMultiplier = 1.21d; // 1계층 안에서 매 스테이지 적용하는 성장 배율
    [Min(1)] public double bossHpMultiplier = 4d; // 1계층의 지역 보스에게만 적용하는 배율

    [Header("2계층부터 적용할 체력")]
    [Tooltip("계층을 돌파할 때 직전 스테이지의 기본 체력에 곱합니다. 보스 전용 배율은 이어지지 않습니다.")]
    [Min(1)] public double layerTransitionMultiplier = 10d; // 계층 돌파 직후 한 번 적용하는 기본 체력 배율
    [Tooltip("새 계층의 두 번째 스테이지부터 적용합니다. 1.21을 입력하면 스테이지마다 체력이 21% 증가합니다.")]
    [Min(1)] public double laterStageHpMultiplier = 1.21d; // 같은 계층 안의 스테이지 성장 배율
    [Tooltip("지역 보스에게만 적용합니다. 계층 보스는 보스 카탈로그의 배율을 사용합니다.")]
    [Min(1)] public double laterRegionBossMultiplier = 4d; // 2계층부터 지역 보스에게만 적용하는 배율

    [Header("지역 보스 방어력")]
    [Tooltip("지역 보스가 받는 용사 평타와 평타 치명타 피해를 줄입니다. 단위는 %입니다.")]
    [Range(0, 100)] public int regionBossDefensePercent = 10; // 모든 계층의 지역 보스에 적용할 방어력이다.

    [Header("Monster Data")]
    [Tooltip("StageMonsters 로컬 그룹에 등록한 편성을 전투 순서로 지정합니다. 한 항목은 일반 4종과 보스 1종입니다.")]
    [SerializeField] private AssetReferenceT<StageMonsterGroup>[] _monsterGroups; // 모션을 직접 참조하지 않고 편성 GUID 순서만 보관한다.

    [Header("계층의 입구")]
    [Min(1)] public int trainingStage = 50; // 샌드백으로 복사할 지역 보스의 원본 편성 위치다.

    [Header("Stage Image Data")]
    public StageRegion[] stageRegions; // 10스테이지씩 반복할 몬스터 구간이다.

    /// <summary>진행 단계에 대응하는 다섯 칸 편성의 Addressables 키를 순환해 조회한다.</summary>
    public string GetMonsterGroupKey(int stage)
    {
        if (stage < 1 || _monsterGroups == null || _monsterGroups.Length == 0)
        {
            throw new System.InvalidOperationException($"스테이지 {stage}의 몬스터 편성을 찾을 수 없습니다.");
        }

        int index = (stage - 1) / StageProgression.StagesPerGroup % _monsterGroups.Length;
        string key = _monsterGroups[index]?.AssetGUID;
        if (string.IsNullOrEmpty(key))
        {
            throw new System.InvalidOperationException($"스테이지 편성 {index + 1}번의 주소가 비어 있습니다.");
        }
        return key;
    }

    /// <summary>현재 에셋의 계층별 성장 배율과 지역 보스 배율을 모아 반환한다.</summary>
    public StageHealthScaling GetHealthScaling()
    {
        return new StageHealthScaling
        {
            FirstLayerGrowth = hpMultiplier,
            FirstRegionBossFactor = bossHpMultiplier,
            LayerTransition = layerTransitionMultiplier,
            LaterLayerGrowth = laterStageHpMultiplier,
            LaterRegionBossFactor = laterRegionBossMultiplier
        };
    }
}
