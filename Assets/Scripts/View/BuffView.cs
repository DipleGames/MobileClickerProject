using System;
using System.Collections;
using UnityEngine;

public class BuffView : MonoBehaviour
{
    [Serializable]
    public class BuffRow
    {
        public BuffConfig config; // 행에 연결한 축복 설정이다.
        public ActionRowUI UI; // 공통 행 표시와 광고 버튼 참조다.
    }

    [SerializeField] private BuffRow[] _rows; // 씬에 미리 배치한 축복 행들이다.
    private BuffManager _buffManager; // 표시 중 이벤트를 구독하는 버프 매니저다.
    private AdManager _adManager; // 표시 중 이벤트를 구독하는 광고 매니저다.
    private Coroutine _timerRoutine; // 패널이 열려 있는 동안 남은 시간을 확인하는 코루틴이다.
    private int[] _displayedSeconds; // 행별 마지막 표시 초이며 비활성은 -1로 구분한다.
    private bool _lastCanRetryPreparation; // 재시도 대기 종료 시 버튼 상태를 한 번 갱신한다.

    /// <summary>
    /// 공통 행의 버튼을 축복 시청 요청에 연결하고 설정 데이터를 표시한다.
    /// </summary>
    private void Awake()
    {
        _displayedSeconds = new int[_rows.Length];
        foreach (BuffRow row in _rows)
        {
            BuffRow capturedRow = row;
            row.UI.ActionButton.onClick.AddListener(() => HandleAdButtonClicked(capturedRow.config.buffType));
            row.UI.SetIcon(row.config.icon);
            row.UI.SetHeader(row.config.buffName);
            row.UI.SetDetail(row.config.description);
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
        AdManager.Instance.TryShowRewardedAd(() => BuffManager.Instance.TryActivateBuff(buffType));
    }

    /// <summary>
    /// 광고 상태 변경을 받아 버튼과 시간 표시를 즉시 갱신한다.
    /// </summary>
    private void HandleAdStateChanged(AdState state)
    {
        UpdateBuffUI();
    }

    /// <summary>
    /// 버프 및 광고 상태를 공통 행에 표시하고 활성 축복의 남은 시간을 갱신한다.
    /// </summary>
    private void UpdateBuffUI()
    {
        AdState state = _adManager.State;
        bool canShowAd = _adManager.CanShowAd;
        _lastCanRetryPreparation = _adManager.CanRetryPreparation;
        foreach (BuffRow row in _rows)
        {
            BuffRuntime buff = _buffManager.GetBuff(row.config.buffType);
            bool active = buff != null && buff.IsActive;
            bool interactable = !active && (canShowAd || _lastCanRetryPreparation);
            string label = active ? "적용 중" : state == AdState.Ready ? "광고 보기" : state == AdState.Showing ? "시청 중" : state == AdState.Failed || state == AdState.InitializationFailed ? "다시 준비" : state == AdState.ConsentRequired ? (_lastCanRetryPreparation ? "다시 준비" : "광고 이용 제한") : "준비 중";
            int seconds = active ? Mathf.CeilToInt(buff.RemainingSeconds) : -1;
            row.UI.SetAction(label, seconds >= 0 ? $"{seconds / 60:00}:{seconds % 60:00}" : "AD", interactable, active ? ActionRowTone.Upgrade : ActionRowTone.Purchase, false);
            row.UI.SetDetail(active ? row.config.description : $"{row.config.description} · {row.config.durationSeconds / 60f:0.#}분", active);
        }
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
    /// 표시 초가 바뀐 축복의 공통 행 시간 표시만 갱신한다.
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
            row.UI.SetSecondaryText(seconds >= 0 ? $"{seconds / 60:00}:{seconds % 60:00}" : "AD");
        }
    }
}
