using BreakInfinity;
using System;

/// <summary>저장된 진행과 영구 성장 수치로 복귀 시 지급할 골드를 계산한다.</summary>
public static class OfflineRewardCalculator
{
    private const int TapIntervalSeconds = 10; // 가상 탭 한 번에 필요한 오프라인 시간이다.
    public static readonly TimeSpan MaxDuration = TimeSpan.FromHours(12); // 한 번에 인정하는 최대 누적 시간이다.

    /// <summary>최대 12시간의 가상 탭에 최고 도달 기록의 골드와 축복을 제외한 드롭 확률을 비율로 바꿔 적용한다.</summary>
    public static (BigDouble Gold, TimeSpan Duration) Calculate(
        int highestStage, TimeSpan elapsed, PlayerStats player, ArtifactEffectSummary artifacts)
    {
        if (highestStage < 2 || elapsed <= TimeSpan.Zero)
        {
            return default;
        }

        long seconds = Math.Min(elapsed.Ticks, MaxDuration.Ticks) / TimeSpan.TicksPerSecond;
        long taps = seconds / TapIntervalSeconds;
        if (taps == 0)
        {
            return default;
        }

        double dropChance = Probability.ToRatio(player.DropChance.UpgradedValue.ToDouble());
        BigDouble baseGold = player.GoldScaling.CalculateGold(highestStage);
        BigDouble expectedGold = taps * baseGold * dropChance * (1 + artifacts.GoldGainBonus);
        BigDouble gold = BigDouble.Floor(expectedGold * (1 + artifacts.OfflineRewardBonus));
        if (gold <= 0 || BigDouble.IsNaN(gold) || BigDouble.IsInfinity(gold))
        {
            return default;
        }

        return (gold, TimeSpan.FromSeconds(taps * TapIntervalSeconds));
    }
}
