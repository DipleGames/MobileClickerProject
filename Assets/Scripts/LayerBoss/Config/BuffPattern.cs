using UnityEngine;

public enum BuffKind
{
    IronSkin = 1,
    AttackAbsorption = 2,
    Shield = 3,
    SoulFeast = 4,
    Purify = 5,
    Regeneration = 6,
    SkillResistance = 7,
    TimeRewind = 8,
    ReverseMana = 9
}

/// <summary>체력 구간을 통과할 때 보스 자신에게 적용하는 방어 또는 회복 효과다.</summary>
[CreateAssetMenu(menuName = "LayerBoss/Buff")]
public sealed class BuffPattern : BossPattern
{
    public BuffKind kind = BuffKind.Shield; // 보스가 얻을 효과
    [Min(1)] public int blockCount = 1; // 무효화할 용사 일반 공격 수
    [Range(0.1f, 10f)] public float rewindSeconds = 2f; // 시간 회귀가 참조할 과거 시점
    [Range(0f, 1f)] public float shieldLimit; // 역마력으로 채울 수 있는 보호막 상한
    public bool applyOnCast; // 시전 시작과 동시에 발동하는 보호막 등에 사용
}
