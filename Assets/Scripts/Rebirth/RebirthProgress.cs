using System;

/// <summary>각인에 투자할 수 있는 네 가지 영구 강화다.</summary>
public enum Imprint
{
    Sword,
    Critical,
    Magic,
    Spirit
}

/// <summary>총 영혼석과 투자한 레벨로부터 현재 각인 효과와 잔여 포인트를 계산한다.</summary>
[Serializable]
public struct RebirthProgress
{
    public int count; // 완료한 환생 횟수다.
    public int bestStage; // 실제로 환생한 스테이지 중 최고 기록이다.
    public long totalStones; // 영혼의 각인 경험치로 전환한 누적 영혼석이다.

    public int sword; // 용사 공격력에 더할 레벨이다.
    public int critical; // 용사 치명타 피해에 더할 레벨이다.
    public int magic; // 주문력에 더할 레벨이다.
    public int spirit; // 정령 공격력에 더할 레벨이다.

    private static RebirthConfig Config => RebirthConfig.Current;
    public int MinimumStage => count == 0 ? Config.firstStage : Config.repeatStage;
    public int Level => Config.CalculateLevel(totalStones);
    public long RequiredStones => Config.GetRequiredStones(Level);
    public long Stones => totalStones - (long)Config.GetTotalCost(Level);
    public double BonusPercent => Config.CalculateBonus(bestStage, Level);
    public double DamageMultiplier => 1d + BonusPercent / 100d;

    public long Points
    {
        get
        {
            // 기본 1레벨의 포인트도 첫 환생을 마쳐야 사용할 수 있다.
            if (count == 0)
            {
                return 0;
            }

            long spent = GetSpentPoints(sword) + GetSpentPoints(critical)
                + GetSpentPoints(magic) + GetSpentPoints(spirit);
            // 출시 전 비용 조정으로 초과한 투자는 유지하고 부족분을 채울 때까지 추가 투자를 막는다.
            return Math.Max(0, Level - spent);
        }
    }

    /// <summary>완료한 구간의 포인트와 현재 구간에서 쓴 포인트를 합산한다.</summary>
    private static long GetSpentPoints(int level)
    {
        // 예를 들어 12레벨은 5회 × 1점, 5회 × 2점, 2회 × 3점이다.
        long completedSteps = level / Config.levelsPerStep;
        int levelsInCurrentStep = level % Config.levelsPerStep;
        long previousCost = Config.levelsPerStep * completedSteps * (completedSteps + 1) / 2;
        long currentCost = levelsInCurrentStep * (completedSteps + 1);
        return previousCost + currentCost;
    }

    /// <summary>첫 환생 전에는 빈 기록만 허용하고 이후에는 영혼석의 상하한과 투자 포인트를 검사한다.</summary>
    public bool IsValid()
    {
        if (count < 0 || totalStones < 0 || sword < 0 || critical < 0 || magic < 0 || spirit < 0)
        {
            return false;
        }
        if (count == 0)
        {
            bool hasNoImprints = sword == 0 && critical == 0 && magic == 0 && spirit == 0;
            return bestStage == 0 && totalStones == 0 && hasNoImprints;
        }

        if (bestStage < 1)
        {
            return false;
        }

        // 과거 보상과 투자 레벨은 현재 편집 중인 배율이나 비용으로 다시 판정하지 않는다.
        long minimum = RebirthConfig.CalculateReward(bestStage, RebirthConfig.MinRewardRate);
        long maximum = RebirthConfig.CalculateReward(bestStage, RebirthConfig.MaxRewardRate);
        if (totalStones < minimum + count - 1L || (totalStones - 1) / count >= maximum)
        {
            return false;
        }

        // 기본 요구량과 레벨당 추가량이 모두 1이고, 한 단계에 1점만 썼을 때가 최대 투자량이다.
        long invested = (long)sword + critical + magic + spirit;
        return invested <= int.MaxValue && (invested - 1) * (invested + 2) / 2 <= totalStones;
    }

    /// <summary>현재 설정에 따른 이번 환생의 영혼석을 계산한다.</summary>
    public static long GetReward(int stage)
    {
        return RebirthConfig.CalculateReward(stage, Config.stoneMultiplier);
    }

    /// <summary>보상 미리보기와 저장에 사용할 다음 회차 기록을 만들고, 환생할 수 없으면 원래 기록을 반환한다.</summary>
    public bool TryRebirth(int stage, out RebirthProgress next)
    {
        next = this;
        if (stage < MinimumStage || count == int.MaxValue)
        {
            return false;
        }

        long reward = GetReward(stage);
        if (totalStones > long.MaxValue - reward)
        {
            return false;
        }

        next.count++;
        next.bestStage = Math.Max(bestStage, stage);
        next.totalStones += reward;
        return true;
    }

    /// <summary>미투자 상태는 0, 첫 투자부터는 실제 추가 레벨을 반환한다.</summary>
    public int GetLevel(Imprint type)
    {
        return type switch
        {
            Imprint.Sword => sword,
            Imprint.Critical => critical,
            Imprint.Magic => magic,
            Imprint.Spirit => spirit,
            _ => throw new ArgumentOutOfRangeException(nameof(type))
        };
    }

    /// <summary>현재 개별 각인 레벨이 속한 비용 구간에서 다음 한 단계의 가격을 구한다.</summary>
    public int GetCost(Imprint type)
    {
        return 1 + GetLevel(type) / Config.levelsPerStep;
    }

    /// <summary>잔여 포인트가 충분한 경우 선택한 각인만 한 단계 올린다.</summary>
    public bool TryUpgrade(Imprint type)
    {
        if (Points < GetCost(type))
        {
            return false;
        }
        switch (type)
        {
            case Imprint.Sword:
                sword++;
                break;
            case Imprint.Critical:
                critical++;
                break;
            case Imprint.Magic:
                magic++;
                break;
            case Imprint.Spirit:
                spirit++;
                break;
        }
        return true;
    }
}
