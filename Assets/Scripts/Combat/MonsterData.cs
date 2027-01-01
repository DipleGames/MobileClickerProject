using BreakInfinity;
using UnityEngine;
using System;

[Serializable]
public class MonsterData
{
    public AnimatorOverrideController monsterAOC;
    public int monsterID;
    public double monsterHP; // 에셋에 기록된 성장 전 기본 체력이다.
    private BigDouble? _maxHealth; // 스테이지와 보스 배율이 적용된 전투용 체력이다.
    public BigDouble MaxHealth
    {
        get => _maxHealth ?? monsterHP;
        set => _maxHealth = value;
    }
    public int DefensePercent { get; set; } // 이번 전투에서 용사 평타에 적용할 방어력(%)이다.
    public bool IsStationary { get; set; } // 광맥처럼 피격되어도 위치와 크기가 고정되는 전투 대상이다.
    public AudioClip ImpactSound { get; set; } // 이 대상의 직격 전용음이며 비어 있으면 기존 평타음을 사용한다.
    public AudioClip DefeatSound { get; set; } // 이 대상의 파괴음이며 비어 있으면 일반 또는 보스 처치음을 사용한다.
    public bool isBoss;
    public bool isDie;

}
