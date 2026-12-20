using UnityEngine;
using System;

public class RefinementManager : SingleTon<RefinementManager>
{
    [SerializeField] private RefinementConfig _config; // 재련 확률과 배율, 무기 이미지를 제공하는 설정이다.

    [SerializeField] private int _currentLevel;
    public int CurrentLevel => _currentLevel;
    /// <summary>분노와 치명타 적용 전 탭 공격력에 비용 배율을 곱하고 가장 가까운 골드 단위로 반올림한다.</summary>
    public double RefineCost => Math.Max(1d, Math.Round(
        StatManager.Instance.Player.Attack.CurrentValue * _config.TapDamageCostMultiplier, MidpointRounding.AwayFromZero));
    public double RefineValue => CalculateAttackMultiplier(CurrentLevel);
    public double NextRefineValue => CalculateAttackMultiplier(Math.Min(CurrentLevel + 1, RefinementConfig.MaxLevel));

    public event Action OnRefinementChanged; // 재련 단계 복원과 변경을 화면에 알린다.

    /// <summary>재련 0단계의 1배에 단계별 보너스를 더해 현재와 다음 공격력 배율을 계산한다.</summary>
    private double CalculateAttackMultiplier(int level)
    {
        return StatCalculator.CalculateLinearValue(1d, _config.AttackBonusPerLevel, level, 0);
    }

    /// <summary>재련 설정에서 현재 단계의 무기 이미지를 조회한다.</summary>
    public Sprite GetCurrentWeaponImage()
    {
        return _config != null ? _config.GetWeaponImage(CurrentLevel) : null;
    }

    /// <summary>현재 재련 단계의 무기 모션을 반환한다.</summary>
    public WeaponMotion GetCurrentWeaponMotion()
    {
        return _config != null ? _config.GetWeaponMotion(CurrentLevel) : null;
    }

#if UNITY_EDITOR
    /// <summary>에디터에서 컴포넌트를 추가하거나 초기화할 때 기본 재련 설정 에셋을 연결한다.</summary>
    private void Reset()
    {
        _config = UnityEditor.AssetDatabase.LoadAssetAtPath<RefinementConfig>(
            "Assets/GameDatas/Refinement/Configs/RefinementConfig.asset");
    }
#endif

    /// <summary>현재 단계의 재련 확률을 조회하고 설정이 없거나 단계가 잘못되면 false를 반환한다.</summary>
    public bool TryGetRefinementRates(int level, out RefinementRates rates)
    {
        rates = default;
        return _config != null && _config.TryGetRates(level, out rates);
    }

    /// <summary>
    /// 재련 결과에 따라 용사 공격력과 단계를 갱신하고 성공·실패·유지마다 해당 효과음을 재생한다.
    /// 상한 도달, 확률 조회 불가 또는 골드 부족 시 false를 반환하고, 결제 후에는 결과를 반영해 화면에 알린다.
    /// </summary>
    public bool TryRefine()
    {
        if (CurrentLevel >= RefinementConfig.MaxLevel || !TryGetRefinementRates(CurrentLevel, out RefinementRates rates))
        {
            return false;
        }

        if (!ScoreManager.Instance.TrySubtractGold(RefineCost))
        {
            return false;
        }

        // 0.01% 단위로 한 번만 추첨하고 성공과 실패 구간 사이는 현재 단계를 유지한다.
        int roll = UnityEngine.Random.Range(0, 10000);
        if (roll < Mathf.RoundToInt(rates.SuccessRate * 100f))
        {
            _currentLevel++;
            AudioManager.Instance?.PlaySoundEffect(SoundEffectId.RefinementSuccess);
        }
        else if (roll >= 10000 - Mathf.RoundToInt(rates.FailureRate * 100f))
        {
            _currentLevel = Mathf.Max(0, _currentLevel - 1);
            AudioManager.Instance?.PlaySoundEffect(SoundEffectId.RefinementFailure);
        }
        else
        {
            AudioManager.Instance?.PlaySoundEffect(SoundEffectId.RefinementMaintain);
        }

        StatManager.Instance.Player.Attack.SetRefineMultiplier(RefineValue);
        SaveDataChanges.Notify();
        OnRefinementChanged?.Invoke();
        return true;
    }

    /// <summary>
    /// 저장된 재련 단계를 복원하고 용사 공격력에 배율을 적용한다.
    /// </summary>
    public void InitializeRefinement(int level)
    {
        _currentLevel = level;
        StatManager.Instance.Player.Attack.SetRefineMultiplier(RefineValue);
        OnRefinementChanged?.Invoke();
    }
}
