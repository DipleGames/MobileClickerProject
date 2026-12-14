using JetBrains.Annotations;
using UnityEngine;

public class ScoreManager : SingleTon<ScoreManager>
{
    public event System.Action OnGoldChanged; // 보유 골드 변경 시 재련 버튼의 결제 가능 여부를 갱신한다.

    [SerializeField] private double _currentScore = 0; // 정산이 완료되어 실제로 사용할 수 있는 보유 골드다.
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
    /// 정산된 골드를 보유량에 반영하고 HUD와 최고 보유량을 갱신한다.
    /// </summary>
    public void AddGold(double amount)
    {
        CurrentScore += amount;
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

    /// <summary>
    /// 불러온 저장 데이터의 보유 골드에 오프라인 보상을 더한다.
    /// </summary>
    public void ApplyOfflineGoldReward(SaveData saveData, long reward)
    {
        saveData.currentScore += reward;
    }
}
