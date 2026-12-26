using System;

/// <summary>한 프로필의 각성 진행과 10단계에서 해금한 초월 상태를 기록한다.</summary>
[Serializable]
public struct SpiritAwakeningData
{
    public const int MaxGrade = 10; // 마지막 진화 이후에는 먹이 진행도를 쌓지 않는다.
    public int grade; // 0은 기본 정령이며 1부터 각성한 단계다.
    public int feedCount; // 현재 단계에 진입한 이후 먹인 정수 수량이다.
    public SpiritTranscendenceData transcendence; // 장착 조합과 위치별 증폭 단계다.

    public bool IsValid => grade >= 0 && grade <= MaxGrade && feedCount >= 0 &&
        (grade < MaxGrade ? transcendence.IsEmpty : feedCount == 0 && transcendence.IsValid);
}
