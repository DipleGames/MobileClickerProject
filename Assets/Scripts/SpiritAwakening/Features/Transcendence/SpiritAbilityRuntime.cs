using System;
using BreakInfinity;

/// <summary>정령 한 개의 초월 장착 상태와 발동 구독, 지연 공격을 관리한다.</summary>
public sealed class SpiritAbilityRuntime : IDisposable, ISpiritAbilityContext
{
    private readonly SpiritAttackQueue _attacks = new(); // 공격의 준비와 연타 진행을 전담한다.
    private Monster _target; // 이번 프로필의 정령이 공격하는 대상이다.
    private SpiritMana _mana; // 방출 이벤트를 제공하는 현재 정령의 마력이다.
    private SpiritAbilityState _state; // 장착한 조건의 중첩과 시간이다.
    private MonsterData _tracked; // 이전 이벤트에서 처리한 대상이다.
    private ISpiritBasicModifier _modifier; // 평타 대체가 있는 능력만 사용한다.
    private int _level; // 발동 시 적용할 중앙 슬롯의 증폭 단계다.

    Monster ISpiritAbilityContext.Target => _target;
    SpiritAbilityGraphic ISpiritAbilityContext.Effects => Effects;
    BigDouble ISpiritAbilityContext.AttackPower => Spirit.CalculateBasicAttackPower();
    double ISpiritAbilityContext.Rate => Rate;
    internal double Rate => Equipped.CalculateDamagePercent(_level) / 100d;
    internal SpiritTranscendence Catalog { get; private set; }
    internal SpiritAbilityConfig Equipped { get; private set; }
    internal SpiritAbilityGraphic Effects { get; set; } // 전투 정령 프리팹의 초월 연출이다.

    /// <summary>10각성에서 사용 가능한 목록과 전투 이벤트 원본을 연결한다.</summary>
    internal void Initialize(SpiritTranscendence catalog, Monster target, SpiritMana mana)
    {
        Dispose();
        Catalog = catalog;
        _target = target;
        _mana = mana;
    }

    /// <summary>능력을 교체할 때만 이전 발동을 해제하고 증폭만 바뀌면 현재 누적을 보존한다.</summary>
    internal void Equip(SpiritAbilityConfig ability, int level)
    {
        if (Catalog == null || _target == null || (ability != null && !ability.IsConfigured))
        {
            return;
        }
        _level = level;
        if (Equipped != ability)
        {
            Equipped = ability;
            ResetCombat();
        }
    }

    /// <summary>교체와 전투 초기화 시 대상에 남긴 표시까지 정리하고 현재 조건만 다시 연결한다.</summary>
    internal void ResetCombat()
    {
        if (_state != null)
        {
            _target.DamageResolved -= HandleDamageResolved;
            _mana.Released -= HandleRelease;
            _state.ClearTarget();
        }
        _attacks.Clear();
        _tracked = null;
        if (Effects != null)
        {
            Effects.ClearEffects();
        }
        _modifier = Equipped != null ? Equipped.Trigger as ISpiritBasicModifier : null;
        _state = Equipped != null ? Equipped.Trigger.CreateState() : null;
        if (_state != null)
        {
            _state.Owner = this;
            _target.DamageResolved += HandleDamageResolved;
            _mana.Released += HandleRelease;
        }
    }

    /// <summary>프레임 사이에 몬스터가 교체된 경우에도 직전 대상의 중첩과 예약을 먼저 제거한다.</summary>
    private void SyncTarget()
    {
        MonsterData current = _target != null && _target.CanTakeDamage ? _target.currentMonsterData : null;
        if (current == _tracked)
        {
            return;
        }
        _tracked = current;
        _attacks.Clear();
        _state.ClearTarget();
    }

    /// <summary>유효한 용사·정령 직격만 전달해 초월 추가타와 저주의 재발동을 차단한다.</summary>
    private void HandleDamageResolved(DamageResult result)
    {
        if (_state == null || !result.IsDirectHit || result.IsLethal ||
            result.Request.Source is not (DamageSource.HeroBasic or DamageSource.SpiritBasic or DamageSource.SpiritMana))
        {
            return;
        }
        SyncTarget();
        _state.HandleHit(result.Request);
    }

    /// <summary>평타와 같은 프레임에 방출해도 이번 적의 누적만 사용한다.</summary>
    private void HandleRelease(bool overload)
    {
        if (_state == null)
        {
            return;
        }
        SyncTarget();
        _state.HandleRelease(overload);
    }

    /// <summary>본체의 투사체를 실제 발사한 시점에만 보조 공격을 요청한다.</summary>
    internal void HandleLaunch()
    {
        if (_state != null)
        {
            SyncTarget();
            _state.HandleLaunch();
        }
    }

    /// <summary>준비 연출을 시작하고 피해 판정 중에는 체력을 변경하지 않도록 공격을 예약한다.</summary>
    void ISpiritAbilityContext.QueueAttack(BigDouble damage, SpiritCue cue)
    {
        if (_target == null || !_target.CanTakeDamage || damage <= 0d)
        {
            return;
        }

        _attacks.Enqueue(_target, Equipped.Action, Effects, damage, cue);
    }

    /// <summary>평타 변경이 없는 동안에는 일반 공격의 값만 반환한다.</summary>
    internal SpiritBasicShot GetBasicShot()
    {
        return _modifier != null ? _modifier.CreateShot(Rate) : SpiritBasicShot.Normal;
    }

    /// <summary>응축 등 평타 대체에 필요한 준비 진행률을 전달한다.</summary>
    internal void UpdateWindup(float progress)
    {
        if (_modifier != null && Effects != null)
        {
            _modifier.UpdateWindup(Effects, progress);
        }
    }

    /// <summary>전투 시간으로 예약 공격을 진행한다. 구속 중이거나 발동 당시 대상이 사라지면 남은 공격을 취소한다.</summary>
    internal void Tick(float elapsed, bool canAttack)
    {
        if (_state == null || elapsed <= 0f)
        {
            return;
        }
        SyncTarget();
        _state.Tick(elapsed, canAttack);
        _attacks.Tick(_target, Equipped.Action, Effects, elapsed, canAttack);
    }

    /// <summary>프로필 교체와 전투 종료 시 구독과 예약을 해제하고 장착 상태를 비운다.</summary>
    public void Dispose()
    {
        Equipped = null;
        ResetCombat();
        Catalog = null;
        _target = null;
        _mana = null;
        _level = 0;
    }
}
