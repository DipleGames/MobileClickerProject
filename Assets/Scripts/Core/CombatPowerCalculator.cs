using System;
using System.Collections.Generic;
using BreakInfinity;

/// <summary>단일 대상에 대한 30초 용사 DPS와 정령 DPS를 합산한다. 외부 축복은 제외한다.</summary>
internal sealed class CombatPowerCalculator
{
    private const int Seconds = 30; // 표준 전투 시간이다.
    private const int StepsPerSecond = 60; // 기기 프레임 속도와 독립적으로 적중 시점을 구분한다.
    private const int Duration = Seconds * StepsPerSecond; // 마지막 시각 이후의 공격은 제외한다.
    private const int TapInterval = StepsPerSecond / 6; // 초당 6회 연타를 가정한다.
    private readonly int[] _hits = new int[Duration]; // 출혈, 낙인, 감전이 참조할 직접 적중 횟수다.
    private readonly double[] _rage = new double[Duration]; // 탭 직전과 분노 폭발 적중 시점의 배율이다.
    private readonly List<int> _timeSlashes = new(); // 다른 스킬의 쿨타임을 줄이는 실제 적중 시점이다.
    private readonly List<(CurseEffect Effect, int Start, int End, BigDouble Damage)> _curses = new(); // 직격을 모두 집계한 뒤 계산할 저주다.
    private int _reduction; // 시간 절단의 대기 시간 감소량이다.

    /// <summary>정령 직격을 먼저 집계하고 저주는 용사에 한 번만 더한다. 최종 피해 배율은 두 DPS의 합계에만 적용한다.</summary>
    internal BigDouble Calculate(PlayerStats player, SpiritStats spirit, double refinement, double maxRage,
        ArtifactEffectSummary effects, IReadOnlyList<SkillRuntime> equipped, SpiritAwakeningEffectConfig awakening,
        int grade, SpiritTranscendenceData transcendence = default)
    {
        Array.Clear(_hits, 0, Duration);
        BigDouble spiritDps = CalculateSpiritDps(spirit, effects, awakening, grade, transcendence);
        BigDouble heroDps = CalculateHeroDps(player, refinement, maxRage, effects, equipped);
        return DamageCalculator.ApplyFinalDamage(heroDps + spiritDps, player.FinalDamageMultiplier);
    }

    /// <summary>영구 강화와 유물에 각성 단계와 저장된 초월 효과를 적용해 정령만의 DPS를 구한다.</summary>
    private BigDouble CalculateSpiritDps(SpiritStats spirit, ArtifactEffectSummary effects,
        SpiritAwakeningEffectConfig awakening, int grade, SpiritTranscendenceData transcendence)
    {
        BigDouble attack = spirit.Attack.UpgradedValue * (1d + effects.SpiritDamageBonus);
        BigDouble critical = CalculateCriticalMultiplier(spirit.CriticalChance.UpgradedValue, spirit.CriticalDamage.UpgradedValue);
        var simulation = new SpiritPowerSimulation(attack, critical, StepsPerSecond, awakening, grade);
        return simulation.CalculateDps(spirit, TapInterval, _hits, transcendence);
    }

    /// <summary>용사의 분노 설정을 적용한 평타에 시간 절단을 반영한 장착 스킬과 저주 피해를 더해 초당 피해를 구한다.</summary>
    private BigDouble CalculateHeroDps(PlayerStats player, double refinement, double maxRage,
        ArtifactEffectSummary effects, IReadOnlyList<SkillRuntime> equipped)
    {
        _timeSlashes.Clear();
        _curses.Clear();
        BigDouble attack = player.Attack.UpgradedValue * refinement * (1d + effects.AttackPowerBonus);
        BigDouble heroCritical = CalculateCriticalMultiplier(player.CriticalChance.UpgradedValue + effects.CriticalChanceBonus,
            CriticalStat.ApplyDamageBonus(player.CriticalDamage.UpgradedValue, effects.CriticalValueBonus));
        BigDouble total = CalculateHeroDamage(attack, maxRage, heroCritical, player.Rage);

        // 시간 절단의 적중 시각을 먼저 정해 슬롯 순서와 무관하게 다른 스킬에 반영한다.
        foreach (SkillRuntime skill in equipped)
        {
            if (skill.Config.skillEffect is not TimeSlash slash)
            {
                continue;
            }

            _reduction = ToSteps(slash.ReductionSeconds);
            int cooldown = CalculateCooldown(skill, effects);
            for (int t = ToSteps(slash.ImpactDelay); t < Duration; t += cooldown)
            {
                _timeSlashes.Add(t);
            }
        }

        foreach (SkillRuntime skill in equipped)
        {
            total += CalculateSkillDamage(skill, player.Ability.UpgradedValue, effects);
        }
        return (total + CalculateCurseDamage()) / Seconds;
    }

    /// <summary>전투 판정과 같은 기준으로 치명타 확률을 비율로 변환해 평균 피해 배율을 구한다.</summary>
    private static BigDouble CalculateCriticalMultiplier(BigDouble chance, BigDouble multiplier)
    {
        return 1d + Probability.ToRatio(chance.ToDouble()) * (multiplier - 1d);
    }

