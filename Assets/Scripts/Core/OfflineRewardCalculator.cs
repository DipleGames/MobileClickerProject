using System;
using System.Globalization;

/// <summary>저장된 진행과 영구 성장 수치로 복귀 시 지급할 골드를 계산한다.</summary>
public static class OfflineRewardCalculator
{
    private const int TapIntervalSeconds = 10; // 가상 탭 한 번에 필요한 오프라인 시간이다.
    public static readonly TimeSpan MaxDuration = TimeSpan.FromHours(12); // 한 번에 인정하는 최대 누적 시간이다.

    /// <summary>첫 스테이지를 통과한 계정에 완전한 탭 횟수만큼의 드롭 기댓값과 적용 시간을 반환한다.</summary>
    public static (double Gold, TimeSpan Duration) Calculate(
        SaveData data, PlayerStats player, ArtifactEffectSummary artifacts, DateTimeOffset now)
    {
        int highestStage = Math.Max(data.currentStage, data.artifactProgressData?.highestStage ?? 0);
        if (highestStage < 2)
        {
            return default;
        }

        if (!DateTimeOffset.TryParse(data.lastSaveTime, CultureInfo.InvariantCulture,
            DateTimeStyles.AssumeUniversal, out DateTimeOffset savedAt) || savedAt >= now)
        {
            return default;
        }

        TimeSpan elapsed = now - savedAt;
        long seconds = Math.Min(elapsed.Ticks, MaxDuration.Ticks) / TimeSpan.TicksPerSecond;
        long taps = seconds / TapIntervalSeconds;
        if (taps == 0)
        {
            return default;
        }

        double damage = DamageCalculator.CalculateBasicAttackDamage(player.Attack.UnbuffedValue);
        double dropChance = player.DropChance.UpgradedValue / 100;
        double expectedGold = taps * damage * dropChance * (1 + artifacts.GoldGainBonus);
        double gold = Math.Floor(expectedGold * (1 + artifacts.OfflineRewardBonus));
        if (gold <= 0 || double.IsNaN(gold) || double.IsInfinity(data.currentScore + gold))
        {
            return default;
        }

        return (gold, TimeSpan.FromSeconds(taps * TapIntervalSeconds));
    }
}
