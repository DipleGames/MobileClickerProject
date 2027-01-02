using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>환생과 영혼의 각인 탭, 초기화 확인 및 이번 팝업이 멈춘 전투의 재개를 담당한다.</summary>
public sealed class RebirthPopup : Popup
{
    [SerializeField] private Button _openButton; // 전투 화면 오른쪽의 환생 진입 버튼이다.
    [SerializeField] private ContentUnlockNotice _unlock; // 최초 환생 해금 문구와 도착할 HUD 아이콘이다.
    [SerializeField] private GameObject _entryBadge; // 환생 기준 도달 또는 각인 강화 가능 알림이다.
    [SerializeField] private Button _close; // 두 탭에서 공통으로 사용하는 닫기 버튼이다.
    [SerializeField] private Button _rebirthTab; // 이번 회차의 환생 보상을 보여 준다.
    [SerializeField] private Button _treeTab; // 영구 각인과 분배 화면을 보여 준다.
    [SerializeField] private Sprite _activeTab; // 선택 중인 탭의 금색 테두리다.
    [SerializeField] private Sprite _inactiveTab; // 선택되지 않은 탭의 배경이다.
    [SerializeField] private GameObject _treeBadge; // 강화 가능한 각인이 있을 때 탭에 표시한다.
    [SerializeField] private GameObject _preview; // 예상 보상과 환생 실행 버튼 영역이다.
    [SerializeField] private GameObject _tree; // 영혼의 각인 화면이다.
    [SerializeField] private RebirthTreeView _treeView; // 각인 선택과 분배 표시를 관리한다.
    [SerializeField] private TMP_Text _stage; // 영혼석 계산에 쓰는 회차 정산 최고층과 계층이다.
    [SerializeField] private TMP_Text _reward; // 지급 예정 영혼석이다.
    [SerializeField] private TMP_Text _level; // 영혼의 각인 레벨 변화다.
    [SerializeField] private TMP_Text _damage; // 최종 데미지 배율 변화다.
    [SerializeField] private TMP_Text _points; // 사용 가능한 포인트 변화다.
    [SerializeField] private TMP_Text _hint; // 환생 조건이나 저장 차단 이유다.
    [SerializeField] private Button _rebirth; // 초기화와 유지 항목을 먼저 보여 준다.
    [SerializeField] private GameObject _confirmation; // 최종 확인 전 뒤쪽 버튼을 가리는 전체 화면이다.
    [SerializeField] private TMP_Text _confirmReward; // 최종 확인창 상단에 표시하는 영혼석 획득량이다.
    [SerializeField] private TMP_Text _confirmStage; // 이번 생 최고층과 환생 후 시작 층을 표시한다.
    [SerializeField] private Button _cancel; // 저장하지 않고 미리보기로 돌아간다.
    [SerializeField] private Button _confirm; // 확인한 회차에 한해 환생을 시작한다.
    [SerializeField] private RebirthCast _cast; // 일시정지 상태에서도 진행되는 시전 연출이다.
    [SerializeField] private GameObject _result; // 새 전투에서 한 번 표시하는 결과창이다.
    [SerializeField] private TMP_Text _resultReward; // 확정된 영혼석과 영혼의 각인 결과다.
    [SerializeField] private Button _distribute; // 결과창을 닫고 각인을 분배한다.

    private static long _completedReward; // 새 씬의 결과창에 한 번만 전달하는 영혼석 지급량이다.
    private Image _entryHitArea; // 아이콘과 글자를 포함한 버튼 전체의 터치 범위다.
    private RebirthService _service; // 전투 초기화 이후에 사용할 환생 서비스다.
    private StageManager _stageManager; // 최초 도달 알림을 구독하는 전투 씬의 스테이지 관리자다.
    private int _confirmedStage; // 환생 확정 시 위치가 바뀌지 않았는지 확인할 실제 현재 층이다.
    private long _confirmedReward; // 확인창에 표시한 회차 정산 최고층 기준 영혼석 수량이다.
    private bool _casting; // 시전 중 중복 입력과 팝업 종료를 차단한다.
    private bool _pausedByPopup; // 직접 정지한 전투만 재개한다.
    private string _saveBlockMessage; // 열린 탭에 마지막으로 반영한 저장 제한 안내다.

