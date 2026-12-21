using System;
using BreakInfinity;
using UnityEngine;

/// <summary>전투 싱글톤을 만들지 않고 선택한 저장본의 용사 능력치와 유물 효과를 복원한다.</summary>
[Serializable]
internal sealed class LobbyProgress
{
    [SerializeField] private PlayerStats _player; // 전투와 같은 용사 설정으로 만든 로비 전용 스탯이다.
    [SerializeField] private RefinementConfig _refinement; // 재련 단계에 따른 공격 배율이다.
    [SerializeField] private BuffConfig _attackBuff; // 만료 전인 공격력 축복에만 적용할 배율이다.
    [SerializeField] private ArtifactCatalog _artifacts; // 게임 씬과 공유하는 유물 목록이다.
    private ArtifactEffectSummary _effects; // 현재 진행에 반영할 영구 효과다.
    private long _buffExpiresAt; // 현재 프로필의 공격력 축복 UTC 만료 시각이다.

    internal double AttackBuffSeconds => Math.Max(0d, (_buffExpiresAt - DateTime.UtcNow.Ticks) / (double)TimeSpan.TicksPerSecond);

    /// <summary>저장된 레벨과 재련, 유물을 전투와 같은 순서로 반영하고 축복의 만료 시각을 기억한다.</summary>
    internal void Restore(SaveData data)
    {
        if (_player.Attack == null)
        {
            _player.Initialize();
        }
        _player.RestoreLevels(data.playerStatDatas);
        _player.Attack.SetRefineMultiplier(_refinement.CalculateAttackMultiplier(data.refinementLevel));
        _effects = _artifacts.CalculateEffects(data);
        _player.Attack.SetArtifactMultiplier(1d + _effects.AttackPowerBonus);
        BuffData buff = data.buffDatas?.Find(entry => entry != null && entry.buffType == BuffType.AttackPower);
        _buffExpiresAt = buff?.expiresAtUtcTicks ?? 0;
    }

    /// <summary>공격력 축복의 남은 시간을 확인하고 전투 HUD와 같은 기본 탭 피해를 계산한다.</summary>
    internal BigDouble CalculateTapDamage()
    {
        _player.Attack.SetBuffMultiplier(AttackBuffSeconds > 0d ? _attackBuff.multiplier : 1f);
        return _player.CalculateTapDamage();
    }

    /// <summary>로비에 진입하기 전까지 누적한 시간만 기존 오프라인 공식에 전달한다.</summary>
    internal (BigDouble Gold, TimeSpan Duration) CalculateOfflineReward(SaveData data, DateTimeOffset enteredAt)
    {
        return OfflineRewardCalculator.Calculate(data.GetHighestReachedStage(),
            data.GetElapsedSinceLastSave(enteredAt), _player, _effects);
    }
}
