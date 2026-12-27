using System;
using System.Collections;
using UnityEngine;

public class BuffView : MonoBehaviour
{
    [Serializable]
    public class BuffRow
    {
        public BuffConfig config; // 행에 연결한 축복 설정이다.
        public BuffCard card; // 효과와 광고 입력, 잔여 시간을 표시하는 카드다.
    }

    [SerializeField] private BuffRow[] _rows; // 설정과 카드의 연결 목록이다.
    [SerializeField] private TMPro.TMP_Text _duration; // 모든 축복의 지속 시간이 같을 때만 표시한다.
    [SerializeField] private TMPro.TMP_Text _count; // 현재 적용 중인 축복 수다.
    private BuffManager _buffManager; // 표시 중 이벤트를 구독하는 버프 매니저다.
    private AdManager _adManager; // 표시 중 이벤트를 구독하는 광고 매니저다.
    private Coroutine _timerRoutine; // 패널이 열려 있는 동안 남은 시간을 확인하는 코루틴이다.
    private int[] _displayedSeconds; // 행별 마지막 표시 초이며 비활성은 -1로 구분한다.
    private bool _lastCanRetryPreparation; // 재시도 대기 종료 시 버튼 상태를 한 번 갱신한다.

    /// <summary>축복별 시청 요청을 연결하고 동일한 지속 시간은 머리글에 한 번만 표시한다.</summary>
    private void Awake()
    {
        _displayedSeconds = new int[_rows.Length];
        bool common = _rows.Length > 0 && Array.TrueForAll(_rows,
            row => row.config.durationSeconds == _rows[0].config.durationSeconds);
        _duration.text = common ? $"{_rows[0].config.durationSeconds / 60f:0.#}분 지속" : "지속 시간";
        foreach (BuffRow row in _rows)
        {
            row.card.Initialize(row.config, common, () => HandleAdButtonClicked(row.config.buffType));
        }
    }

    /// <summary>
    /// 상태 변경을 구독하고 즉시 표시를 갱신한 뒤 남은 시간 확인을 시작한다.
    /// </summary>
    private void OnEnable()
    {
        _buffManager = BuffManager.Instance;
        _adManager = AdManager.Instance;
        _buffManager.OnBuffChanged += UpdateBuffUI;
        _adManager.OnAdStateChanged += HandleAdStateChanged;
        for (int i = 0; i < _displayedSeconds.Length; i++)
        {
            _displayedSeconds[i] = int.MinValue;
        }
        UpdateBuffUI();
        _timerRoutine = StartCoroutine(UpdateRemainingTimeRoutine());
    }

    /// <summary>
    /// 패널을 닫거나 컴포넌트를 끄면 이벤트 구독과 시간 확인을 중단한다.
    /// </summary>
    private void OnDisable()
    {
        if (_buffManager != null)
        {
            _buffManager.OnBuffChanged -= UpdateBuffUI;
        }
        if (_adManager != null)
        {
            _adManager.OnAdStateChanged -= HandleAdStateChanged;
        }
        if (_timerRoutine != null)
        {
            StopCoroutine(_timerRoutine);
            _timerRoutine = null;
        }
    }

    /// <summary>
    /// 실패 상태에서는 준비를 재시도하고 광고 보상 획득 후 선택한 축복을 활성화한다.
    /// </summary>
    public void HandleAdButtonClicked(BuffType buffType)
    {
        BuffRuntime buff = BuffManager.Instance.GetBuff(buffType);
        if (buff == null || buff.IsActive)
        {
            return;
        }
        if (AdManager.Instance.CanRetryPreparation)
        {
            AdManager.Instance.RequestReload();
            return;
        }
        AdManager.Instance.TryShowRewardedAd(RewardedPlacement.Blessing, () => BuffManager.Instance.TryActivateBuff(buffType));
    }

    /// <summary>
    /// 광고 상태 변경을 받아 버튼과 시간 표시를 즉시 갱신한다.
    /// </summary>
    private void HandleAdStateChanged(AdState state)
    {
        UpdateBuffUI();
    }

    /// <summary>
    /// 각 카드의 광고 상태와 활성 개수 및 남은 시간을 갱신한다.
    /// </summary>
    private void UpdateBuffUI()
    {
        AdState state = _adManager.State;
        bool canShowAd = _adManager.CanShowAd;
        _lastCanRetryPreparation = _adManager.CanRetryPreparation;
        int count = 0;
        foreach (BuffRow row in _rows)
        {
            BuffRuntime buff = _buffManager.GetBuff(row.config.buffType);
            bool active = buff != null && buff.IsActive;
            bool interactable = !active && (canShowAd || _lastCanRetryPreparation);
            string label = active ? "적용 중" : state == AdState.Ready ? "광고 보기" : state == AdState.Showing ? "시청 중" : state == AdState.Failed || state == AdState.InitializationFailed ? "다시 준비" : state == AdState.ConsentRequired ? (_lastCanRetryPreparation ? "다시 준비" : "광고 이용 제한") : "준비 중";
            row.card.ShowState(active, label, interactable);
            if (active)
            {
                count++;
            }
        }
        _count.text = $"적용  {count}/{_rows.Length}";
        UpdateRemainingTime();
    }

    /// <summary>
    /// 시간 배율과 관계없이 0.1초마다 남은 시간과 재시도 대기 종료를 확인한다.
    /// </summary>
    private IEnumerator UpdateRemainingTimeRoutine()
    {
        WaitForSecondsRealtime interval = new WaitForSecondsRealtime(0.1f);
        while (true)
        {
            yield return interval;
            if (_lastCanRetryPreparation != _adManager.CanRetryPreparation)
            {
                UpdateBuffUI();
            }
            UpdateRemainingTime();
        }
    }

    /// <summary>
    /// 표시 초가 바뀐 활성 축복의 타이머만 갱신한다.
    /// </summary>
    private void UpdateRemainingTime()
    {
        for (int i = 0; i < _rows.Length; i++)
        {
            BuffRow row = _rows[i];
            BuffRuntime buff = _buffManager.GetBuff(row.config.buffType);
            int seconds = buff != null && buff.IsActive ? Mathf.CeilToInt(buff.RemainingSeconds) : -1;
            if (_displayedSeconds[i] == seconds)
            {
                continue;
            }
            _displayedSeconds[i] = seconds;
            if (seconds >= 0)
            {
                row.card.ShowTime(seconds);
            }
        }
    }
}
