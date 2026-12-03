using System;
using UnityEngine;

public class StageDataGenerator
{
    private StageConfig _config;

    /// <summary>
    /// 스테이지 생성에 사용할 설정을 보관한다.
    /// </summary>
    public StageDataGenerator(StageConfig config)
    {
        this._config = config;
    }

    /// <summary>
    /// 스테이지 번호에 맞는 몬스터와 보상 데이터를 생성한다.
    /// </summary>
    public StageData Generate(int stage)
    {
        int regionIndex = ((stage - 1) / 10) % _config.regions.Length;
        int stageInRegion = (stage - 1) % 10;
        bool isbossStage = (stageInRegion + 1) % 5 == 0;
        MonsterRegion region = _config.regions[regionIndex];
        int monsterIndex = isbossStage ? stageInRegion / 5 : stageInRegion - stageInRegion / 5;
        MonsterData baseMonster = isbossStage ? region.bossMonsters[monsterIndex] : region.normalMonsters[monsterIndex];

        double hp = baseMonster.monsterHP * Math.Pow(_config.hpMultiplier, stage - 1);

        if (isbossStage)
        {
            hp *= _config.bossHpMultiplier;
        }

        // 새로운 몬스터 데이터 생성
        MonsterData monsterData = new MonsterData
        {
            monsterAOC = baseMonster.monsterAOC,
            monsterID = baseMonster.monsterID,
            monsterHP = (float)hp,
            isBoss = isbossStage,
            isDie = false
        };

        return new StageData
        {
            stage = stage,
            monsterData = monsterData
        };
    }
}