    /// <summary>전투 복원 후 해금 상태와 팝업 입력을 연결하고 직전 환생 지급량이 있으면 결과를 연다.</summary>
    private IEnumerator Start()
    {
        _openButton.interactable = false;
        while (!GameManager.Instance.IsGameInitialized)
        {
            yield return null;
        }

        _service = GameManager.Instance.Rebirth;
        _stageManager = StageManager.Instance;
        BindUnlock();
        _treeView.Bind(_service);

        _close.onClick.AddListener(Close);
        _rebirthTab.onClick.AddListener(ShowPreview);
        _treeTab.onClick.AddListener(ShowTree);

        _rebirth.onClick.AddListener(ShowConfirmation);
        _cancel.onClick.AddListener(HideConfirmation);
        _confirm.onClick.AddListener(HandleConfirmClicked);
        _distribute.onClick.AddListener(HideResult);

        if (_completedReward > 0)
        {
            ShowRebirthResult();
        }
    }

    /// <summary>저장에 성공한 영혼석 지급량과 복원된 각인 정보를 한 번 표시하고 뒤에 분배 화면을 열어 둔다.</summary>
    private void ShowRebirthResult()
    {
        // 씬이 바뀐 뒤 정산 최고층은 이미 1층이므로 확정한 수량을 그대로 표시한다.
        long reward = _completedReward;
        _completedReward = 0;

        Open();
        ShowTree();

        RebirthProgress progress = _service.Progress;
        _resultReward.text = $"영혼석  <color=#85EFFF>+{reward:N0}</color>\n" +
            $"영혼의 각인  Lv.{progress.Level}\n" +
            $"최종 데미지  <color=#74FFDA>+{progress.BonusPercent:#,0.##}%</color>\n" +
            $"분배 포인트  {progress.Points}";

        _result.SetActive(true);
        AudioManager.Instance.PlaySoundEffect(SoundEffectId.RewardClaim);
    }

    /// <summary>저장 기록을 복원하기 전에는 버튼을 숨기고, 다시 켜지면 해금 상태를 복구한다.</summary>
    private void OnEnable()
    {
        _entryHitArea = _openButton.GetComponent<Image>();
        _openButton.onClick.AddListener(Open);
        if (_service == null)
        {
            _openButton.gameObject.SetActive(false);
            return;
        }
        BindUnlock();
    }

    /// <summary>기존 최고층 또는 환생 기록으로 열린 버튼은 재생 없이 복구하고 잠겨 있을 때만 새 기록을 기다린다.</summary>
    private void BindUnlock()
    {
        bool unlocked = _service.IsUnlocked;
        _openButton.gameObject.SetActive(unlocked);
        if (!unlocked)
        {
            _stageManager.OnHighestStageChanged += HandleHighestStageChanged;
        }
    }

    /// <summary>첫 환생 기준을 넘은 순간에만 공통 연출에 버튼 공개를 맡긴다.</summary>
    private void HandleHighestStageChanged(int stage)
    {
        if (stage < RebirthConfig.Current.firstStage)
        {
            return;
        }
        _stageManager.OnHighestStageChanged -= HandleHighestStageChanged;
        HUDManager.Instance.ContentUnlocks.Enqueue(_unlock, $"{stage}층 도달", _openButton.gameObject);
    }

    /// <summary>최고층과 HUD 버튼 구독을 풀고 중단된 시전과 일시정지를 정리한다.</summary>
    private void OnDisable()
    {
        if (_stageManager != null)
        {
            _stageManager.OnHighestStageChanged -= HandleHighestStageChanged;
        }
        if (_openButton != null)
        {
            _openButton.onClick.RemoveListener(Open);
        }
        StopAllCoroutines();
        _casting = false;
        if (_pausedByPopup && GameManager.Instance != null)
        {
            GameManager.Instance.ResumeGame();
        }
        _pausedByPopup = false;
    }

