using System;
using BreakInfinity;

/// <summary>독립된 초월 발동 상태에 표준 전투의 사건만 전달하고, 연출 없이 고유 능력의 피해와 직격을 기록한다.</summary>
internal sealed class SpiritTranscendenceSimulation : ISpiritAbilityContext
{
    private const float MissingHealth = 0.5f; // 한 대상의 체력이 가득 찬 시점부터 소진될 때까지의 평균 손실률이다.
    private readonly SpiritAbilityState _state; // 실제 전투와 같은 조건으로 생성한 이번 계산 전용 중첩과 타이머다.
    private readonly SpiritAbilityAction _action; // 지연, 타격 간격과 피해 분배를 제공하는 중앙 슬롯의 공격 방식이다.
    private readonly int _stepsPerSecond; // 초 단위 설정을 직격 시각으로 변환하는 기준이다.
    private readonly int[] _hits; // 저주가 참조할 용사와 정령 공용 직격 횟수다.
    private int _time; // 현재 처리 중인 전투 시각이다.

    public Monster Target => null;
    public SpiritAbilityGraphic Effects => null;
    public BigDouble AttackPower { get; }
    public double Rate { get; }
    internal SpiritBasicShot Shot { get; }
    internal BigDouble Damage { get; private set; } // 종료 시각 안에 들어온 고유 능력의 추가 피해다.

    /// <summary>실제 장착 설정에서 증폭 배율과 평타 대체 여부를 읽고 이번 계산만의 발동 조건을 연결한다.</summary>
    internal SpiritTranscendenceSimulation(SpiritAbilityConfig ability, int level, BigDouble attack, int stepsPerSecond, int[] hits)
    {
        AttackPower = attack;
        Rate = ability.CalculateDamagePercent(level) / 100d;
        Shot = ability.Trigger is ISpiritBasicModifier modifier ? modifier.CreateShot(Rate) : SpiritBasicShot.Normal;
        _action = ability.Action;
        _stepsPerSecond = stepsPerSecond;
        _hits = hits;
        _state = ability.Trigger.CreateState();
        _state.Owner = this;
    }

    /// <summary>이전 시각부터 흐른 시간을 반영하고 쌍성 각인을 소모할 용사 탭만 전달한다.</summary>
    internal void Advance(int time, bool tap)
    {
        _time = time;
        _state.Tick(1f / _stepsPerSecond, true);
        if (tap)
        {
            // 용사 피해는 용사 DPS에서 별도로 계산한다.
            _state.HandleHit(DamageRequest.CreateHeroAttack(0d, false));
        }
    }

    /// <summary>방출탄이 적중하기 전에 봉인과 소환 등 방출 조건을 먼저 갱신한다.</summary>
    internal void HandleRelease(bool overload)
    {
        _state.HandleRelease(overload);
    }

    /// <summary>실제 발사 순서대로 환영과 평타 적중 조건을 처리하며 응축탄도 한 번만 적중한다.</summary>
    internal void HandleBasicHit(BigDouble damage)
    {
        _state.HandleLaunch();
        _state.HandleHit(DamageRequest.CreateSpiritProjectile(damage, false, Shot.Weight));
    }

    /// <summary>이미 보조 효과를 적용한 마력 공격을 봉인 등 적중 조건에 전달한다.</summary>
    internal void HandleManaHit(BigDouble damage)
    {
        _state.HandleHit(DamageRequest.CreateManaRelease(damage));
    }

    /// <summary>초월 공격은 다른 초월 조건을 발동하지 않으므로 각 타격 시각에 피해와 직격 횟수를 바로 기록한다.</summary>
    public void QueueAttack(BigDouble damage, SpiritCue cue)
    {
        if (_action == null || damage <= 0d)
        {
            return;
        }
        for (int index = 0; index < _action.Count; index++)
        {
            double delay = _action.Delay + index * (double)_action.Interval;
            int time = _time + (int)Math.Round(delay * _stepsPerSecond);
            if (time >= _hits.Length)
            {
                break;
            }
            Damage += damage * _action.CalculateHitMultiplier(index, MissingHealth);
            if (_action.IsDirectHit)
            {
                _hits[time]++;
            }
        }
    }
}
