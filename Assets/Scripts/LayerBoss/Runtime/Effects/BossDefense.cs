using BreakInfinity;
using System;
using System.Collections.Generic;

/// <summary>보스가 얻은 강화와 회복을 처리한다. 공격 판정은 적중 순간의 상태를 사용한다.</summary>
public sealed class BossDefense : IMonsterDefense
{
    private readonly Monster _monster; // 이번 도전의 체력과 저주를 관리하는 대상
    private readonly BigDouble _maxHealth; // 스테이지와 등급 배율이 반영된 최대 체력
    private readonly PartyDebuffs _debuffs; // 정령이 받는 공격력 감소 보정
    private readonly BossHealthHistory _history; // 시간 회귀가 있는 도전에서만 기록하는 체력
    private readonly List<(BuffPattern buff, float end)> _active = new(2); // 유지 시간이 있는 강화와 종료 시각
    private float _elapsed; // 빙결을 제외한 보스 시간
    private float _regenStart; // 초재생을 시작한 보스 시각
    private int _healsApplied; // 이미 정산한 초재생 횟수
    private BigDouble _remainingDrain; // 영혼 포식으로 더 회복할 수 있는 양
    private int _blocks; // 무효화할 수 있는 용사 평타 횟수

    public BossShield Shield { get; } = new(); // 체력보다 먼저 소진되는 보호막
    public IReadOnlyList<(BuffPattern buff, float end)> Active => _active;
    public int RemainingBlocks => _blocks;
    public bool IsCurseImmune => Find(BuffKind.Purify) != null;
    public event Action Changed; // 화면에 표시할 강화 목록이나 남은 방어 횟수가 바뀐 시점
    public event Action<BuffKind> Triggered; // 공격 차단과 회복이 실제 발생한 순간의 연출 신호

    /// <summary>현재 도전에서 사용하는 회복 기록만 준비한다.</summary>
    public BossDefense(Monster monster, BigDouble maxHealth, PartyDebuffs debuffs, HealthPattern[] patterns)
    {
        _monster = monster;
        _maxHealth = maxHealth;
        _debuffs = debuffs;
        if (patterns != null && Array.Exists(patterns, p => p?.IsReady == true && p.buff.kind == BuffKind.TimeRewind))
        {
            _history = new BossHealthHistory(maxHealth);
        }
    }

    /// <summary>즉시 적용할 효과를 처리하고 유지 시간이 있는 강화만 만료 목록에 등록한다.</summary>
    public void Apply(BuffPattern buff)
    {
        switch (buff.kind)
        {
            case BuffKind.Shield:
                Shield.Refill(_maxHealth * buff.ratio);
                return;
            case BuffKind.TimeRewind:
                BigDouble past = _history.GetPastHealth(buff.rewindSeconds);
                _monster.Heal(BigDouble.Min(past - _monster.CurrentMonsterHP, _maxHealth * buff.ratio));
                return;
            case BuffKind.AttackAbsorption:
                _blocks = buff.blockCount;
                break;
            case BuffKind.SoulFeast:
                _remainingDrain = _maxHealth * buff.ratio;
                break;
            case BuffKind.Purify:
                _monster.ClearCurses();
                break;
            case BuffKind.Regeneration:
                _regenStart = _elapsed;
                _healsApplied = 0;
                break;
        }

        Remove(buff.kind);
        if (buff.duration > 0f)
        {
            _active.Add((buff, _elapsed + buff.duration));
        }
        Changed?.Invoke();
    }

