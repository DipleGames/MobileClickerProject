using BreakInfinity;
using System;

/// <summary>하나의 스탯을 강화 행의 표시와 버튼에 연결한다.</summary>
public sealed class StatUpgradeRow
{
    private readonly ActionRowUI _row; // 씬에 배치된 강화 행이다.
    private readonly StatRuntime _stat; // 표시와 결제에 함께 사용하는 스탯이다.
    private readonly string _title; // 아이콘 옆에 표시할 스탯 이름이다.
    private readonly Func<BigDouble, string> _formatDetail; // 현재와 다음 수치에 같은 단위를 적용한다.

    /// <summary>강화 대상과 표시 형식을 지정한다.</summary>
    public StatUpgradeRow(ActionRowUI row, StatRuntime stat, string title, Func<BigDouble, string> formatDetail)
    {
        _row = row;
        _stat = stat;
        _title = title;
        _formatDetail = formatDetail;
    }

    /// <summary>버튼과 레벨 변경을 구독하고 초기 상태를 표시한다.</summary>
    public void Bind()
    {
        _row.ActionButton.onClick.AddListener(HandleUpgradeClicked);
        _stat.OnLevelChanged += UpdateRow;
        UpdateRow();
    }

    /// <summary>레벨 변경과 버튼 구독을 해제한다.</summary>
    public void Unbind()
    {
        _stat.OnLevelChanged -= UpdateRow;
        if (_row != null && _row.ActionButton != null)
        {
            _row.ActionButton.onClick.RemoveListener(HandleUpgradeClicked);
        }
    }

    /// <summary>현재 행에 연결된 스탯의 강화를 요청한다.</summary>
    private void HandleUpgradeClicked()
    {
        UpgradeManager.Instance.TryUpgradeStat(_stat);
    }

    /// <summary>보정 전 수치와 기존 형식의 강화 비용을 표시하고 최대 레벨에서는 비용을 숨긴다.</summary>
    private void UpdateRow()
    {
        bool canUpgrade = _stat.CanUpgrade;
        _row.SetStatDisplay(_title, _stat.EffectiveLevel, _stat.MaxLevel,
            _formatDetail(_stat.UpgradedValue), canUpgrade ? _formatDetail(_stat.NextUpgradedValue) : null,
            canUpgrade ? NumberFormatter.Format(_stat.UpgradeCost) : null);
    }
}
