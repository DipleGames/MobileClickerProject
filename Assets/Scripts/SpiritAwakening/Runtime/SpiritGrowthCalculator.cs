using System;

public enum SpiritFeedResult
{
    Progress,
    EarlyEvolution,
    GuaranteedEvolution
}

/// <summary>먹이 한 개의 확률과 성장 결과를 인벤토리 및 연출과 독립적으로 계산한다.</summary>
public static class SpiritGrowthCalculator
{
    /// <summary>마지막 한 번은 확정이므로 천장 이전 시도 횟수로 한 번의 즉시 진화 확률을 역산한다.</summary>
    public static double CalculateEvolutionChance(int threshold, double earlyProbability)
    {
        return threshold <= 1 ? 0d : 1d - Math.Pow(1d - earlyProbability, 1d / (threshold - 1));
    }

    /// <summary>저장 후보의 진행도에 한 개만 반영하고 천장을 먼저 판정한다. 진화하면 다음 단계의 진행도를 비운다.</summary>
    internal static SpiritFeedResult ApplyFeed(ref SpiritAwakeningData progress, int threshold, double chance, double roll)
    {
        bool guaranteed = progress.feedCount >= threshold - 1;
        if (!guaranteed && chance < 1d && roll >= chance)
        {
            progress.feedCount++;
            return SpiritFeedResult.Progress;
        }

        progress.grade++;
        progress.feedCount = 0;
        return guaranteed ? SpiritFeedResult.GuaranteedEvolution : SpiritFeedResult.EarlyEvolution;
    }
}
