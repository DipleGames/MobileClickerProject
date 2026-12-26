/// <summary>장착할 때 계산한 두 보너스를 공격 종류와 발사 시점의 조건에 맞춰 적용한다.</summary>
internal readonly struct SpiritTranscendenceBonuses
{
    private readonly int _leftId; // 평타 조건 또는 공명탄 강화를 결정하는 효과다.
    private readonly int _rightId; // 마력 방출과 파생탄의 강화 범위를 결정하는 효과다.
    private readonly double _leftBonus; // 좌측 증폭 단계까지 적용한 추가 피해 비율이다.
    private readonly double _rightBonus; // 우측 증폭 단계까지 적용한 추가 피해 비율이다.

    internal double Resonance => _leftId == SpiritTranscendenceRules.Resonance ? 1d + _leftBonus : 1d;
    internal double Release => GetManaMultiplier(SpiritTranscendenceRules.Release);
    internal double Overload => GetManaMultiplier(SpiritTranscendenceRules.Overload);
    internal double Split => GetManaMultiplier(SpiritTranscendenceRules.Split);
    internal double Avatar => GetManaMultiplier(SpiritTranscendenceRules.Avatar);

    /// <summary>화면과 동일한 보조 효과 설정으로 증폭 단계를 반영하며 빈 조합의 추가 피해는 0이다.</summary>
    internal SpiritTranscendenceBonuses(SpiritTranscendenceData state, SpiritTranscendence catalog)
    {
        _leftId = state.equipped.leftId;
        _rightId = state.equipped.rightId;
        _leftBonus = (catalog.GetBonusById(_leftId)?.CalculateDamagePercent(state.leftLevel) ?? 0d) / 100d;
        _rightBonus = (catalog.GetBonusById(_rightId)?.CalculateDamagePercent(state.rightLevel) ?? 0d) / 100d;
    }

    /// <summary>이미 판정한 치명타와 주입 상태를 기준으로 정령 평타에 적용할 배율을 구한다.</summary>
    internal double GetBasicMultiplier(bool isCritical, bool isAttuned)
    {
        bool applies = _leftId switch
        {
            SpiritTranscendenceRules.Basic => true,
            SpiritTranscendenceRules.Critical => isCritical,
            SpiritTranscendenceRules.Focus => isAttuned,
            SpiritTranscendenceRules.Condensation => !isAttuned,
            _ => false
        };
        return applies ? 1d + _leftBonus : 1d;
    }

    /// <summary>마력 증폭은 공명탄을 제외한 네 종류의 마력 공격에 각각 한 번씩 적용한다.</summary>
    private double GetManaMultiplier(int attackId)
    {
        return _rightId == attackId || _rightId == SpiritTranscendenceRules.ManaBoost ? 1d + _rightBonus : 1d;
    }
}
