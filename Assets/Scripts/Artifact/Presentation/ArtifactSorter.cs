using System.Collections.Generic;

internal enum ArtifactSortOrder
{
    Catalog,
    RarityDescending,
    RarityAscending,
    Effect
}

/// <summary>펼친 도감의 표시 목록만 정렬하고 같은 값은 도감 번호로 구분한다.</summary>
internal static class ArtifactSorter
{
    /// <summary>미획득 탭에서 비활성화할 등급 기준인지 확인한다.</summary>
    internal static bool UsesRarity(ArtifactSortOrder order)
    {
        return order is ArtifactSortOrder.RarityDescending or ArtifactSortOrder.RarityAscending;
    }

    /// <summary>필터가 원본 순서로 채운 목록에 선택한 기준을 적용한다.</summary>
    internal static void Sort(List<ArtifactSlot> slots, ArtifactSortOrder order)
    {
        switch (order)
        {
            case ArtifactSortOrder.RarityDescending:
                slots.Sort((left, right) => CompareRarity(left, right, true));
                break;
            case ArtifactSortOrder.RarityAscending:
                slots.Sort((left, right) => CompareRarity(left, right, false));
                break;
            case ArtifactSortOrder.Effect:
                slots.Sort(CompareEffect);
                break;
        }
    }

    /// <summary>양쪽 모두 획득한 경우에만 등급을 읽고 미획득 유물은 항상 맨 뒤에 번호순으로 둔다.</summary>
    private static int CompareRarity(ArtifactSlot left, ArtifactSlot right, bool descending)
    {
        ArtifactRuntime a = left.ArtifactRuntime;
        ArtifactRuntime b = right.ArtifactRuntime;
        if (a.IsUnlocked != b.IsUnlocked)
        {
            return a.IsUnlocked ? -1 : 1;
        }
        if (a.IsUnlocked && a.Config.rarity != b.Config.rarity)
        {
            int difference = (int)a.Config.rarity - (int)b.Config.rarity;
            return descending ? -difference : difference;
        }
        return left.CatalogNumber.CompareTo(right.CatalogNumber);
    }

    /// <summary>처음 표시하는 능력치가 같은 유물끼리 묶고 도감 번호를 유지한다.</summary>
    private static int CompareEffect(ArtifactSlot left, ArtifactSlot right)
    {
        int result = GetEffectOrder(left).CompareTo(GetEffectOrder(right));
        return result != 0 ? result : left.CatalogNumber.CompareTo(right.CatalogNumber);
    }

    /// <summary>보유 효과 화면의 전투·스킬·성장 순서를 따르고 효과가 없는 설정은 뒤로 보낸다.</summary>
    private static int GetEffectOrder(ArtifactSlot slot)
    {
        List<ArtifactEffect> effects = slot.ArtifactRuntime.Config.effects;
        if (effects != null)
        {
            foreach (ArtifactEffect effect in effects)
            {
                if (effect == null)
                {
                    continue;
                }
                return effect.effectType switch
                {
                    ArtifactEffectType.AttackPower => 0,
                    ArtifactEffectType.CriticalChance => 1,
                    ArtifactEffectType.CriticalValue => 2,
                    ArtifactEffectType.SpiritDamage => 3,
                    ArtifactEffectType.SkillDamage => 4,
                    ArtifactEffectType.SkillCooldown => 5,
                    ArtifactEffectType.GoldGain => 6,
                    ArtifactEffectType.OfflineReward => 7,
                    _ => int.MaxValue
                };
            }
        }
        return int.MaxValue;
    }
}
