/// <summary>스킬 상세 패널과 정보 팝업이 공유하는 표시 기준이다.</summary>
internal static class SkillDisplay
{
    /// <summary>습득 전에는 1레벨을 미리 보여 주고 습득 후에는 보유 레벨을 표시한다.</summary>
    internal static int GetLevel(SkillRuntime skill)
    {
        return skill.Data.isUnlocked ? skill.Data.skillLevel : 1;
    }

    /// <summary>강화할 수 없는 이유가 레벨 상한인지 구분한다.</summary>
    internal static bool IsMaxLevel(SkillUpgradeSettings settings, int level)
    {
        return settings != null && settings.maxLevel > 0 && level >= settings.maxLevel;
    }

    /// <summary>유물과 축복을 반영한 다음 시전의 재사용 시간을 초 단위로 표시한다.</summary>
    internal static string FormatCooldown(SkillRuntime skill)
    {
        return $"{skill.CalculateCooldown(SkillManager.GetCooldownMultiplier()):0.##}초";
    }

    /// <summary>설정에 작성한 문장을 유지하고 효과별 시간, 횟수와 배율을 실제 전투 값으로 채운다.</summary>
    internal static string FormatDescription(SkillConfig config)
    {
        string text = config.skillDesc;
        switch (config.skillEffect)
        {
            case BladeRain rain:
                return text.Replace("{interval}", rain.HitInterval.ToString("0.######"))
                    .Replace("{hits}", rain.HitCount.ToString());
            case Execution execution:
                return text.Replace("{healthPercent}", (execution.HealthThreshold * 100f).ToString("0.##"))
                    .Replace("{multiplier}", execution.DamageMultiplier.ToString("0.######"));
            case TimeSlash slash:
                return text.Replace("{reduction}", slash.ReductionSeconds.ToString("0.######"));
            case RageBurst:
                return text.Replace("{weaponInterval}", RefinementConfig.WeaponChangeInterval.ToString());
            case CurseEffect curse:
                text = text.Replace("{seconds}", curse.Seconds.ToString());
                return curse.Kind switch
                {
                    CurseKind.Bleed => text.Replace("{maxStacks}", MonsterCurses.MaxBleedStacks.ToString()),
                    CurseKind.Mark => text.Replace("{hits}", MonsterCurses.MarkRequiredHits.ToString()),
                    CurseKind.Shock => text.Replace("{chance}", MonsterCurses.ShockChancePercent.ToString("0.##")),
                    _ => text
                };
            default:
                return text;
        }
    }

    /// <summary>피해 계수가 적용되는 단위를 반환하고 직격 저주에는 화면별 기본 문구를 사용한다.</summary>
    internal static string GetDamageUnit(SkillEffect effect, string defaultCurseUnit = "")
    {
        return effect switch
        {
            CurseEffect curse => curse.Kind switch
            {
                CurseKind.Poison => "초당",
                CurseKind.Bleed => "중첩당 초당",
                CurseKind.Mark => "폭발",
                CurseKind.Shock => "감전당",
                CurseKind.Death => "다음 적",
                _ => defaultCurseUnit
            },
            BladeRain => "한 타",
            Execution or RageBurst => "기본",
            _ => string.Empty
        };
    }
}
