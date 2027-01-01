using BreakInfinity;

/// <summary>공통 성장 규칙으로 일반 전투 및 계층 보스의 독립적인 전투 데이터를 만든다.</summary>
public class StageDataGenerator
{
    private readonly StageConfig _config; // 지역 편성과 스테이지 성장률이다.
    private readonly StageAssetCache _assets; // 이번 전투에서 사용하는 원본 몬스터를 제공한다.

    /// <summary>스테이지 생성 규칙과 현재 씬의 몬스터 편성을 연결한다.</summary>
    public StageDataGenerator(StageConfig config, StageAssetCache assets)
    {
        _config = config;
        _assets = assets;
    }

    /// <summary>지역 편성에 스테이지 체력을 적용하고 지역 보스에게만 방어력을 지정한다.</summary>
    public MonsterData CreateStageMonster(int stage)
    {
        bool isBoss = stage % StageProgression.StagesPerGroup == 0;
        MonsterData template = _assets.GetTemplate(stage);
        StageHealthScaling scaling = _config.GetHealthScaling();
        double factor = isBoss ? scaling.GetRegionBossFactor(stage) : 1d;
        BigDouble health = scaling.CalculateHealth(stage, template.monsterHP, factor);

        return CreateMonster(template, isBoss, health, isBoss ? _config.regionBossDefensePercent : 0);
    }

    /// <summary>훈련용으로 지정한 지역 보스의 모습과 기본 체력만 복사한다.</summary>
    public MonsterData CreateTrainingDummy()
    {
        int stage = _config.trainingStage;
        if (stage < 1 || stage % StageProgression.StagesPerGroup != 0)
        {
            return null;
        }
        MonsterData boss = _assets.GetTemplate(stage);
        return CreateMonster(boss, false, System.Math.Max(1d, boss.monsterHP));
    }

    /// <summary>계층 보스의 체력 배율과 방어력은 이번 도전에 배정된 카탈로그 설정을 사용한다.</summary>
    public MonsterData CreateLayerBoss(in LayerBossChallenge challenge)
    {
        MonsterData template = challenge.Boss.monster;
        BigDouble health = _config.GetHealthScaling().CalculateHealth(
            challenge.Stage, template.monsterHP, challenge.HealthMultiplier);
        return CreateMonster(template, true, health, challenge.DefensePercent);
    }

    /// <summary>원본 설정을 보존하고 이번 전투의 최대 체력과 방어력을 별도로 지정한다.</summary>
    private static MonsterData CreateMonster(MonsterData template, bool isBoss, BigDouble health, int defensePercent = 0)
    {
        return new MonsterData
        {
            monsterAOC = template.monsterAOC,
            monsterID = template.monsterID,
            monsterHP = template.monsterHP,
            MaxHealth = health,
            DefensePercent = defensePercent,
            isBoss = isBoss,
            isDie = false
        };
    }
}
