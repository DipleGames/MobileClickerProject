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
    public float hpMultiplier = 1.15f;
    public float bossHpMultiplier = 10f;

    [Header("Monster Data")]
    public MonsterRegion[] regions; // 10스테이지씩 반복할 몬스터 구간이다.

    [Header("Stage Image Data")]
    public StageRegion[] stageRegions; // 10스테이지씩 반복할 몬스터 구간이다.
}