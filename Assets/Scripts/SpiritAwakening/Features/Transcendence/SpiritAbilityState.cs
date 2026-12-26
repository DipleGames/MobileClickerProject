/// <summary>현재 장착한 조건이 사용하는 전투 이벤트와 공격 예약 기능이다.</summary>
public abstract class SpiritAbilityState
{
    internal ISpiritAbilityContext Owner { get; set; } // 이번 전투의 대상과 예약을 관리하는 장착 주체다.

    /// <summary>적중이 확정된 평타와 마력탄을 구분해 처리한다.</summary>
    internal virtual void HandleHit(in DamageRequest request)
    {
    }

    /// <summary>방출 또는 폭주가 실제로 시작된 순간에 반응한다.</summary>
    internal virtual void HandleRelease(bool overload)
    {
    }

    /// <summary>정령 본체가 평타를 발사했을 때 보조 발사를 예약한다.</summary>
    internal virtual void HandleLaunch()
    {
    }

    /// <summary>대상에 귀속된 상태만 지우고 정령의 변신이나 소환은 유지한다.</summary>
    internal virtual void ClearTarget()
    {
    }

    /// <summary>현재 장착한 능력 한 개의 타이머만 전투 시간으로 갱신한다.</summary>
    internal virtual void Tick(float elapsed, bool canAttack)
    {
    }

    /// <summary>정령 공격력에 현재 계수와 중첩을 적용해 다음 안전한 시점에 타격한다.</summary>
    internal void QueueStrike(int stacks = 1, SpiritCue cue = SpiritCue.None)
    {
        if (stacks > 0)
        {
            Owner.QueueAttack(Owner.AttackPower * Owner.Rate * stacks, cue);
        }
    }
}
