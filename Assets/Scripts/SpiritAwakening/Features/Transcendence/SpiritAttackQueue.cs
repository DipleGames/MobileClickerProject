using BreakInfinity;
using System.Collections.Generic;

/// <summary>적중 판정 도중 피해를 재진입시키지 않고 다음 갱신에서 준비한 공격을 순서대로 진행한다.</summary>
internal sealed class SpiritAttackQueue
{
    private struct Attack
    {
        public MonsterData Target; // 같은 몬스터 오브젝트가 재사용돼도 공격이 넘어가지 않도록 보관한다.
        public BigDouble Damage; // 발동 시 확정한 공격 방식별 기준 위력이다.
        public float Remaining; // 다음 한 타까지 남은 전투 시간이다.
        public SpiritCue Cue; // 피해 판정과 함께 터뜨릴 픽셀 연출이다.
        public int Index; // 다음에 실행할 공격 순번이다.
    }

    private readonly List<Attack> _pending = new(4); // 같은 능력이 다시 발동해도 앞선 연속 공격을 유지한다.

    /// <summary>진행 중인 연타와 아직 발사하지 않은 공격을 취소한다.</summary>
    internal void Clear()
    {
        _pending.Clear();
    }

    /// <summary>발동 순간의 대상과 위력을 고정하고 준비음을 한 번만 재생한다.</summary>
    internal void Enqueue(Monster target, SpiritAbilityAction action, SpiritAbilityGraphic effects, BigDouble damage, SpiritCue cue)
    {
        action.Prepare(target, effects);
        _pending.Add(new Attack
        {
            Target = target.currentMonsterData,
            Damage = damage,
            Cue = cue,
            Remaining = action.Delay
        });
    }

    /// <summary>발동한 순서대로 각 연타를 진행하고 전투 전환이나 대상 교체 시 중단한다.</summary>
    internal void Tick(Monster target, SpiritAbilityAction action, SpiritAbilityGraphic effects, float elapsed, bool canAttack)
    {
        if (_pending.Count == 0)
        {
            return;
        }
        if (!canAttack || target == null)
        {
            Clear();
            if (effects != null)
            {
                effects.CancelWindup();
            }
            return;
        }

        for (int i = 0; i < _pending.Count;)
        {
            Attack attack = _pending[i];
            attack.Remaining -= elapsed;
            while (attack.Remaining <= 0f && attack.Index < action.Count && target.IsCurrentTarget(attack.Target))
            {
                if (attack.Index == 0 && attack.Cue != SpiritCue.None && effects != null)
                {
                    effects.PlayBurst(target, attack.Cue);
                }
                action.Execute(target, attack.Damage, attack.Index, effects);
                // 즉시 타격으로 전투가 종료되면 ResetCombat이 예약 목록을 비운다.
                if (_pending.Count == 0)
                {
                    return;
                }
                attack.Index++;
                attack.Remaining += action.Interval;
            }

            if (attack.Index >= action.Count || !target.IsCurrentTarget(attack.Target))
            {
                _pending.RemoveAt(i);
            }
            else
            {
                _pending[i] = attack;
                i++;
            }
        }
    }
}
