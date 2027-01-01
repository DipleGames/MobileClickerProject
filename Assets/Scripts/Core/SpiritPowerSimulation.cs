using System;
using BreakInfinity;

/// <summary>한 번의 전투력 계산에만 사용하는 정령의 평타·마력·초월 진행이다. 실제 마력, 쿨타임과 축복을 읽지 않는다.</summary>
internal struct SpiritPowerSimulation
{
    private readonly int _stepsPerSecond; // 전투력 계산기의 초당 시간 단위다.
    private readonly BigDouble _attack; // 각성 증가율까지 적용한 치명타 전 정령 공격력이다.
    private readonly BigDouble _critical; // 정령 평타에만 적용하는 치명타 기대 배율이다.
    private readonly SpiritManaCharge _charge; // 초기 마력과 방출 조건이다.
    private readonly SpiritManaSplit _split; // 일반 방출과 폭주 양쪽에서 발사하는 분열탄이다.
    private readonly SpiritManaResonance _resonance; // 마력 주입 중 탭에 따라 발사하는 공명탄이다.
    private readonly SpiritManaOverload _overload; // 정해진 방출을 대체하는 폭주다.
    private readonly SpiritManaAvatar _avatar; // 폭주 직후부터 초당 한 번 발사하는 강림탄이다.
    private readonly double _perHit; // 순환을 포함한 정령 평타 적중당 마력이다.
    private readonly double _perStack; // 폭주 대기 중 중첩당 평타 보너스다.
    private readonly int _attunementSteps; // 마력 주입 한 번의 지속 시간이다.
    private readonly double _attunementBonus; // 주입 강화를 포함한 마력 주입 중 정령 평타 증가율이다.
    private readonly SpiritTranscendence _catalog; // 해당 등급에서 열린 초월 설정이다.
    private SpiritTranscendenceSimulation _ability; // 중앙 능력이 등록된 조합에만 생성하는 발동 상태다.
    private SpiritTranscendenceBonuses _bonuses; // 양쪽 슬롯의 증폭 수치까지 반영한 조건별 배율이다.
    private BigDouble _basicDamage; // 초월 장착 시 치명타 여부와 주입 상태별 기대 평타 피해의 합이다.
    private double _criticalChance; // 초월 치명타 전용 보너스의 적용 확률이다.
    private BigDouble _criticalDamage; // 치명타가 발생한 한 발의 피해 배율이다.
    private double _mana; // 소수점 오차를 줄이기 위해 초당 계산 단위를 곱해 누적한 마력이다.
    private int _releases; // 직전 폭주 이후 방출 횟수다.
    private int _attunedUntil; // 마력 주입이 끝나서 평타 보너스가 사라지는 첫 시점이다.
    private int _avatarLeft; // 소환 시간이 끝나기 전에 남은 강림탄 수다.
    private int _nextAvatar; // 다음 강림탄 발사 시점이다.
    private double _basicWeight; // 초월 미장착 시 폭주 중첩을 반영한 평타 배율의 합이다.
    private double _manaWeight; // 치명타 없이 적중하는 마력탄 배율의 합이다.

    /// <summary>선택한 단계까지 열린 기능만 읽고 실제 전투와 같은 초기 마력으로 시작한다.</summary>
    internal SpiritPowerSimulation(BigDouble attack, BigDouble critical, int stepsPerSecond,
        SpiritAwakeningEffectConfig config, int grade)
    {
        this = default;
        _stepsPerSecond = stepsPerSecond;
        _attack = attack;
        _critical = critical;
        if (config == null || grade <= 0)
        {
            return;
        }

        _attack *= config.GetAttackMultiplier(grade);
        _catalog = config.GetActiveFeature<SpiritTranscendence>(grade);
        _charge = config.GetActiveFeature<SpiritManaCharge>(grade);
        if (_charge == null)
        {
            return;
        }

        _mana = _charge.Initial * (double)stepsPerSecond;
        _perHit = _charge.PerHit + (config.GetActiveFeature<SpiritManaCirculation>(grade)?.ExtraMana ?? 0d);
        _split = config.GetActiveFeature<SpiritManaSplit>(grade);
        SpiritManaAttunement attunement = config.GetActiveFeature<SpiritManaAttunement>(grade);
        if (attunement != null)
        {
            _attunementSteps = (int)Math.Round(attunement.Duration * stepsPerSecond);
            _attunementBonus = attunement.GetBonus(config.GetActiveFeature<SpiritManaBond>(grade));
            _resonance = config.GetActiveFeature<SpiritManaResonance>(grade);
        }
        _overload = config.GetActiveFeature<SpiritManaOverload>(grade);
        _perStack = config.GetActiveFeature<SpiritUnstableMana>(grade)?.BonusPerStack ?? 0d;
        _avatar = config.GetActiveFeature<SpiritManaAvatar>(grade);
    }

