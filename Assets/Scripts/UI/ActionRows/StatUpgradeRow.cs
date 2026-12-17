using System;

/// <summary>하나의 스탯을 강화 행의 표시와 버튼에 연결한다.</summary>
public sealed class StatUpgradeRow
{
    private readonly ActionRowUI _row; // 씬에 배치된 강화 행이다.
    private readonly StatRuntime _stat; // 표시와 결제에 함께 사용하는 스탯이다.
    private readonly string _title; // 레벨 앞에 표시할 제목이다.
    private readonly Func<double, string> _formatDetail; // 수치에 단위와 설명을 붙인다.

    /// <summary>강화 대상과 표시 형식을 지정한다.</summary>
    public StatUpgradeRow(ActionRowUI row, StatRuntime stat, string title, Func<double, string> formatDetail)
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

    /// <summary>보정 전 수치와 다음 강화 비용을 표시하고 최대 레벨에서 버튼을 잠근다.</summary>
    private void UpdateRow()
    {
        _row.SetHeader(_title, _stat.Level);
        _row.SetDetail(_formatDetail(_stat.UpgradedValue));
        if (_stat.CanUpgrade)
        {
            _row.SetAction("강화", NumberFormatter.Format(_stat.UpgradeCost), true);
        }
        else
        {
            _row.SetAction("MAX", "—", false);
        }
    }
}
