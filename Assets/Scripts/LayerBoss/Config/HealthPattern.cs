using System;

public enum BuffMotion
{
    Guard,
    Burst
}

/// <summary>체력 조건과 고유 동작은 보스가 정하고 실제 효과는 버프 설정에서 가져온다.</summary>
[Serializable]
public sealed class HealthPattern
{
    [UnityEngine.Range(1, 99)] public int healthPercent = 70; // 발동할 남은 체력 백분율
    public BuffPattern buff; // 보스 자신에게 적용할 강화 효과
    public BuffMotion motion; // 해당 보스의 방어 또는 방출 동작

    public bool IsReady => healthPercent is > 0 and < 100 && buff != null && buff.IsReady;
}

/// <summary>등급에 따라 구성이 바뀌는 보스만 전용 패턴 목록을 교체한다.</summary>
[Serializable]
public sealed class RankedHealthPatterns
{
    public int monsterID; // 보스 순번이 바뀌어도 유지되는 원본 ID
    public HealthPattern[] patterns; // 비어 있으면 기본 목록 사용
}
