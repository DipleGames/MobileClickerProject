using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>성소의 정령을 터치하면 먹이를 시작하거나 멈추고 확정한 진행도를 원형 게이지에 표시한다.</summary>
public sealed class SpiritAwakeningView : MonoBehaviour
{
    [SerializeField] private Image _basePortrait; // 원본 이미지의 투명 여백을 보정한 기본 정령의 표시 영역이다.
    [SerializeField] private Image _portrait; // 각성 단계의 전용 초상화를 표시하는 영역이다.
    [SerializeField] private TMP_Text _grade; // 기본 정령과 각성 단계를 표시한다.
    [SerializeField] private TMP_Text _progress; // 원형 게이지 하단에 먹이 수량과 천장을 표시한다.
    [SerializeField] private Image _fill; // 진행도에 따라 시계 방향으로 차오르는 원형 게이지다.
    [SerializeField] private RectTransform _sparkPivot; // 게이지 끝에서 빛나는 별의 회전 중심이다.
    [SerializeField] private Image _essenceIcon; // 광산과 인벤토리에서 공유하는 먹이 아이콘이다.
    [SerializeField] private TMP_Text _owned; // 정령의 정수 보유 수량이다.
    [SerializeField] private Button _feed; // 정령을 직접 눌러 연속 먹이를 시작하거나 멈추는 터치 영역이다.
    [SerializeField] private TMP_Text _feedLabel; // 성소 아래에 조작 방법 또는 중단 사유를 표시한다.
    [SerializeField] private GameObject _touchHint; // 터치할 수 있을 때만 보여 주는 손 모양이다.
    [SerializeField] private SpiritFeedingEffect _effect; // 한 개를 정산할 때마다 재생하는 흡수 연출이다.

    [SerializeField] private Button _openEffects; // 정수를 소모하지 않고 효과를 확인하는 버튼이다.
    [SerializeField] private SpiritAwakeningEffectsView _effectsView; // 현재 보너스와 단계별 효과의 조회 패널이다.
    [SerializeField] private SpiritTranscendencePreview _transcendence; // 초월 해금 후 조합 비교와 슬롯 증폭을 담당한다.

    private SpiritAwakeningManager _awakening; // 현재 전투 프로필의 각성 상태다.
    private bool _feeding; // 첫 정산 전부터 반복을 끝낼 때까지 중복 시작을 막는다.
    private bool _awaitingEvolution; // 진화가 저장된 뒤 정수가 닿기 전까지 새 외형 노출과 재입력을 막는다.

#if UNITY_EDITOR
    public bool IsFeedingOrEvolving => _feeding || _awaitingEvolution;
#endif

    /// <summary>패널을 열면 현재 프로필과 먹이 입력, 효과 조회, 수량 변경을 연결한다.</summary>
    private void OnEnable()
    {
        _awakening = GameManager.Instance.Awakening;
        _awakening.Changed += HandleAwakeningChanged;
        _feed.onClick.AddListener(ToggleFeeding);
        _openEffects.onClick.AddListener(HandleEffectsClicked);
        RefreshDisplay();
    }

    /// <summary>메뉴를 떠나면 효과 창과 먹이 반복을 닫고 확정된 진화를 전투에 반영한다.</summary>
    private void OnDisable()
    {
        _feed.onClick.RemoveListener(ToggleFeeding);
        _openEffects.onClick.RemoveListener(HandleEffectsClicked);
        _effectsView.HidePanel();
        _awakening.Changed -= HandleAwakeningChanged;
        StopFeeding();
        if (_awaitingEvolution)
        {
            RevealEvolution();
        }
    }

    /// <summary>먹이 처리 중에는 저장 직후 발생한 수량 이벤트로 다음 외형이 먼저 표시되지 않게 한다.</summary>
    private void HandleAwakeningChanged()
    {
        if (!_feeding && !_awaitingEvolution)
        {
            RefreshDisplay();
        }
    }

    /// <summary>정수가 닿거나 패널을 닫을 때 전투 정령과 패널을 확정된 단계로 바꾼다.</summary>
    private void RevealEvolution()
    {
        _awaitingEvolution = false;
        _awakening.ApplyCurrentAppearance();
        if (isActiveAndEnabled)
        {
            RefreshDisplay();
        }
    }

    /// <summary>앱 복귀 직후 플레이어의 입력 없이 정수가 소모되지 않게 한다.</summary>
    private void OnApplicationPause(bool paused)
    {
        if (paused && _feeding)
        {
            StopFeeding();
            RefreshDisplay();
        }
    }

    /// <summary>효과를 조회하는 동안 추가 정수가 소모되지 않도록 자동 먹이를 먼저 멈춘다.</summary>
    private void HandleEffectsClicked()
    {
        if (_awaitingEvolution)
        {
            return;
        }
        if (_feeding)
        {
            StopFeeding();
            RefreshDisplay();
        }
        _effectsView.ShowPanel(_awakening);
    }

