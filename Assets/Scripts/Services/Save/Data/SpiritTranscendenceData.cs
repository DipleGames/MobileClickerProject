using System;

/// <summary>세 효과의 고정 ID만 보관한다. 모두 0이면 비어 있는 조합이다.</summary>
[Serializable]
public struct SpiritOptionSet
{
    public int leftId; // 왼쪽 보조 효과 ID다.
    public int abilityId; // 중앙 고유 효과 설정의 ID다.
    public int rightId; // 오른쪽 보조 효과 ID다.

    public bool IsEmpty => leftId == 0 && abilityId == 0 && rightId == 0;
    public bool IsComplete => abilityId > 0 && SpiritTranscendenceRules.IsValidPair(leftId, rightId);
}

/// <summary>조합 교체와 무관하게 세 위치별 증폭 단계를 유지한다.</summary>
[Serializable]
public struct SpiritTranscendenceData
{
    public SpiritOptionSet equipped; // 확정되어 전투에 적용되는 조합이다.
    public SpiritOptionSet candidate; // 기존 V11 뽑기 결과를 복원하는 호환 필드다. 새 뽑기에서는 비워 둔다.
    public int leftLevel; // 왼쪽 슬롯의 증폭 성공 횟수다.
    public int abilityLevel; // 중앙 슬롯의 증폭 성공 횟수다.
    public int rightLevel; // 오른쪽 슬롯의 증폭 성공 횟수다.

    public bool IsEmpty => equipped.IsEmpty && candidate.IsEmpty && leftLevel == 0 && abilityLevel == 0 && rightLevel == 0;
    public bool IsValid => (candidate.IsEmpty || candidate.IsComplete) &&
        (equipped.IsEmpty ? leftLevel == 0 && abilityLevel == 0 && rightLevel == 0 :
            equipped.IsComplete && leftLevel >= 0 && abilityLevel >= 0 && rightLevel >= 0);

    /// <summary>패널의 왼쪽부터 순서대로 증폭 단계를 읽고 잘못된 위치는 거부한다.</summary>
    internal int GetLevel(int slot)
    {
        return slot switch
        {
            0 => leftLevel,
            1 => abilityLevel,
            2 => rightLevel,
            _ => -1
        };
    }
}
