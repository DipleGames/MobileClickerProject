using UnityEngine;

public class ScoreManager : SingleTon<ScoreManager>
{
    public event System.Action OnGoldChanged; // 보유 골드 변경 시 재련 버튼의 결제 가능 여부를 갱신한다.

    [SerializeField] private double _currentScore = 0; // 정산이 완료되어 실제로 사용할 수 있는 보유 골드다.
    private double _offlineBonus; // 이번 복귀에서 광고 시청으로 한 번 더 받을 수 있는 금액이다.
    public double CurrentScore
    {
        get
        {
            return _currentScore;
        }
        set
        {
            _currentScore = value;
            HUDManager.Instance.UpdateGoldUI(_currentScore);
            if (_currentScore > _bestScore)
            {
                _bestScore = _currentScore;
            }
            OnGoldChanged?.Invoke();
        }
    }

    [SerializeField] private double _bestScore = 0;
    public double BestScore
    {
        get
        {
            return _bestScore;   
        }
        set
        {
            _bestScore = value;
        }
    }

    /// <summary>
    /// 정산 후에도 저장 가능한 최대 금액 안에서 보유량과 HUD를 갱신한다.
    /// </summary>
    public void AddGold(double amount)
    {
        CurrentScore = System.Math.Min(double.MaxValue, CurrentScore + amount);
    }

    /// <summary>
    /// 골드가 충분하면 지정한 양을 차감하고 성공 여부를 반환한다.
    /// </summary>
    public bool TrySubtractGold(double amount)
    {
        if (CurrentScore - amount < 0)
        {
            return false;
        }
        
        CurrentScore -= amount;
        return true;
    }

    /// <summary>저장 잔액과 기본 복귀 보상을 한 번에 반영하고 광고 추가 지급액을 고정한다.</summary>
    public void RestoreGold(double savedGold, double offlineReward)
    {
        _offlineBonus = offlineReward;
        CurrentScore = savedGold + offlineReward;
    }

    /// <summary>광고 보상 콜백에서 기본 복귀 보상과 같은 금액을 한 번만 더하고 저장을 요청한다.</summary>
    public bool TryClaimOfflineBonus(out double bonus)
    {
        bonus = _offlineBonus;
        if (bonus <= 0 || double.IsInfinity(CurrentScore + bonus))
        {
            return false;
        }

        _offlineBonus = 0;
        AddGold(bonus);
        SaveDataChanges.Notify();
        return true;
    }
}
