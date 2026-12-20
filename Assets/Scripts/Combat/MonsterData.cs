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
    public bool isBoss;
    public bool isDie;

}
