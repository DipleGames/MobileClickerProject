using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Serialization;

/// <summary>정수 광산에서 전투 화면을 전환하고 진행 중 예상 수량과 종료 시 실제 지급 결과를 표시한다.</summary>
public sealed class EssenceMineView : MonoBehaviour
{
    [SerializeField] private Image _background; // 스테이지와 공유하는 배경이다.
    [SerializeField] private Image _ground; // 스테이지와 공유하는 지면이다.
    [SerializeField] private Sprite _cavern; // 광산 내부 배경이다.
    [SerializeField] private Sprite _floor; // 광산 발판과 바닥이다.
    [SerializeField] private Image _target; // 광맥의 균열 단계를 덮어쓸 전투 대상 이미지다.
    [SerializeField] private MineImpactView _impact; // 광맥의 피격 지점에서 튀는 결정 파편이다.
    [SerializeField] private Sprite _cracked; // 균열이 발생한 광맥이다.
    [SerializeField] private Sprite _fractured; // 파괴 직전의 광맥이다.
    [SerializeField] private TMP_Text _stageName; // 기존 스테이지 명패다.
    [SerializeField] private GameObject[] _normalPanels; // 광산을 이용하는 동안에만 숨길 일반 HUD다.
    [SerializeField] private GameObject _header; // 채굴 타이머와 진행 게이지 영역이다.
    [SerializeField] private GameObject _summary; // 예상 정수와 중단 버튼 영역이다.
    [SerializeField] private TMP_Text _timer; // 남은 시간을 0.1초 단위로 표시한다.
    [SerializeField] private TMP_Text _progress; // 광맥에 가한 피해 비율이다.
    [SerializeField] private RectTransform[] _segments; // 왼쪽부터 채우는 채굴률 게이지 조각이다.
    [SerializeField] private Image _rewardIcon; // 채굴 중 표시할 보상 아이템의 그림이다.
    [SerializeField] private TMP_Text _estimate; // 현재 확보 가능한 예상 정수 개수다.
    [SerializeField] private TMP_Text _next; // 다음 보상 구간까지 필요한 채굴률이다.
    [SerializeField] private Button _stop; // 조기 종료 요청 버튼이다.
    [SerializeField] private GameObject _result; // 수동 정산 확인과 채굴 결과를 표시하는 공용 화면이다.
    [SerializeField] private TMP_Text _resultTitle; // 정산 확인과 결과를 구분하는 제목이다.
    [SerializeField] private Button _continueMining; // 정산을 취소하고 채굴을 계속한다.
    [SerializeField] private Button _confirmStop; // 현재 채굴량으로 정산을 확정한다.
    [SerializeField] private TMP_Text _resultPercent; // 최종 채굴률이다.
    [SerializeField] private Image _resultIcon; // 결과 화면의 지급 아이템 그림이다.
    [FormerlySerializedAs("_resultEstimate")]
    [SerializeField] private TMP_Text _resultReward; // 인벤토리에 실제로 추가한 수량이다.
    [SerializeField] private TMP_Text _resultNotice; // 지급 후 보유량 또는 지급 실패 안내다.
    private string _rewardName; // 이번 도전의 보상 아이템 이름이다.
    [SerializeField] private Button _return; // 원래 스테이지로 돌아가는 버튼이다.

    private Color _previousTint; // 지역별 배경의 기존 투명도와 색을 보존한다.
    private bool[] _previousVisibility; // 입장 전 각 패널의 표시 여부다.
    private int _lastTenths; // 같은 표시 시간에 문자열을 다시 만들지 않는다.
    private int _lastPercent; // 정수 채굴률이 바뀔 때만 수치 안내를 갱신한다.

    public event Action StopRequested; // 플레이어가 채굴 종료를 선택했다.
    public event Action ReturnRequested; // 플레이어가 결과를 확인했다.

    /// <summary>패널 상태를 기록할 공간을 준비하고 정산 확인, 취소와 복귀 입력을 연결한다.</summary>
    private void Awake()
    {
        _previousVisibility = new bool[_normalPanels.Length];
        _stop.onClick.AddListener(HandleStopClicked);
        _continueMining.onClick.AddListener(CloseStopConfirmation);
        _confirmStop.onClick.AddListener(HandleConfirmStopClicked);
        _return.onClick.AddListener(HandleReturnClicked);
    }

    /// <summary>씬에서 제거될 때 정산과 복귀 버튼의 입력 연결을 해제한다.</summary>
    private void OnDestroy()
    {
        if (_stop != null)
        {
            _stop.onClick.RemoveListener(HandleStopClicked);
        }
        if (_continueMining != null)
        {
            _continueMining.onClick.RemoveListener(CloseStopConfirmation);
        }
        if (_confirmStop != null)
        {
            _confirmStop.onClick.RemoveListener(HandleConfirmStopClicked);
        }
        if (_return != null)
        {
            _return.onClick.RemoveListener(HandleReturnClicked);
        }
    }