    /// <summary>초월 조합과 치명타 확률을 반영해 평타·마력·추가타의 적중 시각과 최종 배율 적용 전 초당 피해를 구한다.</summary>
    internal BigDouble CalculateDps(SpiritStats spirit, int tapInterval, int[] hits, SpiritTranscendenceData transcendence)
    {
        double interval = spirit.AttackInterval.UpgradedValue.ToDouble();
        if (_catalog != null && transcendence.equipped.IsComplete)
        {
            SpiritAbilityConfig ability = _catalog.GetAbilityById(transcendence.equipped.abilityId);
            if (ability != null)
            {
                _ability = new SpiritTranscendenceSimulation(ability, transcendence.abilityLevel, _attack, _stepsPerSecond, hits);
                _bonuses = new SpiritTranscendenceBonuses(transcendence, _catalog);
                _criticalChance = Probability.ToRatio(spirit.CriticalChance.UpgradedValue.ToDouble());
                _criticalDamage = spirit.CriticalDamage.UpgradedValue;
                interval *= _ability.Shot.Weight;
            }
        }

        int seconds = hits.Length / _stepsPerSecond;
        int count = (int)Math.Floor(seconds / interval + 0.0001d);
        int fired = 0;
        int next = GetAttackStep(interval, 1, hits.Length);
        for (int time = 0; time < hits.Length; time++)
        {
            bool basicHit = fired < count && time == next;
            if (basicHit)
            {
                fired++;
                next = GetAttackStep(interval, fired + 1, hits.Length);
            }
            hits[time] += Advance(time, time % tapInterval == 0, basicHit);
        }

        BigDouble basic = _ability == null
            ? SpiritBasicShot.Normal.CalculateDamage(_attack, 1d, _critical) * _basicWeight
            : _basicDamage + _ability.Damage;
        return (basic + _attack * _manaWeight) / seconds;
    }

    /// <summary>첫 공격 대기 시간을 포함해 매 평타의 누적 시각을 계산 단위로 한 번만 반올림한다.</summary>
    private int GetAttackStep(double interval, int index, int duration)
    {
        return Math.Clamp((int)Math.Round(index * interval * _stepsPerSecond) - 1, 0, duration - 1);
    }

    /// <summary>정령 평타와 마력탄, 주입 중 매 탭의 공명탄을 집계하고 저주가 참조할 직격 횟수를 반환한다.</summary>
    private int Advance(int time, bool tap, bool basicHit)
    {
        int hits = 0;
        _ability?.Advance(time, tap);
        if (_charge is not null)
        {
            _mana += _charge.PerSecond;
            if (_mana >= _charge.Capacity * (double)_stepsPerSecond)
            {
                hits += ReleaseMana(time);
            }
            if (_avatarLeft > 0 && time >= _nextAvatar)
            {
                RecordManaHit(_avatar.DamageMultiplier * _bonuses.Avatar);
                _avatarLeft--;
                _nextAvatar += _stepsPerSecond;
                hits++;
            }
            if (tap && time < _attunedUntil && _resonance != null)
            {
                RecordManaHit(_resonance.DamageMultiplier * _bonuses.Resonance);
                hits++;
            }
        }

        if (basicHit)
        {
            RecordBasicHit(time < _attunedUntil);
            hits++;
        }
        return hits;
    }

    /// <summary>치명타 조건부 보너스를 판정별로 적용한다. 응축탄은 추가 위력에 치명타를 곱하지 않고 묶인 수만큼 충전한다.</summary>
    private void RecordBasicHit(bool attuned)
    {
        double multiplier = SpiritMana.CalculateBasicMultiplier(_releases, _perStack, attuned ? _attunementBonus : 0d);
        if (_ability == null)
        {
            _basicWeight += multiplier;
            _mana += _perHit * _stepsPerSecond;
            return;
        }

        SpiritBasicShot shot = _ability.Shot;
        BigDouble normal = shot.CalculateDamage(_attack, multiplier * _bonuses.GetBasicMultiplier(false, attuned), 1d);
        BigDouble critical = shot.CalculateDamage(_attack, multiplier * _bonuses.GetBasicMultiplier(true, attuned), _criticalDamage);
        BigDouble damage = normal * (1d - _criticalChance) + critical * _criticalChance;
        _basicDamage += damage;
        _mana += _perHit * _stepsPerSecond * shot.Weight;
        _ability.HandleBasicHit(damage);
    }

    /// <summary>치명타가 없는 마력 공격을 합산하고 해당 탄환의 피해만 초월 조건에 전달한다.</summary>
    private void RecordManaHit(double multiplier)
    {
        _manaWeight += multiplier;
        _ability?.HandleManaHit(_attack * multiplier);
    }

    /// <summary>방출 또는 폭주를 한 번만 집계하고 분열탄, 마력 주입 종료 시각과 강림 시각을 갱신한다.</summary>
    private int ReleaseMana(int time)
    {
        _mana = 0d;
        bool overload = _overload != null && _releases + 1 >= _overload.Interval;
        _releases = _overload == null || overload ? 0 : _releases + 1;
        _ability?.HandleRelease(overload);
        RecordManaHit(overload ? _overload.DamageMultiplier * _bonuses.Overload : _charge.DamageMultiplier * _bonuses.Release);
        _attunedUntil = time + _attunementSteps;
        if (overload && _avatar != null)
        {
            _avatarLeft = _avatar.Seconds;
            _nextAvatar = time;
        }
        if (_split == null)
        {
            return 1;
        }

        for (int i = 0; i < SpiritManaSplit.ShotCount; i++)
        {
            RecordManaHit(_split.DamageMultiplier * _bonuses.Split);
        }
        return 1 + SpiritManaSplit.ShotCount;
    }
}
