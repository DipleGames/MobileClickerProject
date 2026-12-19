/// <summary>공통 성장 규칙으로 일반 전투 및 계층 보스의 독립적인 전투 데이터를 만든다.</summary>
public class StageDataGenerator
{
    private readonly StageConfig _config; // 지역별 원본 몬스터와 스테이지 성장률이다.

    /// <summary>스테이지 생성에 사용할 설정을 보관한다.</summary>
    public StageDataGenerator(StageConfig config)
    {
        _config = config;
    }

    /// <summary>구간 안의 순서로 일반 몬스터 또는 보스를 선택하고 새 스테이지에 배치한다.</summary>
    public StageData Generate(int stage)
    {
        int regionIndex = ((stage - 1) / 10) % _config.regions.Length;
        int stageInRegion = (stage - 1) % 10;
        bool isBoss = (stageInRegion + 1) % 5 == 0;
        MonsterRegion region = _config.regions[regionIndex];
        int monsterIndex = isBoss ? stageInRegion / 5 : stageInRegion - stageInRegion / 5;
        MonsterData template = isBoss ? region.bossMonsters[monsterIndex] : region.normalMonsters[monsterIndex];

        return new StageData
        {
            stage = stage,
            monsterData = CreateMonster(stage, template, isBoss, isBoss ? _config.bossHpMultiplier : 1d)
        };
    }

    /// <summary>현재 스테이지 성장률에 계층 전용 배율만 적용해 추가 보스를 만든다.</summary>
    public MonsterData CreateLayerBoss(int stage, MonsterData template, double multiplier)
    {
        return CreateMonster(stage, template, true, multiplier);
    }

    /// <summary>원본 설정은 그대로 두고 배율 적용 후 체력을 배정밀도 범위로 제한한다.</summary>
    private MonsterData CreateMonster(int stage, MonsterData template, bool isBoss, double multiplier)
    {
        double hp = StatCalculator.CalculateExponentialValue(template.monsterHP, _config.hpMultiplier, stage);
        return new MonsterData
        {
            monsterAOC = template.monsterAOC,
            monsterID = template.monsterID,
            monsterHP = System.Math.Min(hp * multiplier, double.MaxValue),
            isBoss = isBoss,
            isDie = false
        };
    }
}
