using System;
using System.Collections.Generic;
using UnityEngine;

public class BuffManager : SingleTon<BuffManager>
{
    [SerializeField] private List<BuffConfig> _buffConfigs = new(); // 광고 보상 축복 설정이다.
    private readonly Dictionary<BuffType, BuffRuntime> _buffs = new(); // 종류별 런타임 상태다.
    public IReadOnlyList<BuffConfig> BuffConfigs => _buffConfigs;
    public event Action OnBuffChanged; // 축복 적용과 만료 알림이다.

    /// <summary>전투 시작 시 모든 축복이 공유하는 보상형 광고를 준비한다.</summary>
    private void Start()
    {
        AdManager.Instance?.PrepareRewardedAd(RewardedPlacement.Blessing);
    }

    /// <summary>
    /// 저장된 만료 시각을 복원하고 유효한 축복의 능력치를 적용한다.
    /// </summary>
    public void InitializeBuffs(List<BuffData> savedBuffs)
    {
        _buffs.Clear();
        foreach (BuffConfig config in _buffConfigs)
        {
            BuffData saved = savedBuffs?.Find(data => data != null && data.buffType == config.buffType);
            _buffs[config.buffType] = new BuffRuntime(config, saved?.expiresAtUtcTicks ?? 0);
        }
        ApplyBuffMultipliers();
        OnBuffChanged?.Invoke();
    }

    /// <summary>
    /// 광고 보상 축복을 적용하고 플레이어 모션과 효과음을 재생한 뒤 저장을 요청한다.
    /// </summary>
    public bool TryActivateBuff(BuffType buffType)
    {
        BuffRuntime buff = GetBuff(buffType);
        if (buff == null || buff.IsActive)
        {
            return false;
        }
        buff.Activate();
        ApplyBuffMultipliers();
        Player.Instance?.PlayBuffAnimation();
        AudioManager.Instance?.PlaySoundEffect(SoundEffectId.RewardClaim);
        OnBuffChanged?.Invoke();
        SaveDataChanges.Notify();
        return true;
    }

    /// <summary>
    /// 지정한 축복의 런타임을 반환한다.
    /// </summary>
    public BuffRuntime GetBuff(BuffType buffType)
    {
        return _buffs.TryGetValue(buffType, out BuffRuntime buff) ? buff : null;
    }

    /// <summary>
    /// 활성 축복의 배율 또는 기본 배율을 반환한다.
    /// </summary>
    public float GetMultiplier(BuffType buffType)
    {
        BuffRuntime buff = GetBuff(buffType);
        return buff != null && buff.IsActive ? buff.Config.multiplier : 1f;
    }

    /// <summary>
    /// 활성 축복만 저장용 데이터로 복제한다.
    /// </summary>
    public List<BuffData> GetBuffSaveData()
    {
        List<BuffData> result = new();
        foreach (BuffRuntime buff in _buffs.Values)
        {
            if (buff.IsActive)
            {
                result.Add(buff.GetSaveData());
            }
        }
        return result;
    }

    /// <summary>
    /// 실제 시각으로 만료를 감지하고 능력치와 저장을 갱신한다.
    /// </summary>
    private void Update()
    {
        bool expired = false;
        foreach (BuffRuntime buff in _buffs.Values)
        {
            if (buff.ExpiresAtUtcTicks != 0 && !buff.IsActive)
            {
                buff.ClearExpiration();
                expired = true;
            }
        }
        if (expired)
        {
            ApplyBuffMultipliers();
            OnBuffChanged?.Invoke();
            SaveDataChanges.Notify();
        }
    }

    /// <summary>
    /// 용사와 정령의 축복 배율을 갱신하고 골드 획득량은 드롭 매니저에 적용한다.
    /// </summary>
    private void ApplyBuffMultipliers()
    {
        StatManager stats = StatManager.Instance;
        stats.Player.Attack.SetBuffMultiplier(GetMultiplier(BuffType.AttackPower));
        stats.Spirit.Attack.SetBuffMultiplier(GetMultiplier(BuffType.SpiritAttackPower));
        stats.Spirit.AttackInterval.SetBuffMultiplier(GetMultiplier(BuffType.SpiritAttackSpeed));
        DropManager.Instance.SetBuffGoldMultiplier(GetMultiplier(BuffType.GoldAmount));
        stats.Player.DropChance.SetBuffMultiplier(GetMultiplier(BuffType.GoldDropProbability));
    }
}
