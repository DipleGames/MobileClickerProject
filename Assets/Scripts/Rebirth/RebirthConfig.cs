using System;
using UnityEngine;

/// <summary>게임과 밸런스 편집기가 같은 환생 조건과 성장 공식을 사용한다.</summary>
public sealed class RebirthConfig : ScriptableObject
{
    public const double MinRewardRate = 0.01d; // 이전 설정에서 획득할 수 있었던 최소 배율이다.
    public const double MaxRewardRate = 100d; // 저장 기록을 검사할 때도 적용할 최대 배율이다.
    public const int MaxPointsPerLevel = 5; // 설정 변경 후에도 투자 기록을 인정할 레벨당 최대 포인트다.
    private static RebirthConfig _current; // 실제 게임에서 사용할 설정이다.

    [Min(1)] public int firstStage = 100; // 첫 환생에 필요한 층이다.
    [Min(1)] public int repeatStage = StageProgression.StagesPerLayer + 1; // 반복 환생은 기본적으로 1계층 돌파 직후부터 가능하다.
    [Range(0.01f, 100f)] public double stoneMultiplier = 1d; // 층과 계층에 곱하는 영혼석 배율이다.
    [Min(1)] public int baseStones = 50; // 각인 레벨과 무관한 기본 요구량이다.
    [Min(1)] public int stonesPerLevel = 50; // 각인 레벨마다 추가되는 요구량이다.
    [Min(0)] public double damageCoefficient = 1d; // 직전 생 최고층과 각인 레벨에 곱하는 최종 피해 증가율이다.
    [Range(1, MaxPointsPerLevel)] public int pointsPerLevel = 4; // 영혼의 각인 한 레벨당 지급하는 분배 포인트다.
    [Min(1)] public int levelsPerStep = 5; // 개별 각인에 필요한 포인트가 하나씩 오르는 주기다.

    public static RebirthConfig Current
    {
        get
        {
            if (_current == null)
            {
                _current = Resources.Load<RebirthConfig>("RebirthBalance");
            }
            return _current;
        }
    }

    /// <summary>도달한 층과 계층에 배율을 적용하고 소수점 이하는 버린다.</summary>
    public static long CalculateReward(int stage, double multiplier)
    {
        if (stage < 1)
        {
            return 0;
        }
        int layer = StageProgression.GetClearedLayerCount(stage) + 1;
        return Math.Max(1L, (long)((decimal)stage * layer * (decimal)multiplier));
    }

    /// <summary>첫 환생 후 기본 1레벨을 포함해 영혼의 각인 레벨로 얻은 총 분배 포인트를 계산한다.</summary>
    public long GetTotalPoints(int level)
    {
        return (long)level * pointsPerLevel;
    }

    /// <summary>현재 레벨에서 다음 레벨까지 필요한 영혼석을 계산한다.</summary>
    public long GetRequiredStones(int level)
    {
        return baseStones + (long)stonesPerLevel * level;
    }

    /// <summary>1레벨부터 목표 직전까지의 요구량을 합산한다. 경계 비교 전에는 long으로 줄이지 않는다.</summary>
    public decimal GetTotalCost(int level)
    {
        return (level - 1m) * (2m * baseStones + (decimal)stonesPerLevel * level) / 2m;
    }

    /// <summary>누적 비용의 이차식을 풀고 큰 정수 경계에서 반올림으로 높아진 레벨을 보정한다.</summary>
    public int CalculateLevel(long stones)
    {
        double linear = 2d * baseStones + stonesPerLevel;
        double root = Math.Sqrt(linear * linear + 8d * stonesPerLevel * stones);
        int level = (int)Math.Min(int.MaxValue, 1d + 4d * stones / (root + linear));
        if (GetTotalCost(level) > stones)
        {
            return level - 1;
        }
        return level < int.MaxValue && GetTotalCost(level + 1) <= stones ? level + 1 : level;
    }

    /// <summary>직전 생 최고층과 영혼의 각인 레벨로 공통 최종 데미지 증가율을 계산한다.</summary>
    public double CalculateBonus(int bestStage, int level)
    {
        return (long)bestStage * level * damageCoefficient;
    }
}