    /// <summary>저장 제한이 바뀌면 열린 탭을 갱신하고 전투 상태와 각인 강화 가능 여부로 진입과 알림을 제어한다.</summary>
    private void Update()
    {
        if (_service == null || !_openButton.gameObject.activeInHierarchy)
        {
            return;
        }

        if (_pausedByPopup && !_casting && _saveBlockMessage != _service.SaveBlockMessage)
        {
            _saveBlockMessage = _service.SaveBlockMessage;
            if (_tree.activeSelf)
            {
                _treeView.RefreshSelection();
            }
            else
            {
                if (_confirmation.activeSelf)
                {
                    HideConfirmation();
                }
                ShowPreview();
            }
        }

        // 계층 보스전이나 던전에서는 비활성 버튼이 뒤쪽 전투 입력까지 막지 않게 한다.
        GameManager game = GameManager.Instance;
        bool canOpenPopup = game.IsGameInitialized && !game.IsPaused && _service.CanOpen;
        if (_openButton.interactable != canOpenPopup)
        {
            _openButton.interactable = canOpenPopup;
        }
        _entryHitArea.raycastTarget = canOpenPopup;

        // 환생 기준에 못 미쳐도 강화할 수 있는 각인이 있으면 분배를 안내한다.
        RebirthProgress progress = _service.Progress;
        bool canUpgradeImprint = _treeView.CanUpgradeAnyImprint(progress);
        bool reachedMinimumStage = _service.CurrentStage >= progress.MinimumStage;
        bool showEntryBadge = canOpenPopup && (canUpgradeImprint || reachedMinimumStage);
        if (_entryBadge.activeSelf != showEntryBadge)
        {
            _entryBadge.SetActive(showEntryBadge);
        }

        if (_treeBadge.activeSelf != canUpgradeImprint)
        {
            _treeBadge.SetActive(canUpgradeImprint);
        }
    }

    /// <summary>해금 후에는 현재 층이 환생 기준보다 낮아도 각인을 관리할 수 있도록 팝업을 연다.</summary>
    public override void Open()
    {
        GameManager game = GameManager.Instance;
        if (_service == null || !_openButton.gameObject.activeInHierarchy || !game.IsGameInitialized ||
            game.IsPaused || !_service.CanOpen || _pausedByPopup)
        {
            return;
        }
        game.PauseGame();
        _pausedByPopup = true;
        base.Open();
        ShowPreview();
    }

    /// <summary>최종 확인과 시전 중에는 뒤쪽 닫기 입력을 무시한다.</summary>
    public override void Close()
    {
        if (_casting || !_pausedByPopup || _confirmation.activeSelf || _result.activeSelf)
        {
            return;
        }
        base.Close();
        _pausedByPopup = false;
        GameManager.Instance.ResumeGame();
    }

    /// <summary>선택한 탭의 배경과 본문, 해당 탭에서만 쓰는 하단 버튼을 함께 바꾼다.</summary>
    private void SetTreeVisible(bool showTree)
    {
        _treeTab.image.sprite = showTree ? _activeTab : _inactiveTab;
        _rebirthTab.image.sprite = showTree ? _inactiveTab : _activeTab;
        _tree.SetActive(showTree);
        _preview.SetActive(!showTree);
    }

    /// <summary>각인 트리에서 영혼의 각인과 분배 가능 포인트를 먼저 보여 준다.</summary>
    private void ShowTree()
    {
        SetTreeVisible(true);
        _treeView.ShowSoul();
    }

