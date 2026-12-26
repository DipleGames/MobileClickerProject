using UnityEngine;

/// <summary>한 번의 시전에 사용할 고정 설정이다. 발동 시간과 남은 효과는 도전마다 따로 관리한다.</summary>
public abstract class BossPattern : ScriptableObject
{
    public string displayName; // 예고와 효과 표시에 사용할 이름
    [Min(0.1f)] public float windup = 1.1f; // 상징물을 들거나 자세를 잡는 시간
    [Min(0.1f)] public float recovery = 0.55f; // 발동 후 대기 자세로 돌아오는 시간
    [Min(0f)] public float duration = 3f; // 효과 유지 시간, 즉발 효과는 사용하지 않는다.
    [Range(0f, 1f)] public float ratio; // 피해 감소율 또는 최대 체력 기준 효과 비율
    public AudioClip sound; // 효과가 발동할 때 재생할 소리

    public bool IsReady => !string.IsNullOrWhiteSpace(displayName) && windup > 0f && recovery > 0f;
}
