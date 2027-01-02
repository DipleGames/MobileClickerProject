using UnityEngine;

/// <summary>던전 설정과 전투 진입점을 연결한다. 선택 팝업은 던전 종류별 규칙을 알 필요가 없다.</summary>
public abstract class DungeonEncounter : MonoBehaviour
{
    [SerializeField] private DungeonConfig _config; // 이 전투에 연결한 목록 설정이다.

    private KoreaCalendar? _enteredAt; // 정상 종료 전에는 입장 시점만 메모리에 보관하며 저장본에는 반영하지 않는다.

    public DungeonConfig Config => _config;

    /// <summary>입장 배지와 실제 입장에서 도전 중인지, 저장 확인이 끝났는지와 사용 가능한 횟수를 함께 판정한다.</summary>
    internal bool CanStartAttempt(KoreaCalendar now)
    {
        SaveManager save = SaveManager.Instance;
        return !_enteredAt.HasValue && !save.CloudSaveService.BlocksProgressChanges &&
            save.DungeonEntries.GetRemainingEntries(Config, now) > 0;
    }

    /// <summary>암전 시점에 마지막으로 확인된 날짜의 잔여 횟수를 다시 검사하고 입장일을 정산까지 유지한다.</summary>
    public bool TryEnter()
    {
        KoreaCalendar now = GameTimeService.Calendar;
        if (!CanStartAttempt(now))
        {
            return false;
        }

        _enteredAt = now;
        if (TryStartEncounter())
        {
            return true;
        }
        _enteredAt = null;
        return false;
    }

    /// <summary>각 던전의 전투 대상과 규칙을 준비하고 실제 전투를 시작한다.</summary>
    protected abstract bool TryStartEncounter();

    /// <summary>보상 지급과 같은 저장 후보에 던전별 누적 기록을 반영한다.</summary>
    protected virtual bool TryRecordReward(SaveData data, int amount)
    {
        return true;
    }

    /// <summary>첫 종료 요청에서만 입장 시점의 횟수와 완료한 보상을 함께 정산한다.</summary>
    protected bool TrySettleEncounter(int amount, out SaveData saved)
    {
        saved = null;
        if (!_enteredAt.HasValue)
        {
            return false;
        }

        KoreaCalendar enteredAt = _enteredAt.Value;
        _enteredAt = null;
        if (amount < 0 || amount > Config.MaxReward)
        {
            return false;
        }

        SaveManager save = SaveManager.Instance;
        PlayerReward reward = new(PlayerRewardType.Item, Config.RewardItem, amount);
        if (!save.TrySaveProgressChange(data =>
            save.DungeonEntries.TryApplyEntry(Config, enteredAt, data.dungeonEntries) &&
            (amount == 0 || RewardGiver.TryGrant(data, reward)) &&
            TryRecordReward(data, amount), out saved))
        {
            return false;
        }

        if (amount > 0)
        {
            GameManager.Instance.Inventory.ApplySavedCount(saved.itemDatas, reward.Item.ItemId);
        }
        return true;
    }
}
