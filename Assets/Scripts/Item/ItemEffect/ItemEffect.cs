using UnityEngine;

/// <summary>아이템 설정에 연결할 효과 에셋의 공통 기반이다. 효과에는 프로필별 수량을 저장하지 않는다.</summary>
public abstract class ItemEffect : ScriptableObject
{
    /// <summary>설명에 효과 수치를 넣는 아이템만 재정의하고 나머지는 입력한 문구를 그대로 쓴다.</summary>
    internal virtual string FormatDescription(string description)
    {
        return description;
    }
}

/// <summary>인벤토리에서 한 개를 직접 사용하는 소비 효과다.</summary>
public interface IConsumableEffect
{
    /// <summary>효과를 적용한 경우에만 true를 반환한다. 실패할 경우 게임 상태를 변경하지 않는다.</summary>
    bool TryApply();
}

/// <summary>재련 화면과 판정에서 사용하는 확률 보정이다. 조회할 때 재료를 소모하지 않는다.</summary>
public interface IRefinementRateEffect
{
    float RateBonus { get; }

    /// <summary>현재 단계의 기본 확률에서 재료 효과를 반영한 확률을 계산한다.</summary>
    RefinementRates ApplyBonus(RefinementRates rates);
}
