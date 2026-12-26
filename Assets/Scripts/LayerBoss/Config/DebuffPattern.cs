using UnityEngine;

public enum DebuffKind
{
    Stun = 1,
    Weakness = 2,
    CriticalSeal = 3,
    Silence = 4,
    ManaDisruption = 5,
    SpiritWeakness = 6,
    TimeDistortion = 7,
    SpiritChain = 8
}

/// <summary>모든 계층 보스가 주기적으로 용사 또는 정령에게 거는 효과다.</summary>
[CreateAssetMenu(menuName = "LayerBoss/Debuff")]
public sealed class DebuffPattern : BossPattern
{
    public DebuffKind kind = DebuffKind.Stun; // 아군에게 적용할 상태 이상
    public Sprite icon; // 전투 화면 왼쪽에 표시할 디버프 아이콘
    [TextArea(2, 4)] public string description; // 아이콘을 눌렀을 때 보여 줄 효과 설명
    [Min(1)] public int chainHits = 5; // 정령 구속을 직접 풀기 위한 터치 수

    /// <summary>설명 속 감소율과 사슬 해제 횟수를 전투에 쓰는 설정값으로 바꾼다.</summary>
    public string GetDescription()
    {
        if (string.IsNullOrWhiteSpace(description))
        {
            return string.Empty;
        }

        return description.Replace("{비율}", $"{ratio * 100f:0.##}%")
                          .Replace("{횟수}", Mathf.Max(1, chainHits).ToString());
    }
}
