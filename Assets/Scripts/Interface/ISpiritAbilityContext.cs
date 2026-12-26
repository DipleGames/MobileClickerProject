using BreakInfinity;

/// <summary>초월 발동 조건에 현재 공격력과 공격 처리 방법을 제공한다. 전투력 계산에는 대상과 연출이 없다.</summary>
internal interface ISpiritAbilityContext
{
    Monster Target { get; }
    SpiritAbilityGraphic Effects { get; }
    BigDouble AttackPower { get; }
    double Rate { get; }

    /// <summary>발동 시 확정한 피해를 전투 예약 또는 표준 전투의 적중 시각에 반영한다.</summary>
    void QueueAttack(BigDouble damage, SpiritCue cue);
}
