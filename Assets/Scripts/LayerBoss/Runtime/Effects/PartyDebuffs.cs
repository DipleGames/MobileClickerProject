using System.Collections.Generic;
using UnityEngine;

/// <summary>한 도전에서 용사와 정령에게 걸린 상태를 관리한다. 영구 스탯이나 남은 스킬 쿨타임은 바꾸지 않는다.</summary>
public sealed class PartyDebuffs
{
    private readonly Player _player; // 기절을 적용할 용사
    private readonly PlayerStats _stats; // 용사의 전투 중 공격력 보정
    private readonly List<(DebuffPattern pattern, float end)> _active = new(3); // 서로 겹칠 수 있는 디버프와 해제 시각
    private float _elapsed; // 보스 빙결과 무관한 아군 시간

    public int ChainHits { get; private set; } // 구속을 해제하기까지 남은 사슬 터치 수
    public bool IsSpiritBound => ChainHits > 0;
    public IReadOnlyList<(DebuffPattern pattern, float end)> Active => _active;
    public bool IsCriticalSealed => Find(DebuffKind.CriticalSeal) != null;
    public float SpiritDamageRate => 1f - (Find(DebuffKind.SpiritWeakness)?.ratio ?? 0f);
    public float SpiritSpeedRate => 1f - (Find(DebuffKind.TimeDistortion)?.ratio ?? 0f);
    public float CooldownRate => 1f - (Find(DebuffKind.ManaDisruption)?.ratio ?? 0f);
    public event System.Action Changed; // 상태가 추가되거나 해제될 때만 표시를 갱신한다.

    /// <summary>이번 전투에서 복원할 용사와 전투 스탯을 받는다.</summary>
    public PartyDebuffs(Player player, PlayerStats stats)
    {
        _player = player;
        _stats = stats;
    }

    /// <summary>같은 효과가 남아 있으면 중첩하지 않고 종료 시간을 갱신한다.</summary>
    public void Apply(DebuffPattern pattern)
    {
        int index = FindIndex(pattern.kind);
        if (index >= 0)
        {
            _active.RemoveAt(index);
        }
        _active.Add((pattern, _elapsed + pattern.duration));

        switch (pattern.kind)
        {
            case DebuffKind.Stun:
                _player.SetStunned(true);
                break;
            case DebuffKind.Weakness:
                _stats.SetAttackPenalty(pattern.ratio);
                break;
            case DebuffKind.SpiritChain:
                ChainHits = Mathf.Max(1, pattern.chainHits);
                break;
        }
        Changed?.Invoke();
    }

    /// <summary>빙결 중에는 대응 시간과 묶인 정령 구속만 정지하고 일반 디버프는 계속 만료한다.</summary>
    public void Tick(float deltaTime, float bossDelta)
    {
        _elapsed += deltaTime;
        for (int i = _active.Count - 1; i >= 0; i--)
        {
            var entry = _active[i];
            if (entry.pattern.kind == DebuffKind.SpiritChain)
            {
                _active[i] = (entry.pattern, entry.end + (deltaTime - bossDelta));
            }
            if (_elapsed >= _active[i].end)
            {
                RemoveAt(i);
                Changed?.Invoke();
            }
        }
    }

    /// <summary>사슬을 한 번씩 풀며 마지막 터치에서 바로 정령의 공격을 허용한다.</summary>
    public void HitChain()
    {
        if (!IsSpiritBound)
        {
            return;
        }

        ChainHits--;
        if (ChainHits == 0)
        {
            RemoveAt(FindIndex(DebuffKind.SpiritChain));
        }
        Changed?.Invoke();
    }

    /// <summary>침묵 중 용사의 장착 스킬 사용을 차단한다.</summary>
    public bool BlocksSkill()
    {
        return Find(DebuffKind.Silence) != null;
    }

    /// <summary>아이콘 테두리와 설명창이 함께 사용할 남은 시간을 아군 전투 시계에서 구한다.</summary>
    public float GetRemainingSeconds(int index)
    {
        return Mathf.Clamp(_active[index].end - _elapsed, 0f, _active[index].pattern.duration);
    }

    /// <summary>기절 연출에 필요한 경과 시간을 구한다.</summary>
    public float GetStunElapsed()
    {
        int index = FindIndex(DebuffKind.Stun);
        if (index < 0)
        {
            return -1f;
        }

        var stun = _active[index];
        return stun.pattern.duration - (stun.end - _elapsed);
    }

    /// <summary>현재 적용된 종류의 설정을 찾는다.</summary>
    public DebuffPattern Find(DebuffKind kind)
    {
        int index = FindIndex(kind);
        return index >= 0 ? _active[index].pattern : null;
    }

    /// <summary>해당 상태 이상이 없으면 -1을 반환한다.</summary>
    private int FindIndex(DebuffKind kind)
    {
        for (int i = 0; i < _active.Count; i++)
        {
            if (_active[i].pattern.kind == kind)
            {
                return i;
            }
        }
        return -1;
    }

    /// <summary>목록에서 상태를 빼고 외부에 적용했던 보정도 함께 복원한다.</summary>
    private void RemoveAt(int index)
    {
        DebuffKind kind = _active[index].pattern.kind;
        _active.RemoveAt(index);
        switch (kind)
        {
            case DebuffKind.Stun:
                if (_player != null)
                {
                    _player.SetStunned(false);
                }
                break;
            case DebuffKind.Weakness:
                _stats.SetAttackPenalty(0d);
                break;
            case DebuffKind.SpiritChain:
                ChainHits = 0;
                break;
        }
    }

    /// <summary>도전 종료 시 아직 만료되지 않은 효과까지 모두 해제한다.</summary>
    public void Clear()
    {
        for (int i = _active.Count - 1; i >= 0; i--)
        {
            RemoveAt(i);
        }
    }
}
