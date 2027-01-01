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

    /// <summary>각인 투자, 강화 또는 저장 복원 후 이전 견적을 무효화하고 다시 표시한다.</summary>
    private void HandleLevelChanged()
    {
        _displayedLevel = 0;
        UpdatePreview(_mode);
    }

    /// <summary>구매 수량과 가격을 갱신하고 영구 각인 레벨은 구매 예정 단계와 별도로 전달한다.</summary>
    public void UpdatePreview(StatUpgradeMode mode)
    {
        BigDouble gold = GoldManager.Instance.CurrentGold;
        bool sameModeAndLevel = _mode == mode && _displayedLevel == _stat.Level;

        // 1회 가격은 잔액과 무관하므로 골드 부족 표시만 바꾼다.
        if (sameModeAndLevel && mode == StatUpgradeMode.Single)
        {
            _row.SetGoldShortage(_stat.CanUpgrade && gold < _displayedCost);
            return;
        }

        var quote = _stat.GetUpgradeQuote(mode, gold);
        if (sameModeAndLevel && _displayedCount == quote.Levels)
        {
            return;
        }

        _mode = mode;
        _displayedLevel = _stat.Level;
        _displayedCount = quote.Levels;

        // 일괄 구매 수량이 0이어도 다음 1단계의 가격과 능력치는 보여 준다.
        bool showSingleCost = _stat.CanUpgrade && quote.Levels == 0;
        int gain = mode == StatUpgradeMode.Single ? 0 : quote.Levels;
        int previewLevels = showSingleCost ? 1 : quote.Levels;
        _displayedCost = showSingleCost ? _stat.UpgradeCost : quote.Cost;
        string next = _stat.CanUpgrade ? _formatDetail(_stat.GetValueAfterUpgrade(previewLevels)) : null;

        bool canBuy = quote.Levels > 0;
        bool insufficientGold = _stat.CanUpgrade && gold < _displayedCost;
        _row.SetStatDisplay(_title, _stat.EffectiveLevel, _stat.MaxLevel, _stat.ImprintLevel,
            _formatDetail(_stat.UpgradedValue), next, gain,
            NumberFormatter.Format(_displayedCost), canBuy, insufficientGold);
    }
}
