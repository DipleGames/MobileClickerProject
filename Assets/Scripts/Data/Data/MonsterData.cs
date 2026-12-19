using UnityEngine;
using System;

[Serializable]
public class MonsterData
{
    public AnimatorOverrideController monsterAOC;
    public int monsterID;
    public double monsterHP; // 설정에서는 기본 체력, 생성한 몬스터에서는 최종 최대 체력이다.
    public bool isBoss;
    public bool isDie;

}
