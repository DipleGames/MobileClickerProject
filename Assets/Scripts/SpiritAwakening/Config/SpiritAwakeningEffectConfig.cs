using System;
using UnityEngine;

/// <summary>1~10단계의 일반 공격력 총 증가율과 각 단계에서 새로 얻을 기능을 관리한다.</summary>
[CreateAssetMenu(fileName = "SpiritAwakeningEffects", menuName = "Config/SpiritAwakeningEffects")]
public sealed class SpiritAwakeningEffectConfig : ScriptableObject
{
    [Serializable]
    private sealed class Stage
    {
        [Min(0f)] public float bonusPercent; // 이전 단계와 합산하지 않는 이 단계의 일반 공격력 증가율(%)이다.
        public SpiritAwakeningFeature feature = null; // 이 단계부터 유지할 특수 기능이다. 미지정 시 개발 로그만 남긴다.
    }

    [Tooltip("첫 항목이 1단계입니다. 일반 공격력은 해당 단계의 값만, 특수 기능은 도달한 모든 단계의 설정을 적용합니다.")]
    [SerializeField] private Stage[] _stages = CreateDefaultStages(); // 1단계부터 10단계까지 순서대로 배치한다.

    /// <summary>1단계 5%, 2단계 8%부터 직전 두 단계의 합으로 일반 공격력 총 증가율을 채운다.</summary>
    private static Stage[] CreateDefaultStages()
    {
        Stage[] stages = new Stage[SpiritAwakeningData.MaxGrade];
        int current = 5;
        int next = 8;
        for (int i = 0; i < stages.Length; i++)
        {
            stages[i] = new Stage { bonusPercent = current };
            (current, next) = (next, current + next);
        }
        return stages;
    }

    /// <summary>기본 정령과 설정 범위 밖의 단계에는 별도 효과를 부여하지 않는다.</summary>
    private Stage GetStage(int grade)
    {
        return _stages != null && grade > 0 && grade <= SpiritAwakeningData.MaxGrade && grade <= _stages.Length
            ? _stages[grade - 1] : null;
    }

    /// <summary>일반 공격 계산과 단계 미리보기에 사용할 동일한 증가율을 반환한다.</summary>
    public float GetBonusPercent(int grade)
    {
        return Mathf.Max(0f, GetStage(grade)?.bonusPercent ?? 0f);
    }

    /// <summary>실제 전투와 전투력 계산에 공통으로 사용할 현재 단계의 공격 배율을 구한다.</summary>
    public double GetAttackMultiplier(int grade)
    {
        return 1d + GetBonusPercent(grade) / 100d;
    }

    /// <summary>도달한 단계 중 해당 기능을 마지막으로 등록한 설정을 전투 상태 변경 없이 조회한다.</summary>
    internal T GetActiveFeature<T>(int grade) where T : SpiritAwakeningFeature
    {
        for (int i = Mathf.Min(grade, SpiritAwakeningData.MaxGrade); i > 0; i--)
        {
            if (GetFeature(i) is T feature)
            {
                return feature;
            }
        }
        return null;
    }

    /// <summary>해당 단계에서 새로 활성화할 특수 기능의 설정을 반환한다.</summary>
    public SpiritAwakeningFeature GetFeature(int grade)
    {
        return GetStage(grade)?.feature;
    }
}
