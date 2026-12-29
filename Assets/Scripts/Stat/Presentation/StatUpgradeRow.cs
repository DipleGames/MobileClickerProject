using BreakInfinity;
using System;

/// <summary>하나의 스탯을 강화 행의 표시와 버튼에 연결한다.</summary>
public sealed class StatUpgradeRow
{
    private readonly StatUpgradeDisplay _row; // 씬에 배치된 강화 행이다.
    private readonly StatRuntime _stat; // 표시와 결제에 함께 사용하는 스탯이다.
    private readonly string _title; // 아이콘 옆에 표시할 스탯 이름이다.
    private readonly Func<BigDouble, string> _formatDetail; // 현재와 다음 수치에 같은 단위를 적용한다.
    private StatUpgradeMode _mode; // 미리보기와 결제에 사용할 강화 단위다.
    private int _displayedLevel; // 마지막으로 표시한 현재 레벨이다.
    private int _displayedCount; // 마지막 견적의 구매 가능 단계 수다.
    private BigDouble _displayedCost; // 잔액만 바뀌면 1회 가격을 다시 계산하지 않는다.

    /// <summary>강화 행과 연결할 스탯 및 수치 형식을 지정한다.</summary>
    public StatUpgradeRow(StatUpgradeDisplay row, StatRuntime stat, string title, Func<BigDouble, string> formatDetail)
    {
        _row = row;
        _stat = stat;
        _title = title;
        _formatDetail = formatDetail;
    }

    /// <summary>버튼과 레벨 변경을 구독하고 현재 강화 단위의 가격을 표시한다.</summary>
    public void Bind(StatUpgradeMode mode)
    {
        _row.ActionButton.onClick.AddListener(HandleUpgradeClicked);
        _stat.OnLevelChanged += HandleLevelChanged;
        UpdatePreview(mode);
    }

    /// <summary>레벨 변경과 버튼 구독을 해제한다.</summary>
    public void Unbind()
    {
        _stat.OnLevelChanged -= HandleLevelChanged;
        if (_row != null && _row.ActionButton != null)
        {
            _row.ActionButton.onClick.RemoveListener(HandleUpgradeClicked);
        }
    }

    /// <summary>현재 행의 스탯과 메뉴에서 선택한 강화 단위로 결제를 요청한다.</summary>
    private void HandleUpgradeClicked()
    {
        UpgradeManager.Instance.TryUpgradeStat(_stat, _mode);
    }

    /// <summary>강화 또는 저장 복원 후 새 레벨을 기준으로 다시 표시한다.</summary>
    private void HandleLevelChanged()
    {
        UpdatePreview(_mode);
    }

    /// <summary>같은 레벨의 1회 강화는 잔액과 기존 가격만 비교하고, 일괄 강화는 단계 수가 바뀔 때 견적을 다시 표시한다.</summary>
    public void UpdatePreview(StatUpgradeMode mode)
    {
        BigDouble gold = GoldManager.Instance.CurrentGold;
        bool unchanged = _mode == mode && _displayedLevel == _stat.Level;
        if (unchanged && mode == StatUpgradeMode.Single)
        {
            _row.SetGoldShortage(_stat.CanUpgrade && gold < _displayedCost);
            return;
        }

        var quote = _stat.GetUpgradeQuote(mode, gold);
        if (unchanged && _displayedCount == quote.Levels)
        {
            return;
        }
        _mode = mode;
        _displayedLevel = _stat.Level;
        _displayedCount = quote.Levels;

        bool showSingleCost = _stat.CanUpgrade && quote.Levels == 0;
        int gain = mode == StatUpgradeMode.Single ? 0 : quote.Levels;
        int previewLevels = showSingleCost ? 1 : quote.Levels;
        _displayedCost = showSingleCost ? _stat.UpgradeCost : quote.Cost;
        string next = _stat.CanUpgrade ? _formatDetail(_stat.GetValueAfterUpgrade(previewLevels)) : null;
        _row.SetStatDisplay(_title, _stat.EffectiveLevel, _stat.MaxLevel,
            _formatDetail(_stat.UpgradedValue), next, gain,
            NumberFormatter.Format(_displayedCost), quote.Levels > 0, _stat.CanUpgrade && gold < _displayedCost);
    }
}
