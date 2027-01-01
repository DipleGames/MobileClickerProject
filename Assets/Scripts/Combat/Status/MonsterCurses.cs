using BreakInfinity;
using System;
using UnityEngine;

/// <summary>한 몬스터의 저주와 남은 발동 횟수를 관리한다. 새 적이 등장하면 모든 상태를 비운다.</summary>
public sealed class MonsterCurses
{
    internal const double ShockChancePercent = 30d; // 감전 직격 판정과 전투력 계산이 공유하는 발동 확률(%)이다.
    internal const int MaxBleedStacks = 10; // 직격으로 누적하는 출혈의 최대 중첩 수다.
    internal const int MarkRequiredHits = 10; // 낙인을 한 번 폭발시키는 데 필요한 직격 횟수다.
    public event Action<int> CurseAdded; // 재시전을 제외하고 새로 적용된 직후의 저주 종류 수를 알린다.
    public event Action<MonsterCurses> ActiveChanged; // 활성 저주 조합이 바뀌면 후경과 본체 표현을 함께 갱신한다.
    public event Action<int, int> CounterChanged; // 저주 종류별 남은 시간이나 중첩 수가 바뀌면 알린다.
    public event Action<CurseEffect> MarkTriggered; // 필요한 직격 횟수를 채워 발동한 낙인의 설정을 전달한다.

    private struct Status
    {
        public CurseEffect Effect; // 발동 때 시전 위치와 폭발 클립을 함께 참조한다.
        public BigDouble Damage; // 시전 시 확정한 발동당 피해다.
        public float ExpiresAt; // 저주가 끝나는 게임 시각이다.
        public int Count; // 남은 지속 피해 횟수 또는 낙인 타격 수다.
        public int Stacks; // 출혈 중첩 수다.
        public int Displayed; // 마지막으로 표시한 중첩, 횟수 또는 초다.
    }

    private readonly Status[] _states = new Status[(int)CurseKind.Death + 1]; // 대상이 보유한 계열별 상태다.
    public int ActiveMask { get; private set; } // 저주 종류별 비트로 적용과 해제 시점을 구분한다.

    public float MarkOffsetY => IsActive(CurseKind.Mark) ? _states[(int)CurseKind.Mark].Effect.EffectOffset.y : 0f;
    public bool IsFrozen => IsActive(CurseKind.Freeze);

    /// <summary>처치 시점에 유효한 저주만 다음 적에게 적용할 동작으로 확정한다.</summary>
    public Action<Monster> CaptureDefeatEffect()
    {
        if (!IsActive(CurseKind.Death))
        {
            return null;
        }
        Status curse = _states[(int)CurseKind.Death];
        return curse.Damage > 0d ? DeathCurseStrike.Prepare(curse.Effect, curse.Damage) : null;
    }

    /// <summary>대상 변경 시 활성 저주와 타격 카운터를 지우고 표현 갱신을 한 번만 요청한다.</summary>
    public void Clear()
    {
        if (ActiveMask == 0)
        {
            return;
        }
        for (int i = 0; i < _states.Length; i++)
        {
            Remove(i);
        }
        ActiveChanged?.Invoke(this);
    }

    /// <summary>이번 프레임에 만료된 저주도 제외한 현재 조합을 반환한다.</summary>
    public int GetLiveMask()
    {
        int mask = ActiveMask;
        if (mask != 0)
        {
            for (int i = 0; i < _states.Length; i++)
            {
                if (!IsActive((CurseKind)i))
                {
                    mask &= ~(1 << i);
                }
            }
        }
        return mask;
    }

