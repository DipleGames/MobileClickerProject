using UnityEngine;

/// <summary>초월 조합의 즉시 교체와 슬롯별 증폭 판정을 저장 및 UI와 분리한다.</summary>
internal static class SpiritTranscendenceRules
{
    internal const int RerollCost = 5; // 최초 무료 뽑기 이후 한 조합의 정수 비용이다.
    internal const int AmplifyCost = 10; // 증폭 성공과 실패에 공통으로 적용하는 비용이다.
    internal const int SuccessPercent = 30; // 슬롯이나 증폭 단계와 무관한 성공률이다.
    internal const int Basic = 1; // 정령 평타 피해의 고정 ID다.
    internal const int Resonance = 2; // 공명탄 피해의 고정 ID다.
    internal const int Release = 3; // 일반 방출탄 피해의 고정 ID다.
    internal const int Overload = 4; // 폭주탄 피해의 고정 ID다.
    internal const int Critical = 5; // 치명타가 발생한 정령 평타의 고정 ID다.
    internal const int Focus = 6; // 마력 주입 중 평타 강화의 고정 ID다.
    internal const int Condensation = 7; // 마력 주입 외 평타 강화의 고정 ID다.
    internal const int Split = 8; // 분열탄 피해의 고정 ID다.
    internal const int Avatar = 9; // 강림탄 피해의 고정 ID다.
    internal const int ManaBoost = 10; // 방출·폭주·분열·강림 공통 강화의 고정 ID다.

    private static readonly int[] _leftIds = { Basic, Resonance, Critical, Focus, Condensation }; // 좌측의 추첨과 저장 검사가 공유하는 목록이다.
    private static readonly int[] _rightIds = { Release, Overload, Split, Avatar, ManaBoost }; // 우측의 추첨과 저장 검사가 공유하는 목록이다.

    /// <summary>로비와 전투에서 이전 버전의 미확정 조합을 동일하게 장착하되 원본 저장 데이터는 건드리지 않는다.</summary>
    internal static SpiritTranscendenceData ResolveEquippedState(SpiritTranscendenceData state)
    {
        if (state.candidate.IsComplete)
        {
            state.equipped = state.candidate;
            state.candidate = default;
        }
        return state;
    }

    /// <summary>기존 ID를 유지하면서 각 슬롯에서 뽑을 수 있는 조합만 허용한다.</summary>
    internal static bool IsValidPair(int left, int right)
    {
        return System.Array.IndexOf(_leftIds, left) >= 0 && System.Array.IndexOf(_rightIds, right) >= 0;
    }

    /// <summary>슬롯별 목록에서 균등하게 세 효과를 뽑아 장착하고 위치별 증폭 단계는 유지한다.</summary>
    internal static bool TryRoll(ref SpiritTranscendenceData state, SpiritTranscendence catalog)
    {
        var options = new SpiritOptionSet
        {
            leftId = _leftIds[Random.Range(0, _leftIds.Length)],
            abilityId = catalog.RollAbilityId(),
            rightId = _rightIds[Random.Range(0, _rightIds.Length)]
        };
        if (!catalog.HasOptions(options))
        {
            return false;
        }
        state.equipped = options;
        return true;
    }

    /// <summary>장착된 조합에서 직접 선택한 위치만 판정하고 성공한 경우 한 단계 올린다.</summary>
    internal static bool TryAmplify(ref SpiritTranscendenceData state, int slot, out bool success)
    {
        success = false;
        int level = state.GetLevel(slot);
        if (state.equipped.IsEmpty || level < 0 || level == int.MaxValue)
        {
            return false;
        }
        success = Random.Range(0, 100) < SuccessPercent;
        if (success)
        {
            switch (slot)
            {
                case 0:
                    state.leftLevel++;
                    break;
                case 1:
                    state.abilityLevel++;
                    break;
                case 2:
                    state.rightLevel++;
                    break;
            }
        }
        return true;
    }
}
