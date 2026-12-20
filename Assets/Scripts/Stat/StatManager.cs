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

    /// <summary>두 그룹 모두 정상적으로 등록된 경우에만 레벨을 복원하고 저장을 허용한다.</summary>
    public void InitializeStats(SaveData data)
    {
        IsReady = false;
        if (!_registered)
        {
            throw new InvalidOperationException("스탯 등록이 불완전하여 게임 초기화와 저장을 중단했습니다.");
        }

        _player.RestoreLevels(data.playerStatDatas);
        _spirit.RestoreLevels(data.spiritStatDatas);
        IsReady = true;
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
