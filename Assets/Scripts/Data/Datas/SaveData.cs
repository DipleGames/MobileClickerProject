using UnityEngine;
using System.Collections.Generic;

public class SaveData
{
    public long saveRevision; // 실제 진행 변경 때만 증가하며 데이터와 함께 저장한다.
    public List<string> saveAncestors = new(); // 선후 관계를 증명하는 이전 Revision·내용 해시 목록이다.
    
    public int currentStage; // 현재 스테이지
    public double currentScore; // 현재 스코어
    public int currentAttackLevel; // 현재 공격력 레벨
    public int currentAbilityLevel; // 현재 주문력 레벨
    public int currentDropLevel; // 현재 드롭확률 레벨
    public int currentSpritAttackPowerLevel; // 현재 정령 공격력 레벨
    public int currentSpritAttackIntervalLevel; // 현재 정력 공격속도 레벨
    public string lastSaveTime; // 마지막 끌떄 시간

    public List<SkillData> skillDatas = new();
    public List<BuffData> buffDatas = new(); // 광고 축복의 종류와 UTC 만료 시각이다.
    public List<ArtifactData> artifactDatas = new();
    public ArtifactProgressData artifactProgressData = new();

    // 스킬 장착 정보 (슬롯 6개)
    public int[] equippedSkillIDs = { -1, -1, -1, -1, -1, -1 };

}