    /// <summary>만료 직전의 마지막 회복까지 처리하고 실제 회복 시에만 연출을 알린다.</summary>
    public void Tick(float elapsed)
    {
        _elapsed = elapsed;
        for (int i = _active.Count - 1; i >= 0; i--)
        {
            var (buff, end) = _active[i];
            if (buff.kind == BuffKind.Regeneration)
            {
                int ticks = (int)(elapsed >= end ? buff.duration : elapsed - _regenStart);
                if (ticks > _healsApplied)
                {
                    BigDouble healed = _monster.Heal(_maxHealth * buff.ratio * (ticks - _healsApplied));
                    _healsApplied = ticks;
                    if (healed > 0d)
                    {
                        Triggered?.Invoke(BuffKind.Regeneration);
                    }
                }
            }
            if (elapsed >= end)
            {
                _active.RemoveAt(i);
                Changed?.Invoke();
            }
        }
        _history?.Record(elapsed, _monster.CurrentMonsterHP);
    }

    /// <summary>역마력 중 실제로 사용에 성공한 스킬 한 번당 보호막을 한 번 채운다.</summary>
    public void HandleSkillUsed()
    {
        BuffPattern buff = Find(BuffKind.ReverseMana);
        if (buff != null)
        {
            Shield.Recharge(_maxHealth * buff.ratio, _maxHealth * buff.shieldLimit);
        }
    }

    /// <summary>용사 평타 차단이나 정령 피해 흡수에 성공한 시점을 각각 알린다.</summary>
    public bool TryBlock(DamageSource source, BigDouble damage)
    {
        if (source == DamageSource.HeroBasic && Find(BuffKind.AttackAbsorption) != null)
        {
            _blocks--;
            if (_blocks <= 0)
            {
                Remove(BuffKind.AttackAbsorption);
            }
            Changed?.Invoke();
            Triggered?.Invoke(BuffKind.AttackAbsorption);
            return true;
        }

        if (IsSpiritAttack(source) && Find(BuffKind.SoulFeast) != null)
        {
            BigDouble amount = BigDouble.Min(_remainingDrain, GetDamage(damage, source));
            BigDouble healed = _monster.Heal(amount);
            _remainingDrain -= healed;
            if (healed > 0d)
            {
                Triggered?.Invoke(BuffKind.SoulFeast);
            }
            if (_remainingDrain <= 0d)
            {
                Remove(BuffKind.SoulFeast);
                Changed?.Invoke();
            }
            return true;
        }
        return false;
    }

    /// <summary>정령 공격에는 쇠약을, 용사 스킬과 저주에는 스킬 저항을 적용한다.</summary>
    public BigDouble GetDamage(BigDouble damage, DamageSource source)
    {
        if (IsSpiritAttack(source))
        {
            damage *= _debuffs.SpiritDamageRate;
        }
        if (source is DamageSource.HeroSkill or DamageSource.Curse)
        {
            damage *= 1d - (Find(BuffKind.SkillResistance)?.ratio ?? 0f);
        }
        return damage * (1d - (Find(BuffKind.IronSkin)?.ratio ?? 0f));
    }

    /// <summary>직격과 저주 피해를 합산한 뒤 보호막을 한 번만 소진한다.</summary>
    public BigDouble AbsorbDamage(BigDouble damage)
    {
        return Shield.AbsorbDamage(damage);
    }

    /// <summary>정령 평타와 각성·초월 공격에 공통으로 적용할 방어 판정을 구분한다.</summary>
    private static bool IsSpiritAttack(DamageSource source)
    {
        return source is DamageSource.SpiritBasic or DamageSource.SpiritMana or DamageSource.SpiritAbility;
    }

    /// <summary>적용 중인 강화의 설정을 찾는다.</summary>
    private BuffPattern Find(BuffKind kind)
    {
        foreach (var active in _active)
        {
            if (active.buff.kind == kind)
            {
                return active.buff;
            }
        }
        return null;
    }

    /// <summary>횟수를 소진했거나 새로 덮어쓸 효과를 제거한다.</summary>
    private void Remove(BuffKind kind)
    {
        for (int i = 0; i < _active.Count; i++)
        {
            if (_active[i].buff.kind == kind)
            {
                _active.RemoveAt(i);
                return;
            }
        }
    }
}