    /// <summary>방어력과 최종 배율 적용 전 평타를 누적한다. 첫 탭 이후 표준 탭 간격이 연타 기준을 만족하면 타격 직후 충전한다.</summary>
    private BigDouble CalculateHeroDamage(BigDouble attack, double maxRage, BigDouble critical, RageConfig rage)
    {
        double charge = rage.GetCharge((float)TapInterval / StepsPerSecond);
        double decay = rage.DecayPerSecond / StepsPerSecond;
        double gauge = 0d;
        BigDouble damage = 0d;
        for (int t = 0; t < Duration; t++)
        {
            _rage[t] = 1d + (maxRage - 1d) * gauge;
            if (t % TapInterval == 0)
            {
                _hits[t]++;
                damage += DamageCalculator.CalculateBasicAttackDamage(
                    attack,
                    _rage[t],
                    critical,
                    finalDamageMultiplier: 1d);
                if (t > 0)
                {
                    gauge = Math.Min(1d, gauge + charge);
                }
            }
            gauge = Math.Max(0d, gauge - decay);
        }
        return damage;
    }

    /// <summary>모든 슬롯이 준비된 상태에서 시작해 유물과 시간 절단을 반영한 최종 배율 적용 전 피해를 더한다.</summary>
    private BigDouble CalculateSkillDamage(SkillRuntime skill, BigDouble power, ArtifactEffectSummary effects)
    {
        SkillConfig config = skill.Config;
        SkillEffect effect = config.skillEffect;
        BigDouble hit = DamageCalculator.CalculateSkillDamage(
            config.CalculateDamageMultiplier(skill.Data.skillLevel),
            power,
            effects.SkillDamageBonus,
            finalDamageMultiplier: 1d);
        int cooldown = CalculateCooldown(skill, effects);
        int delay = ToSteps(effect.ImpactDelay);
        int slashIndex = 0;
        BigDouble damage = 0d;
        for (int cast = 0; cast + delay < Duration;)
        {
            int next = cast + cooldown;
            while (effect is not TimeSlash && slashIndex < _timeSlashes.Count && _timeSlashes[slashIndex] < next)
            {
                int time = _timeSlashes[slashIndex++];
                next = Math.Max(Math.Max(time, cast + 1), next - _reduction);
            }
            int start = cast + delay;
            if (effect is CurseEffect curse && curse.Kind != CurseKind.Freeze)
            {
                int end = Math.Min(Duration, Math.Min(next + delay, start + ToSteps(curse.Seconds)));
                _curses.Add((curse, start, end, hit));
            }
            else
            {
                int hits = RecordSkillHits(effect, start);
                damage += hit * hits * (effect is RageBurst ? _rage[start] : 1d);
            }
            cast = next;
        }
        return damage;
    }

    /// <summary>칼날비의 반복 간격을 적용하고 전투 종료 전에 기록한 스킬 타격 수를 반환한다.</summary>
    private int RecordSkillHits(SkillEffect effect, int start)
    {
        BladeRain rain = effect as BladeRain;
        int count = rain != null ? rain.HitCount : 1;
        int interval = rain != null ? ToSteps(rain.HitInterval) : 0;
        int hits = 0;
        while (hits < count)
        {
            int time = start + hits * interval;
            if (time >= Duration)
            {
                break;
            }
            _hits[time]++;
            hits++;
        }
        return hits;
    }

    /// <summary>실전의 출혈 상한과 낙인·감전 발동 기준으로 저주 피해를 계산한다. 단일 대상에서는 처치 후 전이가 없다.</summary>
    private BigDouble CalculateCurseDamage()
    {
        BigDouble total = 0d;
        foreach (var curse in _curses)
        {
            int hits = 0;
            for (int t = curse.Start; t < curse.End; t++)
            {
                hits += _hits[t];
                if ((t - curse.Start + 1) % StepsPerSecond != 0)
                {
                    continue;
                }

                if (curse.Effect.Kind == CurseKind.Poison)
                {
                    total += curse.Damage;
                }
                else if (curse.Effect.Kind == CurseKind.Bleed)
                {
                    total += curse.Damage * Math.Min(MonsterCurses.MaxBleedStacks, 1 + hits);
                }
            }

            if (curse.Effect.Kind == CurseKind.Mark && hits >= MonsterCurses.MarkRequiredHits)
            {
                total += curse.Damage;
            }
            else if (curse.Effect.Kind == CurseKind.Shock)
            {
                total += curse.Damage * (Probability.ToRatio(MonsterCurses.ShockChancePercent) * hits);
            }
        }
        return total;
    }

    /// <summary>유물 감소율을 적용하고 재사용 간격을 최소 한 계산 단위로 제한한다.</summary>
    private static int CalculateCooldown(SkillRuntime skill, ArtifactEffectSummary effects)
    {
        return Math.Max(1, ToSteps(skill.Config.skillCoolTime * Math.Max(0d, 1d - effects.SkillCooldownReduction)));
    }

    /// <summary>초 단위 설정을 표준 전투의 시간 단위로 변환한다.</summary>
    private static int ToSteps(double seconds)
    {
        return (int)Math.Round(seconds * StepsPerSecond);
    }
}