    /// <summary>효과와 피해, 낙인에 필요한 직격 횟수 또는 지속 시간을 기록하고 새로 활성화된 저주를 알린다.</summary>
    public void Apply(CurseEffect effect, BigDouble damage)
    {
        int previous = ActiveMask;
        bool added = !IsActive(effect.Kind);
        int index = (int)effect.Kind;
        ActiveMask |= 1 << index;
        _states[index] = new Status
        {
            Effect = effect,
            Damage = damage,
            ExpiresAt = Time.time + effect.Seconds,
            Count = effect.Kind == CurseKind.Mark ? MarkRequiredHits : effect.Seconds,
            Stacks = 1
        };
        UpdateCounter(index);
        if (added)
        {
            int count = 0;
            for (int mask = GetLiveMask(); mask != 0; mask &= mask - 1)
            {
                count++;
            }
            CurseAdded?.Invoke(count);
        }
        if (previous != ActiveMask)
        {
            ActiveChanged?.Invoke(this);
        }
    }

    /// <summary>직격마다 출혈을 상한까지 쌓고 필요한 타격을 채운 낙인을 발동·해제하며 감전 여부를 판정한다.</summary>
    public BigDouble HandleHit()
    {
        if (ActiveMask == 0)
        {
            return 0d;
        }

        if (IsActive(CurseKind.Bleed))
        {
            ref Status bleed = ref _states[(int)CurseKind.Bleed];
            bleed.Stacks = Math.Min(MaxBleedStacks, bleed.Stacks + 1);
            UpdateCounter((int)CurseKind.Bleed);
        }

        BigDouble bonus = 0d;
        if (IsActive(CurseKind.Mark))
        {
            ref Status mark = ref _states[(int)CurseKind.Mark];
            if (--mark.Count == 0)
            {
                bonus += mark.Damage;
                MarkTriggered?.Invoke(mark.Effect);
                Remove((int)CurseKind.Mark);
                ActiveChanged?.Invoke(this);
            }
            else
            {
                UpdateCounter((int)CurseKind.Mark);
            }
        }
        if (IsActive(CurseKind.Shock) && Probability.RollPercent(ShockChancePercent))
        {
            bonus += _states[(int)CurseKind.Shock].Damage;
        }
        return bonus;
    }

    /// <summary>지속 피해를 정산하고 한 프레임에 만료된 저주의 표현은 한 번에 갱신한다.</summary>
    public BigDouble Tick()
    {
        if (ActiveMask == 0)
        {
            return 0d;
        }

        int previous = ActiveMask;
        BigDouble damage = 0d;
        for (int i = 0; i < _states.Length; i++)
        {
            ref Status state = ref _states[i];
            if (state.ExpiresAt == 0f)
            {
                continue;
            }
            int remaining = Mathf.Max(0, Mathf.CeilToInt(state.ExpiresAt - Time.time));
            if (i == (int)CurseKind.Poison || i == (int)CurseKind.Bleed)
            {
                int ticks = Math.Max(0, state.Count - remaining);
                damage += ticks * state.Stacks * state.Damage;
                state.Count -= ticks;
            }
            if (remaining == 0)
            {
                Remove(i);
            }
            else
            {
                UpdateCounter(i);
            }
        }
        if (previous != ActiveMask)
        {
            ActiveChanged?.Invoke(this);
        }
        return damage;
    }

    /// <summary>시간이 끝난 효과는 다음 갱신 전이라도 발동시키지 않는다.</summary>
    public bool IsActive(CurseKind kind)
    {
        return _states[(int)kind].ExpiresAt > Time.time;
    }

    /// <summary>출혈은 중첩 수, 낙인은 남은 타격 수, 나머지는 남은 초가 바뀔 때만 알린다.</summary>
    private void UpdateCounter(int index)
    {
        ref Status state = ref _states[index];
        int counter = (CurseKind)index switch
        {
            CurseKind.Bleed => state.Stacks,
            CurseKind.Mark => state.Count,
            _ => Mathf.CeilToInt(state.ExpiresAt - Time.time)
        };
        if (state.Displayed != counter)
        {
            state.Displayed = counter;
            CounterChanged?.Invoke(index, counter);
        }
    }

    /// <summary>저주 상태와 활성 비트를 지우고 해당 카운터가 끝났음을 알린다.</summary>
    private void Remove(int index)
    {
        if (_states[index].ExpiresAt == 0f)
        {
            return;
        }
        _states[index] = default;
        ActiveMask &= ~(1 << index);
        CounterChanged?.Invoke(index, 0);
    }
}
