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
    [Header("Monster Scaling")]
    [Min(1)] public double hpMultiplier = 1.03d; // 스테이지가 오를 때마다 적용할 체력 배율이다.
    [Min(1)] public double bossHpMultiplier = 8d; // 보스 스테이지에서 성장 적용 후 곱할 체력 배율이다.

    [Header("Monster Data")]
    public MonsterRegion[] regions; // 10스테이지씩 반복할 몬스터 구간이다.

    [Header("Stage Image Data")]
    public StageRegion[] stageRegions; // 10스테이지씩 반복할 몬스터 구간이다.
}