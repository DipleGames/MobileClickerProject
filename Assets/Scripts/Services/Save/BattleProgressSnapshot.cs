using BreakInfinity;

/// <summary>현재 전투 상태와 프로필의 진행 기록을 저장용 복사본에 모은다.</summary>
internal static class BattleProgressSnapshot
{
    /// <summary>스탯 복원이 끝난 전투의 복귀 층, 성장 상태, 아이템과 미정산 골드를 기록한다.</summary>
    internal static SaveData Capture(TutorialProgress tutorialProgress, OfflineRewardWindow offlineWindow,
        DungeonEntryLedger dungeonEntries, double previousGold)
    {
        StatManager stats = StatManager.Instance;
        if (stats == null || !stats.IsReady)
        {
            SaveDiagnostics.Warn("스탯 복원이 완료되지 않아 진행 저장을 중단했습니다.");
            return null;
        }

        StageManager stage = StageManager.Instance;
        SaveData data = new SaveData
        {
            currentStage = stage.ResumeStage,
            highestStage = stage.HighestReachedStage,
            rewardStage = stage.RewardStage,
            rebirth = stats.Rebirth,
            tutorialProgress = tutorialProgress,
            playerStatDatas = stats.GetPlayerStatSaveData(),
            spiritStatDatas = stats.GetSpiritStatSaveData(),
            lastSaveTime = GameTimeService.UtcNow.UtcDateTime.ToString("O"),
            deferredRewardStartUtcTicks = offlineWindow.GetDeferredStartTicks(GameTimeService.Realtime, GameTimeService.IsSynchronized),
            skillDatas = SkillManager.Instance.GetSkillSaveData(),
            buffDatas = BuffManager.Instance.GetBuffSaveData(),
            artifactDatas = ArtifactManager.Instance.GetArtifactSaveData(),
            artifactProgressData = ArtifactProgressTracker.Instance.GetSaveData(),
            refinementLevel = RefinementManager.Instance.CurrentLevel,
            spiritAwakening = GameManager.Instance.Awakening.GetSaveData(),
            dungeonEntries = dungeonEntries.CopyEntries(),
            equippedSkillIDs = SkillLoadout.Instance.GetEquippedSkillIds(),
            itemDatas = GameManager.Instance.Inventory.GetSaveData()
        };

        SetProgressGold(data, GoldManager.Instance.CurrentGold, previousGold);
        return data;
    }

    /// <summary>재접속 시 샌드백은 사라지므로 바닥 골드를 지갑에 넣지 않고 저장 잔액에만 포함한다.</summary>
    internal static void SetProgressGold(SaveData data, BigDouble wallet, double previousGold)
    {
        if (StageManager.Instance.IsTraining)
        {
            wallet += DropManager.Instance.PendingGold;
        }
        data.SetGold(wallet, previousGold);
    }
}
