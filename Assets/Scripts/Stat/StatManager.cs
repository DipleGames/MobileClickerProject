using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>HUD와 강화 화면이 활성화되기 전에 게임 씬의 용사와 정령 스탯을 준비한다.</summary>
[DefaultExecutionOrder(-100)]
public sealed class StatManager : SingleTon<StatManager>
{
    [SerializeField] private PlayerStats _player; // 용사 설정과 현재 게임의 용사 스탯이다.
    [SerializeField] private SpiritStats _spirit; // 정령 설정과 현재 게임의 정령 스탯이다.
    private bool _registered; // 두 그룹의 필수 ID 등록이 끝났는지 나타낸다.

    public PlayerStats Player => _player;
    public SpiritStats Spirit => _spirit;
    public bool IsReady { get; private set; }
    public RebirthProgress Rebirth { get; private set; } // 현재 저장이 확정된 환생 기록과 각인이다.

    /// <summary>대표 인스턴스에서 두 그룹의 스탯을 한 번 생성한다.</summary>
    protected override void Awake()
    {
        base.Awake();
        if (Instance != this)
        {
            return;
        }

        _player.Initialize();
        _spirit.Initialize();
        _registered = true;
    }

    /// <summary>두 그룹의 각인과 일반 강화 레벨을 복원한 뒤 저장을 허용한다.</summary>
    public void InitializeStats(SaveData data)
    {
        IsReady = false;
        if (!_registered)
        {
            throw new InvalidOperationException("스탯 등록이 불완전하여 게임 초기화와 저장을 중단했습니다.");
        }

        ApplyRebirth(data.rebirth);
        _player.RestoreLevels(data.playerStatDatas);
        _spirit.RestoreLevels(data.spiritStatDatas);
        IsReady = true;
    }

    /// <summary>공통 최종 피해 배율과 개별 스탯의 영구 레벨을 저장된 각인에 맞춘다.</summary>
    internal void ApplyRebirth(RebirthProgress progress)
    {
        Rebirth = progress;
        ApplyImprints(progress, _player, _spirit);
    }

    /// <summary>전투와 로비의 독립된 스탯에 같은 배율과 추가 레벨을 반영한다.</summary>
    internal static void ApplyImprints(RebirthProgress progress, PlayerStats player, SpiritStats spirit)
    {
        player.FinalDamageMultiplier = progress.DamageMultiplier;
        player.Attack.SetImprintLevel(progress.sword);
        player.CriticalDamage.SetImprintLevel(progress.critical);
        player.Ability.SetImprintLevel(progress.magic);
        spirit.Attack.SetImprintLevel(progress.spirit);
    }

    /// <summary>용사의 저장용 레벨 목록을 반환한다.</summary>
    public List<StatSaveData> GetPlayerStatSaveData()
    {
        return _player.GetSaveData();
    }

    /// <summary>정령의 저장용 레벨 목록을 반환한다.</summary>
    public List<StatSaveData> GetSpiritStatSaveData()
    {
        return _spirit.GetSaveData();
    }
}
