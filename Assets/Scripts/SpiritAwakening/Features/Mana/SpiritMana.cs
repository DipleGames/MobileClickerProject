using System;
using BreakInfinity;
using UnityEngine;

/// <summary>정령 하나의 전투 중 마력 축적과 주입, 폭주를 관리한다. 일반 몬스터 교체 시에는 누적값을 유지한다.</summary>
public sealed class SpiritMana : IDisposable
{
    private SpiritManaCharge _charge; // 축적과 기본 방출 설정이다.
    private SpiritManaOverload _overload; // 해금 후에만 사용할 폭주 설정이다.
    private Monster _target; // 스테이지와 던전에서 재사용하는 피격 대상이다.
    private double _amount; // 프레임 사이에 남은 소수점 마력을 보존한다.
    private float _attunementLeft; // 마력 주입 효과의 남은 전투 시간이다.

    public event Action Changed; // 표시할 마력, 폭주 횟수 또는 마력 주입 상태가 바뀔 때 알린다.
    public event Action<bool> Released; // 실제 방출 시 폭주 여부를 연출에 전달한다.
    internal SpiritManaAttacks Attacks { get; } = new(); // 방출 이후의 추가 공격 상태다.
    internal SpiritManaCirculation Circulation { get; set; }
    internal SpiritManaBond Bond { get; set; }
    internal SpiritUnstableMana Unstable { get; set; }
    internal SpiritTranscendenceBonuses Bonuses { get; set; } // 확정한 보조 효과만 전투 초기화 후에도 유지한다.
    internal SpiritManaAttunement Attunement { get; set; }
    public bool IsUnlocked => _charge != null;
    public int Capacity => IsUnlocked ? _charge.Capacity : 0;
    public int Current => (int)_amount;
    public int Releases { get; private set; }
    public int OverloadInterval => _overload != null ? _overload.Interval : 0;
    public bool IsAttuned => _attunementLeft > 0f;

    /// <summary>발사할 평타의 치명타 판정과 현재 주입 상태에 맞는 초월 배율을 각성 배율에 곱한다.</summary>
    internal double GetBasicAttackMultiplier(bool isCritical)
    {
        bool attuned = IsAttuned;
        double awakening = CalculateBasicMultiplier(Releases, Unstable != null ? Unstable.BonusPerStack : 0d,
            attuned ? Attunement.GetBonus(Bond) : 0d);
        return awakening * Bonuses.GetBasicMultiplier(isCritical, attuned);
    }

    /// <summary>마력 주입과 폭주 중첩을 서로 곱해 정령 평타에만 적용하는 공통 배율을 구한다.</summary>
    internal static double CalculateBasicMultiplier(int releases, double perStack, double attunementBonus)
    {
        return (1d + releases * perStack) * (1d + attunementBonus);
    }

    /// <summary>정령 평타 직격을 받을 전투 대상에 연결하고 마력 상태를 초기화한다.</summary>
    internal void Initialize(SpiritManaCharge charge, Monster target)
    {
        _charge = charge;
        _target = target;
        _target.DamageResolved += HandleDamageResolved;
        ResetCombat();
    }

    /// <summary>폭주가 열린 시점부터 방출 횟수를 새로 센다.</summary>
    internal void EnableOverload(SpiritManaOverload overload)
    {
        _overload = overload;
        Releases = 0;
        Changed?.Invoke();
    }

    /// <summary>독립 전투로 전환할 때 정령의 마력 주입 시간과 폭주 누적, 예약 공격을 초기화하고 초기 마력을 부여한다.</summary>
    internal void ResetCombat()
    {
        Attacks.ResetCombat();
        _amount = IsUnlocked ? _charge.Initial : 0;
        Releases = 0;
        _attunementLeft = 0f;
        Changed?.Invoke();
    }

    /// <summary>실제로 적중한 정령탄이 응축한 평타 수만큼 마력을 충전한다.</summary>
    private void HandleDamageResolved(DamageResult result)
    {
        if (result.IsDirectHit && result.Request.Source == DamageSource.SpiritBasic)
        {
            AddMana(result.Request.BasicHits * (_charge.PerHit + (Circulation != null ? Circulation.ExtraMana : 0d)));
        }
    }

    /// <summary>자연 회복과 평타 회복을 같은 상한으로 제한하고 정수 표시가 바뀔 때만 알린다.</summary>
    private void AddMana(double amount)
    {
        int previous = Current;
        _amount = Math.Min(Capacity, _amount + amount);
        if (previous != Current)
        {
            Changed?.Invoke();
        }
    }

    /// <summary>정령 평타의 마력 주입 시간과 강림을 갱신하고 공격 가능한 동안 마력을 충전해 새 강림의 시작 여부를 반환한다.</summary>
    internal bool Tick(float elapsed, bool canAttack)
    {
        if (!IsUnlocked || elapsed <= 0f)
        {
            return false;
        }

        Attacks.TickAvatar(_target, elapsed, canAttack);
        if (IsAttuned)
        {
            _attunementLeft = Math.Max(0f, _attunementLeft - elapsed);
            if (!IsAttuned)
            {
                Changed?.Invoke();
            }
        }

        if (!canAttack)
        {
            return false;
        }

        AddMana(_charge.PerSecond * elapsed);
        return Current >= Capacity && ReleaseMana();
    }

    /// <summary>일반 방출과 폭주의 본탄에 해당 배율을 적용하고 분열과 강림에는 원래 공격력을 전달한다.</summary>
    private bool ReleaseMana()
    {
        SpiritProjectile shot = PoolManager.Instance.Get<SpiritProjectile>();
        if (shot == null)
        {
            return false;
        }

        bool overload = _overload != null && Releases + 1 >= _overload.Interval;
        double multiplier = overload ? _overload.DamageMultiplier * Bonuses.Overload : _charge.DamageMultiplier * Bonuses.Release;
        SpiritManaVisual visual = overload ? _overload.Visual : _charge.Visual;
        BigDouble basicAttack = Spirit.CalculateBasicAttackPower();
        shot.LaunchMana(_target, basicAttack * multiplier, visual);

        _amount = 0;
        Releases = _overload == null || overload ? 0 : Releases + 1;
        if (Attunement != null)
        {
            _attunementLeft = Attunement.Duration;
        }
        bool summoned = Attacks.HandleRelease(_target, basicAttack, overload, Bonuses);
        Released?.Invoke(overload);
        Changed?.Invoke();
        return summoned;
    }

    /// <summary>프로필 교체와 전투 종료 시 정령의 적중 구독과 마력 강화, 초월 배율 및 추가 공격을 정리한다.</summary>
    public void Dispose()
    {
        if (_target != null)
        {
            _target.DamageResolved -= HandleDamageResolved;
        }
        _target = null;
        _charge = null;
        _overload = null;
        Attunement = null;
        Circulation = null;
        Bond = null;
        Unstable = null;
        Bonuses = default;
        Attacks.ReleaseFeatures();
        ResetCombat();
    }
}
