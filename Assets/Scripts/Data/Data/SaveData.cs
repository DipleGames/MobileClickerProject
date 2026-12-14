using UnityEngine;
using System.Collections.Generic;

public class SaveData
{
    public const int CurrentVersion = 2; // 현재 기록하는 JSON 형식이다.
    public const int LegacyPlayerCount = 3; // 기존 해시에서 플레이어가 차지한 레벨 수다.
    public const int LegacySpiritCount = 2; // 기존 해시에서 정령이 차지한 레벨 수다.
    public int saveVersion = CurrentVersion; // 진행 Revision과 독립적인 저장 형식 버전이다.
    [System.NonSerialized] internal bool wasMigrated; // 원본 백업과 형식 교체가 필요한지 표시한다.

    public long saveRevision; // 실제 진행 변경 때만 증가하며 데이터와 함께 저장한다.
    public List<string> saveAncestors = new(); // 선후 관계를 증명하는 이전 Revision·내용 해시 목록이다.
    
    public int currentStage; // 현재 스테이지
    public double currentScore; // 현재 스코어
    public string lastSaveTime; // 마지막 끌떄 시간

    public List<StatSaveData> playerStatDatas = StatSaveData.CreateDefaults(LegacyPlayerCount); // 플레이어 강화 레벨이다.
    public List<StatSaveData> spiritStatDatas = StatSaveData.CreateDefaults(LegacySpiritCount); // 정령 강화 레벨이다.
    public List<SkillData> skillDatas = new();
    public List<BuffData> buffDatas = new(); // 광고 축복의 종류와 UTC 만료 시각이다.
    public List<ArtifactData> artifactDatas = new();
    public ArtifactProgressData artifactProgressData = new();
    public int refinementLevel;

    // 스킬 장착 정보 (슬롯 6개)
    public int[] equippedSkillIDs = { -1, -1, -1, -1, -1, -1 };

}
