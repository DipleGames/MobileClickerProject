using System;
using System.Collections.Generic;
using BreakInfinity;
using UnityEngine;

/// <summary>전투 싱글톤 없이 선택한 저장본의 용사와 정령 능력치, 장착 스킬과 유물을 복원한다.</summary>
[Serializable]
internal sealed class LobbyProgress
{
    [SerializeField] private PlayerStats _player; // 전투와 같은 용사 설정으로 만든 로비 전용 스탯이다.
    [SerializeField] private SpiritStats _spirit; // 전투와 같은 정령 설정으로 저장 레벨을 복원한다.
    [SerializeField] private SpiritAwakeningEffectConfig _awakening; // 선택한 프로필의 각성 단계에 적용할 전투 공용 설정이다.
    [SerializeField] private SkillConfig[] _skills; // 저장된 장착 ID를 게임 씬과 동일한 스킬 설정에 연결한다.
    private readonly CombatPowerCalculator _calculator = new(); // 선택된 프로필의 표준 전투력을 계산한다.
    private readonly List<SkillRuntime> _equipped = new(6); // 선택된 프로필의 장착 스킬만 임시로 구성한다.
    internal BigDouble CombatPower { get; private set; }
    [SerializeField] private RefinementConfig _refinement; // 재련 단계에 따른 공격 배율이다.
    [SerializeField] private BuffConfig _attackBuff; // 만료 전인 공격력 축복에만 적용할 배율이다.
    [SerializeField] private ArtifactCatalog _artifacts; // 게임 씬과 공유하는 유물 목록이다.
    private ArtifactEffectSummary _effects; // 현재 진행에 반영할 영구 효과다.
    private long _buffExpiresAt; // 현재 프로필의 공격력 축복 UTC 만료 시각이다.

    internal double AttackBuffSeconds => _attackBuff != null
        ? BuffRuntime.GetRemainingSeconds(_buffExpiresAt, _attackBuff.durationSeconds) : 0d;

    /// <summary>각인·강화·재련·각성·초월·유물·장착 스킬로 전투력을 계산하고 축복은 탭 피해 표시에만 사용한다.</summary>
    internal void Restore(SaveData data)
    {
        if (_player.Attack == null)
        {
            _player.Initialize();
            _spirit.Initialize();
        }
        StatManager.ApplyImprints(data.rebirth, _player, _spirit);
        _player.RestoreLevels(data.playerStatDatas);
        _spirit.RestoreLevels(data.spiritStatDatas);
        _player.Attack.SetRefineMultiplier(_refinement.CalculateAttackMultiplier(data.refinementLevel));
        _effects = _artifacts.CalculateEffects(data);
        _player.Attack.SetArtifactMultiplier(1d + _effects.AttackPowerBonus);
        RestoreEquippedSkills(data);
        CombatPower = _calculator.Calculate(_player, _spirit, _refinement.CalculateAttackMultiplier(data.refinementLevel),
            _refinement.GetMaxRageMultiplier(data.refinementLevel), _effects, _equipped, _awakening, data.spiritAwakening.grade,
            SpiritTranscendenceRules.ResolveEquippedState(data.spiritAwakening.transcendence));
        BuffData buff = data.buffDatas?.Find(entry => entry != null && entry.buffType == BuffType.AttackPower);
        _buffExpiresAt = buff?.expiresAtUtcTicks ?? 0;
    }

    /// <summary>전투와 같은 장착 ID 변환을 거쳐 사용 가능한 공격·저주만 전투력에 반영한다.</summary>
    private void RestoreEquippedSkills(SaveData data)
    {
        _equipped.Clear();
        if (data.equippedSkillIDs == null)
        {
            return;
        }
        var saved = SkillSaveMapper.IndexSavedSkills(data.skillDatas);
        foreach (int slot in data.equippedSkillIDs)
        {
            int id = SkillSaveMapper.ResolveSavedSkillId(slot);
            if (!saved.TryGetValue(id, out SkillData skill) || !skill.isUnlocked)
            {
                continue;
            }
            foreach (SkillConfig config in _skills)
            {
                if (config != null && config.IsPlayable && config.skillID == id && config.skillEffect != null)
                {
                    _equipped.Add(new SkillRuntime(config, SkillSaveMapper.CreateSkillData(id, skill)));
                    saved.Remove(id);
                    break;
                }
            }
        }
    }

    /// <summary>공격력 축복의 남은 시간을 확인하고 전투 HUD와 같은 기본 탭 피해를 계산한다.</summary>
    internal BigDouble CalculateTapDamage()
    {
        _player.Attack.SetBuffMultiplier(AttackBuffSeconds > 0d ? _attackBuff.multiplier : 1f);
        return _player.CalculateTapDamage();
    }

    /// <summary>이번 회차의 정산 최고층과 로비 진입 전까지 누적한 시간으로 복귀 보상을 계산한다.</summary>
    internal (BigDouble Gold, TimeSpan Duration) CalculateOfflineReward(SaveData data, DateTimeOffset enteredAt)
    {
        return OfflineRewardCalculator.Calculate(data.rewardStage,
            data.GetElapsedSinceLastSave(enteredAt), _player, _effects);
    }
}
