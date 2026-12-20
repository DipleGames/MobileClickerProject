/// <summary>공통 성장 규칙으로 일반 전투 및 계층 보스의 독립적인 전투 데이터를 만든다.</summary>
public class StageDataGenerator
{
    private readonly StageConfig _config; // 지역별 원본 몬스터와 스테이지 성장률이다.

    /// <summary>스테이지 생성에 사용할 설정을 보관한다.</summary>
    public StageDataGenerator(StageConfig config)
    {
        _config = config;
    }

    /// <summary>구간 편성에서 전투 대상을 고르고 지역 보스일 때만 해당 계층의 지역 보스 배율을 적용한다.</summary>
    public StageData Generate(int stage)
    {
        int regionIndex = ((stage - 1) / 10) % _config.regions.Length;
        int stageInRegion = (stage - 1) % 10;
        bool isBoss = (stageInRegion + 1) % 5 == 0;
        MonsterRegion region = _config.regions[regionIndex];
        int monsterIndex = isBoss ? stageInRegion / 5 : stageInRegion - stageInRegion / 5;
        MonsterData template = isBoss ? region.bossMonsters[monsterIndex] : region.normalMonsters[monsterIndex];
        StageHealthScaling scaling = _config.GetHealthScaling();
        double factor = isBoss ? scaling.GetRegionBossFactor(stage) : 1d;
        double health = scaling.CalculateHealth(stage, template.monsterHP, factor);

        return new StageData
        {
            stage = stage,
            monsterData = CreateMonster(template, isBoss, health)
        };
    }

    /// <summary>지역 보스의 모습과 기본 체력만 복사해 소환마다 별개의 훈련 대상을 만든다.</summary>
    public MonsterData CreateTrainingDummy()
    {
        foreach (MonsterRegion region in _config.regions)
        {
            if (region?.bossMonsters == null)
            {
                continue;
            }

            foreach (MonsterData boss in region.bossMonsters)
            {
                if (boss == null || boss.monsterID != _config.trainingMonsterId || boss.monsterAOC == null)
                {
                    continue;
                }

                return new MonsterData
                {
                    monsterID = boss.monsterID,
                    monsterAOC = boss.monsterAOC,
                    monsterHP = System.Math.Max(1d, boss.monsterHP)
                };
            }
        }
        return null;
    }

    /// <summary>계층 보스는 현재 스테이지의 기본 체력에 카탈로그의 보스·등급 배율만 곱한다.</summary>
    public MonsterData CreateLayerBoss(int stage, MonsterData template, double multiplier)
    {
        double health = _config.GetHealthScaling().CalculateHealth(stage, template.monsterHP, multiplier);
        return CreateMonster(template, true, health);
    }

    /// <summary>원본 설정을 보존하고 계산된 체력으로 이번 전투의 몬스터를 만든다.</summary>
    private static MonsterData CreateMonster(MonsterData template, bool isBoss, double health)
    {
        return new MonsterData
        {
            monsterAOC = template.monsterAOC,
            monsterID = template.monsterID,
            monsterHP = health,
            isBoss = isBoss,
            isDie = false
        };
    }
}