    /// <summary>이번 생 최고층에 따른 보상과 각인 변화를 표시하고 자동 저장 확인과 로비 선택, 층 조건을 구분한다.</summary>
    private void ShowPreview()
    {
        SetTreeVisible(false);

        // 잠긴 상태에서는 다음 기록도 현재 값이므로 보너스가 오르는 것처럼 표시되지 않는다.
        RebirthProgress current = _service.Progress;
        int currentStage = _service.CurrentStage;
        int rewardStage = _service.RewardStage;
        bool canEarnReward = current.TryRebirth(currentStage, rewardStage, out RebirthProgress next);
        int layer = StageProgression.GetClearedLayerCount(rewardStage) + 1;
        string prefix = rewardStage > currentStage ? "이번 생 최고층 " : "";
        _stage.text = $"{prefix}{rewardStage:N0}층  ×  제{layer}계층";
        _reward.text = canEarnReward ? $"+{next.totalStones - current.totalStones:N0}" : "잠김";

        _level.text = $"Lv.{current.Level}   →   <color=#77FFDC>Lv.{next.Level}</color>";
        _damage.text = $"×{current.DamageMultiplier:N2}   →   <color=#77FFDC>×{next.DamageMultiplier:N2}</color>";
        _points.text = $"{current.Points}   →   <color=#77FFDC>{next.Points}</color>";

        // 저장 충돌이 있으면 보상 미리보기만 허용한다.
        _saveBlockMessage = _service.SaveBlockMessage;
        _rebirth.interactable = canEarnReward && _saveBlockMessage == null;
        if (_saveBlockMessage != null)
        {
            _hint.text = _saveBlockMessage;
        }
        else if (!canEarnReward)
        {
            int minimumStage = current.MinimumStage;
            bool requiresLayerClear = current.count > 0 && StageProgression.IsLayerEntrance(minimumStage - 1);
            _hint.text = requiresLayerClear
                ? $"{StageProgression.GetClearedLayerCount(minimumStage)}계층 돌파 후 환생할 수 있습니다."
                : $"{minimumStage}층부터 환생할 수 있습니다.";
        }
        else
        {
            _hint.text = "환생 후 1층에서 다시 시작합니다.";
        }
    }

    /// <summary>저장 제한이 없을 때 이번 생 최고층 기준 영혼석과 1층 복귀 안내를 표시하고 현재 층을 기록한다.</summary>
    private void ShowConfirmation()
    {
        if (_service.SaveBlockMessage != null)
        {
            ShowPreview();
            return;
        }
        int rewardStage = _service.RewardStage;
        _confirmedStage = _service.CurrentStage;
        _confirmedReward = RebirthProgress.GetReward(rewardStage);
        _confirmReward.text = $"+{_confirmedReward:N0}";
        _confirmStage.text = $"<color=#DED3EC>{rewardStage:N0}층  →  </color>1층";
        _confirmation.SetActive(true);
    }

    /// <summary>취소한 층과 보상 수량을 비우고 미리보기로 돌아간다.</summary>
    private void HideConfirmation()
    {
        _confirmedStage = 0;
        _confirmedReward = 0;
        _confirmation.SetActive(false);
    }

    /// <summary>최종 확인 시 저장 제한과 전투 상태를 다시 확인하고 한 번만 연출을 재생한다.</summary>
    private void HandleConfirmClicked()
    {
        if (!_casting && _confirmation.activeSelf && _service.CanOpen && _service.SaveBlockMessage == null)
        {
            _casting = true;
            _confirmation.SetActive(false);
            StartCoroutine(PlayRebirthRoutine());
        }
    }

    /// <summary>시전 후 저장에 성공하면 지급량을 전달하고 실패하면 현재 회차에서 저장 제한이나 실패 사유를 표시한다.</summary>
    private IEnumerator PlayRebirthRoutine()
    {
        // 시전 중에는 팝업만 숨기고 전투는 계속 멈춰 둔다.
        base.Close();
        yield return _cast.PlayRoutine();

        if (GameManager.Instance.TryRestartAfterRebirth(_confirmedStage, _confirmedReward))
        {
            _completedReward = _confirmedReward;
            yield break;
        }

        // 저장 실패 시 시전 화면의 입력 차단을 풀고 재시도를 허용한다.
        _casting = false;
        _cast.Hide();
        base.Open();
        ShowPreview();
        _hint.text = _saveBlockMessage ?? "환생을 저장하지 못했습니다. 기존 진행이 유지됩니다.";
    }

    /// <summary>환생 완료 안내를 닫고 열린 각인 트리에서 바로 분배할 수 있게 한다.</summary>
    private void HideResult()
    {
        _result.SetActive(false);
    }
}
