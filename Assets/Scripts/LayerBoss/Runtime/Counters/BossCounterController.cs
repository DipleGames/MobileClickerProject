using BreakInfinity;
using UnityEngine;

public enum CounterResult
{
    Pending,
    Success,
    Failed,
    Perfect,
    Good,
    Miss
}

/// <summary>한 도전의 대응 기회, 판정 결과와 다음 예고를 막는 시간을 소유한다.</summary>
public sealed class BossCounterController
{
    private readonly Monster _target; // 현재 도전에서만 피해와 회복을 적용할 대상
    private readonly PartyDebuffs _party; // 정령 구속과 침묵 상태
    private readonly BigDouble _maximum; // 마력 응축 실패 시 회복 기준
    public CounterPattern Pattern { get; private set; } // 대응 또는 결과 재생 중인 설정
    public CounterResult Result { get; private set; } // 첫 확정 결과만 인정
    public float Elapsed { get; private set; } // 빙결과 일시정지를 제외한 입력 시간
    public float ResultAge { get; private set; } // 결과 연출이 시작된 이후 시간
    public int Hits { get; private set; } // 유효한 원을 누른 횟수
    public float LastTap { get; private set; } // 직전 반응 위치에 그릴 잔상의 시작 시각
    public bool Active => Pattern != null;
    public bool Waiting => Active && Result == CounterResult.Pending;
    public bool Showing => Active && ResultAge < Pattern.resultDuration;
    public bool IsChain => Active && Pattern.kind == CounterKind.SpiritChain;

    /// <summary>실제 전투 대상과 도전별 상태를 연결한다.</summary>
    public BossCounterController(Monster target, PartyDebuffs party, BigDouble maximum)
    {
        _target = target;
        _party = party;
        _maximum = maximum;
    }

    /// <summary>입력을 막는 상태나 사용 가능한 스킬이 없는 상황을 추첨에서 제외한다.</summary>
    public bool CanBegin(CounterPattern pattern)
    {
        if (Active || !_target.CanTakeDamage || Player.Instance.IsStunned)
        {
            return false;
        }
        return pattern.kind switch
        {
            CounterKind.ManaCharge => !_party.BlocksSkill() && ManaChargeCounter.HasReadySlot(),
            CounterKind.RageTheft => RageClickManager.Instance.RageGauge >= pattern.minimumRage,
            _ => true
        };
    }

    /// <summary>예고 중 마지막 스킬을 소모한 경우 등 적중 시점에 불가능한 대응은 불이익 없이 생략한다.</summary>
    public bool TryBegin(CounterPattern pattern)
    {
        if (!CanBegin(pattern))
        {
            return false;
        }
        Pattern = pattern;
        Result = CounterResult.Pending;
        Elapsed = 0f;
        ResultAge = 0f;
        Hits = 0;
        LastTap = -1f;
        if (IsChain)
        {
            _party.Apply(pattern.chainStatus);
        }
        return true;
    }

    /// <summary>대응이 끝나면 결과와 남은 정령 구속이 모두 끝난 뒤에만 다음 행동을 허용한다.</summary>
    public void Tick(float delta)
    {
        if (!Active || delta <= 0f)
        {
            return;
        }
        if (!Waiting)
        {
            ResultAge += delta;
            if (!Showing && !(IsChain && _party.IsSpiritBound))
            {
                Cancel();
            }
            return;
        }

        Elapsed += delta;
        if (Elapsed < Pattern.duration)
        {
            return;
        }
        Resolve(Pattern.kind == CounterKind.Rift ? CounterResult.Miss : CounterResult.Failed);
        if (Pattern.kind == CounterKind.RageTheft)
        {
            RageClickManager.Instance.DrainRage();
        }
        else if (Pattern.kind == CounterKind.ManaCharge)
        {
            _target.Heal(_maximum * Pattern.ratio);
        }
    }

    /// <summary>원 안의 실제 평타 입력 하나를 해당 기믹에 한 번 전달한다.</summary>
    public void Hit(float rageMultiplier)
    {
        if (!Waiting || !_target.CanTakeDamage || Pattern.kind == CounterKind.ManaCharge)
        {
            return;
        }
        Hits++;
        LastTap = Elapsed;
        if (Pattern.tapSound != null)
        {
            AudioManager.Instance?.PlaySoundEffect(Pattern.tapSound);
        }
        switch (Pattern.kind)
        {
            case CounterKind.SpiritChain:
                _party.HitChain();
                if (!_party.IsSpiritBound)
                {
                    Resolve(CounterResult.Success);
                }
                break;
            case CounterKind.RageTheft:
                if (Hits >= Pattern.flameCount)
                {
                    Resolve(CounterResult.Success);
                }
                break;
            case CounterKind.Rift:
                Resolve(RiftCounter.Judge(Pattern, Elapsed));
                // 추가 피해로 전투가 끝날 수 있으므로 판정과 피드백을 먼저 확정한다.
                RiftCounter.ApplyBonus(_target, Pattern, Result, rageMultiplier);
                break;
        }
    }

    /// <summary>적중을 기다리지 않고 장착 스킬의 쿨타임이 시작된 순간 응축을 저지한다.</summary>
    public void HandleSkillCast(SkillConfig config)
    {
        if (Waiting && Pattern.kind == CounterKind.ManaCharge && ManaChargeCounter.IsEquipped(config))
        {
            Resolve(CounterResult.Success);
        }
    }

    /// <summary>성공 여부를 확정한 뒤 추가 입력을 막고 결과 연출을 시작한다.</summary>
    private void Resolve(CounterResult result)
    {
        Result = result;
        if (Pattern.successSound != null && result is CounterResult.Success or CounterResult.Good or CounterResult.Perfect)
        {
            AudioManager.Instance?.PlaySoundEffect(Pattern.successSound);
        }
    }

    /// <summary>보스를 처치하거나 전장을 떠날 때 실패 효과 없이 입력과 연출을 중단한다.</summary>
    public void Cancel()
    {
        Pattern = null;
    }
}
