/// <summary>슬롯의 장착 설정을 조회하고 선택 시 공통 형식으로 증폭 전후 수치를 만든다.</summary>
internal readonly struct SpiritOptionDisplay
{
    internal readonly SpiritOptionConfig Config; // 현재 위치에 대응하는 보조 효과 또는 고유 능력이다.
    internal readonly int Level; // 조합이 바뀌어도 유지되는 슬롯의 증폭 단계다.
    internal readonly string Name; // 빈 위치는 슬롯의 용도를 표시한다.

    /// <summary>저장한 ID와 슬롯의 위치로 표시할 설정을 찾는다.</summary>
    internal SpiritOptionDisplay(SpiritTranscendenceData state, SpiritTranscendence catalog, int slot)
    {
        Level = state.GetLevel(slot);
        Config = slot switch
        {
            0 => catalog.GetBonusById(state.equipped.leftId),
            1 => catalog.GetAbilityById(state.equipped.abilityId),
            _ => catalog.GetBonusById(state.equipped.rightId)
        };
        Name = Config != null ? Config.DisplayName : slot == 1 ? "고유 능력" : "보조 효과";
    }

    /// <summary>고정된 수치 행에서 증폭 항목과 백분율의 기준을 구분한다.</summary>
    internal string GetStatLabel()
    {
        return string.IsNullOrEmpty(Config.Basis)
            ? Config.StatLabel : $"{Config.StatLabel}  <color=#F6F3EB>{Config.Basis}</color>";
    }

    /// <summary>전투와 동일한 계산으로 현재 단계와 다음 성공 단계의 수치를 표시한다.</summary>
    internal string GetComparison()
    {
        string prefix = Config is SpiritBonusConfig ? "+" : string.Empty;
        string current = $"{prefix}{Config.CalculateDamagePercent(Level):0.##}%";
        if (Level == int.MaxValue)
        {
            return current;
        }
        string next = $"{prefix}{Config.CalculateDamagePercent(Level + 1):0.##}%";
        return $"{current} <color=#FFCD71>→</color> <color=#8BFFED>{next}</color>";
    }
}
