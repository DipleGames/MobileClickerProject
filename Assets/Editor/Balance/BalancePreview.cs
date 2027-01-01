using System;
using System.Collections.Generic;
using System.Linq;
using BreakInfinity;
using UnityEditor;
using UnityEngine;

/// <summary>편집용 복사본 또는 원본을 같은 게임 계산기에 전달한다.</summary>
internal sealed class BalancePreview
{
    private readonly BalanceRow _stage; // 층별 성장 설정이다.
    private readonly BalanceRow _bosses; // 계층 보스의 기본값과 등급 설정이다.
    private readonly Dictionary<int, double> _health = new(); // 미리보기에 사용한 층의 편성 기본 체력이다.

    /// <summary>서로 다른 에셋이 함께 필요한 보스 체력 계산을 준비한다.</summary>
    public BalancePreview(BalanceBook book)
    {
        _stage = book.Rows.First(r => r.Source is StageConfig);
        _bosses = book.Rows.First(r => r.Source is LayerBossCatalog);
    }

    /// <summary>상한에 도달한 다음 강화 비용과 아직 배정되지 않은 보스는 빈 값으로 반환한다.</summary>
    public BigDouble? Calculate(BalanceRow row, int level, bool draft, bool alternate)
    {
        var asset = draft ? row.Draft : row.Source;
        if (row.Page == BalancePage.Monsters)
        {
            return CalculateHealth(level, draft, alternate);
        }
        if (row.Page == BalancePage.Gold)
        {
            var scaling = ((DropConfig)asset).GetGoldScaling();
            return scaling.ApplyTrainingMultiplier(scaling.CalculateGold(level), alternate);
        }
        if (asset is UpgradeableConfig stat)
        {
            if (alternate)
            {
                if (stat.MaxLevel > 0 && level >= stat.MaxLevel)
                {
                    return null;
                }
                return CostCalculator.CalculateExponentialCost(stat.BaseUpgradeCost, stat.UpgradeCostMultiplier, level);
            }
            return stat.CalculateLevelValue(stat.MaxLevel > 0 ? Math.Min(stat.MaxLevel, level) : level);
        }
        if (asset is SkillConfig skill)
        {
            var settings = skill.upgradeSettings;
            if (alternate)
            {
                return settings.TryGetUpgradeCost(level, out var cost) ? cost : null;
            }
            return skill.CalculateDamageMultiplier(settings.maxLevel > 0 ? Math.Min(settings.maxLevel, level) : level);
        }
        if (asset is RefinementConfig refinement)
        {
            return alternate ? refinement.GetMaxRageMultiplier(level) : refinement.CalculateAttackMultiplier(level);
        }
        if (asset is SpiritAwakeningEffectConfig effect)
        {
            return effect.GetAttackMultiplier(level);
        }
        if (asset is SpiritGrowthConfig growth)
        {
            return growth.GetThreshold(level - 1);
        }
        return null;
    }

    /// <summary>지역 보스와 계층 보스는 같은 층에서 별도 전투로 생성된다.</summary>
    private BigDouble? CalculateHealth(int stage, bool draft, bool layerBoss)
    {
        var config = (StageConfig)(draft ? _stage.Draft : _stage.Source);
        var scaling = config.GetHealthScaling();
        if (layerBoss)
        {
            var catalog = (LayerBossCatalog)(draft ? _bosses.Draft : _bosses.Source);
            if (!catalog.TryGetChallenge(stage, out var challenge))
            {
                return null;
            }
            return scaling.CalculateHealth(stage, challenge.Boss.monster.monsterHP, challenge.HealthMultiplier);
        }

        if (!_health.TryGetValue(stage, out double health))
        {
            string path = AssetDatabase.GUIDToAssetPath(config.GetMonsterGroupKey(stage));
            var group = AssetDatabase.LoadAssetAtPath<StageMonsterGroup>(path);
            if (!group)
            {
                return null;
            }
            int start = StageProgression.GetGroupStart(stage);
            using var serialized = new SerializedObject(group);
            var monsters = serialized.FindProperty("_monsters");
            for (int i = 0; i < monsters.arraySize; i++)
            {
                _health[start + i] = monsters.GetArrayElementAtIndex(i).FindPropertyRelative("monsterHP").doubleValue;
            }
            health = _health[stage];
        }
        bool regionBoss = stage % StageProgression.StagesPerGroup == 0;
        return scaling.CalculateHealth(stage, health, regionBoss ? scaling.GetRegionBossFactor(stage) : 1d);
    }
}
