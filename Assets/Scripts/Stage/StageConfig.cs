using UnityEngine;

[System.Serializable]
public class MonsterRegion
{
    public MonsterData[] normalMonsters; // 구간의 일반 몬스터 8종이다.
    public MonsterData[] bossMonsters; // 구간의 보스 몬스터 2종이다.
}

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
    [Min(1)] public double hpMultiplier = 1.2d; // 1계층 안에서 매 스테이지 적용하는 성장 배율
    [Min(1)] public double bossHpMultiplier = 4d; // 1계층의 지역 보스에게만 적용하는 배율

    [Header("2계층부터 적용할 체력")]
    [Tooltip("계층을 돌파할 때 직전 스테이지의 기본 체력에 곱합니다. 보스 전용 배율은 이어지지 않습니다.")]
    [Min(1)] public double layerTransitionMultiplier = 10d; // 계층 돌파 직후 한 번 적용하는 기본 체력 배율
    [Tooltip("새 계층의 두 번째 스테이지부터 적용합니다. 1.2를 입력하면 스테이지마다 체력이 20% 증가합니다.")]
    [Min(1)] public double laterStageHpMultiplier = 1.2d; // 같은 계층 안의 스테이지 성장 배율
    [Tooltip("지역 보스에게만 적용합니다. 계층 보스는 보스 카탈로그의 배율을 사용합니다.")]
    [Min(1)] public double laterRegionBossMultiplier = 4d; // 2계층부터 지역 보스에게만 적용하는 배율

    [Header("Monster Data")]
    public MonsterRegion[] regions; // 10스테이지씩 반복할 몬스터 구간이다.

    [Header("계층의 입구")]
    [Min(1)] public int trainingMonsterId = 502; // 샌드백으로 사용할 기존 지역 보스의 ID

    [Header("Stage Image Data")]
    public StageRegion[] stageRegions; // 10스테이지씩 반복할 몬스터 구간이다.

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