    /// <summary>정령을 누르면 즉시 먹이를 주고 다시 누르면 남은 정수를 보존한다.</summary>
    private void ToggleFeeding()
    {
        if (_feeding)
        {
            StopFeeding();
            RefreshDisplay();
            return;
        }
        if (!_awaitingEvolution && _awakening.CanFeed && !GameManager.Instance.IsPaused)
        {
            _feeding = true;
            StartCoroutine(FeedRoutine());
        }
    }

    /// <summary>진행 중인 반복을 취소하고 다음 입력을 받을 수 있게 한다.</summary>
    private void StopFeeding()
    {
        StopAllCoroutines();
        _feeding = false;
    }

    /// <summary>저장한 정수만 흡수시키고 진화 시 다음 외형을 도착 순간에 공개한다. 저장 실패는 터치 안내 자리에 표시한다.</summary>
    private IEnumerator FeedRoutine()
    {
        float interval = _awakening.FeedInterval;
        var delay = new WaitForSeconds(interval);
        string saveError = null;
        while (_awakening.CanFeed && GameManager.Instance.IsGameInitialized && !GameManager.Instance.IsPaused)
        {
            if (!_awakening.TryFeed(out SpiritFeedResult result))
            {
                saveError = SaveManager.Instance.CloudSaveService.RequiresLobby
                    ? "로비에서 저장본을 선택하세요" : "저장 실패 · 정수 소모 없음";
                break;
            }

            if (result != SpiritFeedResult.Progress)
            {
                _feeding = false;
                _awaitingEvolution = true;
                RefreshFeedingControls();
                _effect.PlayAbsorption(_awakening.Essence.Icon, interval, RevealEvolution);
                yield break;
            }

            _effect.PlayAbsorption(_awakening.Essence.Icon, interval);
            if (!_awakening.CanFeed)
            {
                break;
            }
            RefreshDisplay();
            yield return delay;
        }

        _feeding = false;
        RefreshDisplay();
        if (saveError != null)
        {
            _touchHint.SetActive(false);
            _feedLabel.text = saveError;
        }
    }

    /// <summary>외형과 게이지를 갱신하고 진화 연출 뒤에 현재 프로필의 초월 조합을 연결한다.</summary>
    private void RefreshDisplay()
    {
        int grade = _awakening.CurrentGrade;
        bool max = _awakening.IsMaxGrade;
        int required = _awakening.RequiredFeedCount;
        int count = _awakening.FeedCount;
        Image current = grade == 0 ? _basePortrait : _portrait;
        current.sprite = _awakening.GetAppearance(grade)?.Portrait;
        _basePortrait.gameObject.SetActive(grade == 0);
        _portrait.gameObject.SetActive(grade != 0);
        _grade.text = grade == 0 ? "기본 정령" : $"각성 {grade}단계";
        _progress.text = max ? "MAX" : $"{count} / {required}";
        float ratio = max ? 1f : required > 0 ? Mathf.Clamp01((float)count / required) : 0f;
        _fill.fillAmount = ratio;
        _sparkPivot.localRotation = Quaternion.Euler(0f, 0f, -360f * ratio);
        _sparkPivot.gameObject.SetActive(ratio > 0f);
        RefreshFeedingControls();
        if (_transcendence != null)
        {
            bool unlocked = max && _awakening.Effects.IsTranscendenceUnlocked;
            _grade.gameObject.SetActive(!unlocked);
            _feedLabel.gameObject.SetActive(!unlocked);
            if (unlocked)
            {
                _transcendence.Bind(_awakening);
            }
            _transcendence.gameObject.SetActive(unlocked);
        }
    }

    /// <summary>정수 아이콘 옆에 보유 수량을 표시하고 먹이와 효과 조회의 입력 상태를 갱신한다.</summary>
    private void RefreshFeedingControls()
    {
        _essenceIcon.sprite = _awakening.Essence != null ? _awakening.Essence.Icon : null;
        _owned.text = _awakening.EssenceCount.ToString("N0");
        _openEffects.interactable = !_awaitingEvolution;
        _feed.interactable = !_awaitingEvolution && (_feeding || _awakening.CanFeed);
        _touchHint.SetActive(_feed.interactable);
        if (_awaitingEvolution)
        {
            _feedLabel.text = string.Empty;
            return;
        }
        if (!_feed.interactable)
        {
            _feedLabel.text = _awakening.Effects.IsTranscendenceUnlocked
                ? "정령 초월 해금" : _awakening.IsMaxGrade ? "각성 완료" : "정수 부족";
            return;
        }
        _feedLabel.text = _feeding ? "다시 터치해 먹이 중단" : "정령을 터치해 먹이 주기";
    }
}