    /// <summary>채굴을 잠시 멈추고 현재 예상 보상과 도전 종료 여부를 확인한다.</summary>
    private void HandleStopClicked()
    {
        GameManager.Instance.PauseGame();
        _resultTitle.text = "지금 정산할까요?";
        _resultReward.text = _estimate.text;
        _resultPercent.text = _progress.text;
        _resultNotice.text = "정산하면 오늘의 도전이 끝나요.";
        _return.gameObject.SetActive(false);
        _continueMining.gameObject.SetActive(true);
        _confirmStop.gameObject.SetActive(true);
        _result.SetActive(true);
    }

    /// <summary>확인창을 닫고 남은 채굴 시간과 전투를 재개한다.</summary>
    private void CloseStopConfirmation()
    {
        _result.SetActive(false);
        _continueMining.gameObject.SetActive(false);
        _confirmStop.gameObject.SetActive(false);
        _return.gameObject.SetActive(true);
        GameManager.Instance.ResumeGame();
    }

    /// <summary>정산을 확정한 경우에만 채굴 중단 요청을 전투에 전달한다.</summary>
    private void HandleConfirmStopClicked()
    {
        CloseStopConfirmation();
        StopRequested?.Invoke();
    }

    /// <summary>결과 확인 요청을 전투에 전달한다.</summary>
    private void HandleReturnClicked()
    {
        ReturnRequested?.Invoke();
    }

    /// <summary>기존 패널 상태를 기억하고 광산 배경과 보상 아이콘을 설정하고 파손 단계와 파편을 초기화한다.</summary>
    public void ShowMine(DungeonConfig config)
    {
        _lastTenths = -1;
        _lastPercent = -1;
        _impact.Begin(_target.material);
        for (int i = 0; i < _normalPanels.Length; i++)
        {
            _previousVisibility[i] = _normalPanels[i].activeSelf;
            _normalPanels[i].SetActive(false);
        }

        _previousTint = _background.color;
        _background.color = Color.white;
        _background.sprite = _cavern;
        _ground.sprite = _floor;
        _stageName.text = config.DisplayName;
        _rewardName = config.RewardName;
        _rewardIcon.sprite = config.RewardItem.Icon;
        _resultIcon.sprite = config.RewardItem.Icon;
        _header.SetActive(true);
        _summary.SetActive(true);
        _stop.gameObject.SetActive(true);
    }

    /// <summary>남은 시간의 소수 첫째 자리까지 올림하여 종료 전에 0초가 표시되지 않게 한다.</summary>
    public void SetTime(float seconds)
    {
        int tenths = Mathf.CeilToInt(seconds * 10f);
        if (_lastTenths != tenths)
        {
            _lastTenths = tenths;
            _timer.text = $"{tenths / 10}.{tenths % 10}초";
        }
    }

    /// <summary>직격 파편은 매번 판정하고 외형과 게이지, 보상 안내는 채굴률이 달라질 때만 갱신한다.</summary>
    public void SetProgress(int percent, int estimate, int next, bool isDirectHit)
    {
        _impact.UpdateDamageStage(percent, isDirectHit);
        if (_lastPercent == percent)
        {
            return;
        }

        _lastPercent = percent;
        for (int i = 0; i < _segments.Length; i++)
        {
            float ratio = Mathf.Clamp01(percent * _segments.Length / 100f - i);
            _segments[i].localScale = new Vector3(ratio, 1f, 1f);
        }
        _target.overrideSprite = _impact.IsSplit ? _fractured : _impact.HasCracks ? _cracked : null;
        _progress.text = $"채굴률  {percent}%";
        _estimate.text = $"예상 정수  {estimate}개";
        _next.text = percent == 100 ? "채굴 완료" : $"다음 정수까지  {next}%";
    }

    /// <summary>남은 확인창을 닫고 실제 지급 결과를 표시하며 광맥 파괴 시에만 파편 연출을 기다린다.</summary>
    public void ShowResult(int percent, int received, int owned, bool granted)
    {
        if (_result.activeSelf)
        {
            CloseStopConfirmation();
        }
        _stop.gameObject.SetActive(false);
        _summary.SetActive(false);
        _header.SetActive(false);
        _resultTitle.text = "채굴 결과";
        _resultPercent.text = $"최종 채굴률  {percent}%";
        _resultReward.text = $"{_rewardName}  {received}개 획득";
        _resultNotice.text = granted ? $"현재 보유  {owned:N0}개" : "정산 실패 · 입장 횟수 유지";
        if (percent == 100)
        {
            StartCoroutine(ShowResultAfterBreak());
            return;
        }
        _result.SetActive(true);
    }

    /// <summary>마지막 결정이 흩어진 뒤 결과창으로 광맥을 가린다.</summary>
    private IEnumerator ShowResultAfterBreak()
    {
        yield return new WaitForSeconds(0.45f);
        _result.SetActive(true);
    }

    /// <summary>광맥과 파편을 숨기고 기존 전투 패널의 표시 상태를 복원한다.</summary>
    public void HideMine()
    {
        _result.SetActive(false);
        _impact.gameObject.SetActive(false);
        _background.color = _previousTint;
        _target.overrideSprite = null;
        for (int i = 0; i < _normalPanels.Length; i++)
        {
            _normalPanels[i].SetActive(_previousVisibility[i]);
        }
    }
}
