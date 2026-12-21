using BreakInfinity;
using System;

/// <summary>하나의 스탯을 강화 행의 표시와 버튼에 연결한다.</summary>
public sealed class StatUpgradeRow
{
    private readonly ActionRowUI _row; // 씬에 배치된 강화 행이다.
    private readonly StatRuntime _stat; // 표시와 결제에 함께 사용하는 스탯이다.
    private readonly string _title; // 아이콘 옆에 표시할 스탯 이름이다.
    private readonly Func<BigDouble, string> _formatDetail; // 현재와 다음 수치에 같은 단위를 적용한다.
    private StatUpgradeMode _mode; // 미리보기와 결제에 사용할 강화 단위다.
    private int _displayedLevel; // 마지막으로 표시한 현재 레벨이다.
    private int _displayedCount; // 구매 수량이 같으면 잔액이 바뀌어도 문구를 다시 만들지 않는다.

    /// <summary>강화 대상과 표시 형식을 지정한다.</summary>
    public StatUpgradeRow(ActionRowUI row, StatRuntime stat, string title, Func<BigDouble, string> formatDetail)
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

    /// <summary>실제로 오를 단계와 합계 비용을 표시하고 잔액이 부족하면 첫 단계 가격을 안내한다.</summary>
    public void UpdatePreview(StatUpgradeMode mode)
    {
        var quote = _stat.GetUpgradeQuote(mode, GoldManager.Instance.CurrentGold);
        if (_mode == mode && _displayedLevel == _stat.Level && _displayedCount == quote.Levels)
        {
            return;
        }
        _mode = mode;
        _displayedLevel = _stat.Level;
        _displayedCount = quote.Levels;

        bool insufficientGold = _stat.CanUpgrade && quote.Levels == 0;
        string label = mode == StatUpgradeMode.Single ? "강화" : $"강화 +{quote.Levels}";
        int previewLevels = insufficientGold ? 1 : quote.Levels;
        BigDouble cost = insufficientGold ? _stat.UpgradeCost : quote.Cost;
        string next = _stat.CanUpgrade ? _formatDetail(_stat.GetValueAfterUpgrade(previewLevels)) : null;
        _row.SetStatDisplay(_title, _stat.EffectiveLevel, _stat.MaxLevel,
            _formatDetail(_stat.UpgradedValue), next, insufficientGold ? "골드 부족" : label,
            NumberFormatter.Format(cost), quote.Levels > 0);
    }
}
