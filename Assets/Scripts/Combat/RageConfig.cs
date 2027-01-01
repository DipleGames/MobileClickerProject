using UnityEngine;

/// <summary>실제 전투와 전투력 계산이 공유하는 분노 연타 판정과 게이지 증감량이다.</summary>
[CreateAssetMenu(fileName = "RageConfig", menuName = "Config/Player/RageConfig")]
public sealed class RageConfig : ScriptableObject
{
    [SerializeField, Min(0.01f)] private float _fastClickInterval = 0.18f; // 빠른 터치로 판정할 최대 간격(초)이다.
    [SerializeField, Min(0f)] private double _gaugeIncreasePerFastClick = 0.03d; // 빠른 터치 1회당 게이지 증가량이다.
    [SerializeField, Min(0f)] private double _gaugeDecayPerSecond = 0.1d; // 전투 중 초당 게이지 감소량이다.

    internal double DecayPerSecond => _gaugeDecayPerSecond;

    /// <summary>직전 공격과의 간격이 연타 기준 이내일 때만 충전량을 반환한다.</summary>
    internal double GetCharge(float elapsed)
    {
        return elapsed <= _fastClickInterval ? _gaugeIncreasePerFastClick : 0d;
    }
}
