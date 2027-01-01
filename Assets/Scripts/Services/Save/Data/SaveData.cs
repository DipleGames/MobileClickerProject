using System;
using System.Collections.Generic;
using System.Globalization;
using BreakInfinity;

public class SaveData
{
    public const int CurrentVersion = 16; // V16부터 역대 최고층을 유물 진행도와 분리해 저장한다.
    public const long NoRewardBaseline = -1; // 첫 동기화 전 새 프로필에는 인정할 오프라인 구간이 없다.
    public const int LegacyPlayerCount = 3; // 기존 해시에서 플레이어가 차지한 레벨 수다.
    public const int LegacySpiritCount = 2; // 기존 해시에서 정령이 차지한 레벨 수다.
    private const long MaxGoldExponent = 9_000_000_000_000_000L; // BreakInfinity가 지원하는 골드 지수 상한이다.
    public int saveVersion = CurrentVersion; // 진행 Revision과 독립적인 저장 형식 버전이다.
    [System.NonSerialized] internal bool wasMigrated; // 원본 백업과 형식 교체가 필요한지 표시한다.

    public long saveRevision; // 실제 진행 변경 때만 증가하며 데이터와 함께 저장한다.
    public List<string> saveAncestors = new(); // 선후 관계를 증명하는 이전 Revision·내용 해시 목록이다.
    
    public int currentStage; // 현재 스테이지
    public int highestStage; // 모든 환생 회차를 통틀어 도달한 최고층이다.
    public int rewardStage = 1; // 이번 환생 회차의 최고 도달 층으로 전투 골드와 복귀 보상을 정산한다.
    public double currentScore; // 일반 금액은 기존 잔액 그대로, 초대형 금액은 가수만 기록한다.
    public long currentScoreExponent; // 일반 금액은 0이며 큰 금액에만 10의 지수를 사용한다.
    public string lastSaveTime; // 마지막 저장 시각이다.
    public long deferredRewardStartUtcTicks; // 0이면 마지막 저장 시각, 양수면 접속 시간을 제외한 복귀 기준, -1이면 기준 미확정이다.

    public List<StatSaveData> playerStatDatas = StatSaveData.CreateDefaults(LegacyPlayerCount); // 플레이어 강화 레벨이다.
    public List<StatSaveData> spiritStatDatas = StatSaveData.CreateDefaults(LegacySpiritCount); // 정령 강화 레벨이다.
    public List<SkillData> skillDatas = new();
    public List<BuffData> buffDatas = new(); // 광고 축복의 종류와 UTC 만료 시각이다.
    public List<ArtifactData> artifactDatas = new();
    public ArtifactProgressData artifactProgressData = new();
    public int refinementLevel;
    public SpiritAwakeningData spiritAwakening; // 새 프로필은 기본 정령 0단계와 먹이 0개로 시작한다.
    public List<ItemSaveData> itemDatas = new(); // 설정이 없는 아이템도 ID와 수량을 보존한다.
    public int lastAttendanceDay; // 마지막 수령일의 한국 날짜를 일수로 기록하며 0은 미수령이다.
    public int attendanceClaimedDays; // V4·V5 진행 비교를 위해 보존하고 첫 요일별 수령 때 비우는 누적 일차다.
    public int attendanceWeekMask; // 마지막 수령일이 속한 주의 월요일부터 일요일을 비트 0~6에 기록한다.
    public List<int> claimedMailIds = new(); // 선택한 프로필에서 보상을 받은 우편 고유 번호다.

    public List<DungeonEntryData> dungeonEntries = new(); // 입장한 적이 있는 던전만 고유 번호별로 기록한다.

    // 스킬 장착 정보 (슬롯 6개)
    public int[] equippedSkillIDs = { -1, -1, -1, -1, -1, -1 };

    public RebirthProgress rebirth; // 첫 환생 전에는 기본값이며 영혼의 각인은 1레벨이다.
    public TutorialProgress tutorialProgress = TutorialProgress.Active; // 신규·초기화 프로필만 안내를 시작한다.

    public BigDouble Gold => new BigDouble(currentScore, currentScoreExponent);

    /// <summary>구버전의 계층 승리 직후 저장처럼 복귀 층이 기록보다 앞서면 그 층까지 도달한 것으로 본다.</summary>
    public int GetHighestReachedStage()
    {
        return Math.Max(currentStage, highestStage);
    }

    /// <summary>새 프로필과 진행 초기화는 시간을 확인한 경우에만 복귀 보상의 기준을 만든다.</summary>
    internal void SetInitialSaveTime(DateTimeOffset now, bool synchronized)
    {
        lastSaveTime = now.UtcDateTime.ToString("O");
        deferredRewardStartUtcTicks = synchronized ? 0 : NoRewardBaseline;
    }

    /// <summary>미정산 구간을 우선하고 기존 저장본은 마지막 저장 시각을 UTC 기준으로 읽는다.</summary>
    internal long GetRewardStartTicks()
    {
        if (deferredRewardStartUtcTicks != 0)
        {
            return deferredRewardStartUtcTicks;
        }
        return DateTimeOffset.TryParse(lastSaveTime, CultureInfo.InvariantCulture,
            DateTimeStyles.AssumeUniversal, out DateTimeOffset savedAt) ? savedAt.UtcDateTime.Ticks : NoRewardBaseline;
    }

    /// <summary>확인된 로비 진입 시각에서 복귀 기준을 빼고 기준이 없거나 미래라면 0초를 반환한다.</summary>
    public TimeSpan GetElapsedSinceLastSave(DateTimeOffset now)
    {
        long start = GetRewardStartTicks();
        return start <= 0 ? TimeSpan.Zero : TimeSpan.FromTicks(Math.Max(0L, now.UtcDateTime.Ticks - start));
    }

    /// <summary>바뀌지 않은 잔액은 원본을 유지하고 double 범위를 넘는 금액만 가수와 지수로 나눈다.</summary>
    public void SetGold(BigDouble value, double previousAmount = 0)
    {
        if (value.Exponent > 308 || (value.Exponent == 308 && value.Mantissa > double.MaxValue / 1e308))
        {
            currentScore = value.Mantissa;
            currentScoreExponent = value.Exponent;
            return;
        }

        currentScoreExponent = 0;
        if (value == previousAmount)
        {
            currentScore = previousAmount;
            return;
        }

        // 정수로 되돌려도 같은 BigDouble일 때만 변환 오차를 제거한다.
        double amount = value.Exponent < 0 ? value.ToDouble() : value.Mantissa * System.Math.Pow(10d, value.Exponent);
        double rounded = System.Math.Round(amount);
        currentScore = value == rounded ? rounded : amount;
    }

    /// <summary>일반 잔액의 범위와 큰 금액의 가수 및 지수 범위를 검사한다.</summary>
    internal bool HasValidGold()
    {
        if (currentScoreExponent == 0)
        {
            return currentScore >= 0 && currentScore <= double.MaxValue;
        }

        return currentScoreExponent >= 308 && currentScoreExponent <= MaxGoldExponent &&
            currentScore >= 1 && currentScore < 10;
    }
}
