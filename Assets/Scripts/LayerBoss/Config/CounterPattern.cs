using UnityEngine;

public enum CounterKind
{
    SpiritChain,
    RageTheft,
    ManaCharge,
    Rift
}

/// <summary>공용 대응 패턴의 입력 시간과 성공·실패 효과를 정의한다.</summary>
[CreateAssetMenu(menuName = "LayerBoss/Counter")]
public sealed class CounterPattern : BossPattern
{
    public CounterKind kind; // 요구하는 대응 방식
    [Min(0.1f)] public float resultDuration = 0.85f; // 결과 표시 시간
    public DebuffPattern chainStatus; // 기존 정령 구속의 아이콘, 총 구속 시간과 해제 횟수
    [Min(1)] public int flameCount = 3; // 분노 강탈의 순차 터치 횟수
    [Range(0f, 1f)] public float minimumRage = 0.5f; // 강탈 예고가 가능한 분노 비율
    [Min(0f)] public float targetTime = 2.4f; // 원이 일치하는 시각
    [Min(0f)] public float perfectWindow = 0.15f; // 정확한 터치의 허용 오차
    [Min(0f)] public float goodWindow = 0.35f; // 일반 성공 허용 오차
    [Min(0f)] public float perfectDamage = 10f; // 정확한 터치의 평타 배수
    [Min(0f)] public float goodDamage = 5f; // 일반 성공의 평타 배수
    public Texture2D flameSheet; // 분노 강탈 7열 4행 불꽃 애니메이션
    public AudioClip tapSound; // 대응 입력이 인정된 순간의 소리
    public AudioClip successSound; // 저지나 파괴에 성공한 순간의 소리

    public bool IsConfigured => IsReady && duration > 0f && resultDuration > 0f && (kind switch
    {
        CounterKind.SpiritChain => chainStatus != null && chainStatus.kind == DebuffKind.SpiritChain
            && chainStatus.duration >= duration && chainStatus.chainHits > 0,
        CounterKind.RageTheft => flameCount > 0,
        CounterKind.ManaCharge => true,
        CounterKind.Rift => perfectWindow <= goodWindow && targetTime >= goodWindow && targetTime + goodWindow <= duration,
        _ => false
    });
}
