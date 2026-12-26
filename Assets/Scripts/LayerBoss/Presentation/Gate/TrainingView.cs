using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>훈련 중에만 측정값과 정산 예정 골드를 표시한다.</summary>
public sealed class TrainingView : MonoBehaviour
{
    [SerializeField] private TMP_Text _current; // 최근 5초의 초당 피해
    [SerializeField] private TMP_Text _average; // 첫 적중부터 계산한 평균 초당 피해
    [SerializeField] private TMP_Text _total; // 이번 측정에서 누적한 피해
    [SerializeField] private TMP_Text _gold; // 제거 시 지급할 골드
    [SerializeField] private Button _reset; // DPS만 다시 측정하는 버튼
    [SerializeField] private Button _remove; // 샌드백 제거 및 정산 버튼
    private DamageMeter _meter; // 현재 샌드백의 피해 측정기
    private double _nextRefresh; // 다음 수치 표시 시각

    public Button.ButtonClickedEvent RemovalRequested => _remove.onClick;

    /// <summary>새 소환의 측정기와 버튼을 연결하고 처음 표시할 값을 채운다.</summary>
    public void Show(DamageMeter meter)
    {
        _meter = meter;
        _reset.onClick.AddListener(ResetMeasurement);
        _reset.gameObject.SetActive(true);
        _remove.gameObject.SetActive(true);
        gameObject.SetActive(true);
        RefreshStats();
    }

    /// <summary>입구로 돌아오거나 도전을 닫을 때 측정기와 훈련 버튼을 해제한다.</summary>
    public void Hide()
    {
        _reset.onClick.RemoveListener(ResetMeasurement);
        _reset.gameObject.SetActive(false);
        _remove.gameObject.SetActive(false);
        gameObject.SetActive(false);
        _meter = null;
    }

    /// <summary>전투 시계가 흐르는 동안 초당 다섯 번까지 집계 결과를 표시한다.</summary>
    private void Update()
    {
        if (Time.timeAsDouble >= _nextRefresh)
        {
            RefreshStats();
        }
    }

    /// <summary>골드와 전투 상태를 유지하고 측정값만 비운다.</summary>
    private void ResetMeasurement()
    {
        if (!GameManager.Instance.IsPaused)
        {
            _meter.Reset();
            RefreshStats();
        }
    }

    /// <summary>피해 집계와 바닥 골드를 같은 시점의 값으로 표시한다.</summary>
    private void RefreshStats()
    {
        double now = Time.timeAsDouble;
        _nextRefresh = now + 0.2d;
        var dps = _meter.GetDps(now);
        _current.text = NumberFormatter.Format(dps.current);
        _average.text = NumberFormatter.Format(dps.average);
        _total.text = NumberFormatter.Format(_meter.Total);
        _gold.text = NumberFormatter.Format(DropManager.Instance.PendingGold);
    }
}
