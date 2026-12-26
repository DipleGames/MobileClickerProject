using System;
using UnityEngine;

[Serializable]
public class SkillPurchaseSettings
{
    [Tooltip("습득에 필요한 계층 돌파 횟수입니다. 0이면 처음부터 구매할 수 있습니다.")]
    [Min(0)] public int requiredClearedLayers; // 스킬 구매가 열리는 누적 계층 돌파 수
    public double requiredGold; // 스킬 구매에 필요한 골드다.

    public bool HasValidPrice => requiredGold >= 0d && requiredGold <= double.MaxValue;

    /// <summary>필요한 계층을 모두 돌파해 스킬을 구매할 수 있는 단계인지 확인한다.</summary>
    public bool MeetsLayerRequirement(int clearedLayers)
    {
        return clearedLayers >= requiredClearedLayers;
    }

    /// <summary>결제 요청 전에 개방 조건과 설정된 가격을 확인한다.</summary>
    public bool CanPurchase(int clearedLayers)
    {
        return MeetsLayerRequirement(clearedLayers) && HasValidPrice;
    }
}
