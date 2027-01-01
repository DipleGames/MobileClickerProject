using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>환생과 영혼의 각인 탭, 초기화 확인 및 이번 팝업이 멈춘 전투의 재개를 담당한다.</summary>
public sealed class RebirthPopup : Popup
{
    [SerializeField] private Button _openButton; // 전투 화면 오른쪽의 환생 진입 버튼이다.
    [SerializeField] private GameObject _entryBadge; // 환생 가능 또는 분배 포인트 알림이다.
    [SerializeField] private Button _close; // 두 탭에서 공통으로 사용하는 닫기 버튼이다.
    [SerializeField] private Button _rebirthTab; // 이번 회차의 환생 보상을 보여 준다.
    [SerializeField] private Button _treeTab; // 영구 각인과 분배 화면을 보여 준다.
    [SerializeField] private Sprite _activeTab; // 선택 중인 탭의 금색 테두리다.
    [SerializeField] private Sprite _inactiveTab; // 선택되지 않은 탭의 배경이다.
    [SerializeField] private GameObject _treeBadge; // 남은 포인트가 있을 때 탭에 표시한다.
    [SerializeField] private GameObject _preview; // 예상 보상과 환생 실행 버튼 영역이다.
    [SerializeField] private GameObject _tree; // 영혼의 각인 화면이다.
    [SerializeField] private RebirthTreeView _treeView; // 각인 선택과 분배 표시를 관리한다.
    [SerializeField] private TMP_Text _stage; // 이번 회차의 층과 계층이다.
    [SerializeField] private TMP_Text _reward; // 지급 예정 영혼석이다.
    [SerializeField] private TMP_Text _level; // 영혼의 각인 레벨 변화다.
    [SerializeField] private TMP_Text _damage; // 최종 데미지 배율 변화다.
    [SerializeField] private TMP_Text _points; // 사용 가능한 포인트 변화다.
    [SerializeField] private TMP_Text _hint; // 환생 조건이나 저장 차단 이유다.
    [SerializeField] private Button _rebirth; // 초기화와 유지 항목을 먼저 보여 준다.
    [SerializeField] private GameObject _confirmation; // 최종 확인 전 뒤쪽 버튼을 가리는 전체 화면이다.
    [SerializeField] private TMP_Text _confirmReward; // 최종 확인창 상단에 표시하는 영혼석 획득량이다.
    [SerializeField] private TMP_Text _confirmStage; // 초기화 목록에 표시하는 현재 층과 환생 후 시작 층이다.
    [SerializeField] private Button _cancel; // 저장하지 않고 미리보기로 돌아간다.
    [SerializeField] private Button _confirm; // 확인한 회차에 한해 환생을 시작한다.
    [SerializeField] private RebirthCast _cast; // 일시정지 상태에서도 진행되는 시전 연출이다.
    [SerializeField] private GameObject _result; // 새 전투에서 한 번 표시하는 결과창이다.
    [SerializeField] private TMP_Text _resultReward; // 확정된 영혼석과 영혼의 각인 결과다.
    [SerializeField] private Button _distribute; // 결과창을 닫고 각인을 분배한다.

    private static int _completedStage; // 씬 교체 직후 결과 표시용으로만 한 번 전달하는 층이다.
    private Image _entryHitArea; // 아이콘과 글자를 포함한 버튼 전체의 터치 범위다.
    private RebirthService _service; // 전투 초기화 이후에 사용할 환생 서비스다.
    private int _confirmedStage; // 확인창을 띄운 시점의 층이다.
    private bool _casting; // 시전 중 중복 입력과 팝업 종료를 차단한다.
    private bool _pausedByPopup; // 직접 정지한 전투만 재개한다.

    /// <summary>전투 복원을 기다렸다가 팝업 입력을 연결하고 환생으로 돌아온 경우에만 결과를 연다.</summary>
    private IEnumerator Start()
    {
        _openButton.interactable = false;
        while (!GameManager.Instance.IsGameInitialized)
        {
            yield return null;
        }

        _service = GameManager.Instance.Rebirth;
        _treeView.Bind(_service);

        _close.onClick.AddListener(Close);
        _rebirthTab.onClick.AddListener(ShowPreview);
        _treeTab.onClick.AddListener(ShowTree);

        _rebirth.onClick.AddListener(ShowConfirmation);
        _cancel.onClick.AddListener(HideConfirmation);
        _confirm.onClick.AddListener(HandleConfirmClicked);
        _distribute.onClick.AddListener(HideResult);

        if (_completedStage > 0)
        {
            ShowRebirthResult();
        }
    }

    /// <summary>직전 환생의 영혼석과 복원된 각인 정보를 한 번 표시하고 뒤에 분배 화면을 열어 둔다.</summary>
    private void ShowRebirthResult()
    {
        // 씬이 바뀐 뒤 현재 층은 이미 1층이므로 보상은 환생을 확정했던 층으로 표시한다.
        int completedStage = _completedStage;
        _completedStage = 0;

        Open();
        ShowTree();

        RebirthProgress progress = _service.Progress;
        long reward = RebirthProgress.GetReward(completedStage);
        _resultReward.text = $"영혼석  <color=#85EFFF>+{reward:N0}</color>\n" +
            $"영혼의 각인  Lv.{progress.Level}\n" +
            $"최종 데미지  <color=#74FFDA>+{progress.BonusPercent:#,0.##}%</color>\n" +
            $"분배 포인트  {progress.Points}";

        _result.SetActive(true);
        AudioManager.Instance.PlaySoundEffect(SoundEffectId.RewardClaim);
    }

    /// <summary>프리팹 외부에 있는 HUD 버튼을 연결한다.</summary>
    private void OnEnable()
    {
        _entryHitArea = _openButton.GetComponent<Image>();
        _openButton.onClick.AddListener(Open);
    }

    /// <summary>HUD 버튼의 구독을 풀고 중단된 시전과 일시정지를 정리한다.</summary>
    private void OnDisable()
    {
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

    /// <summary>환생 진입 버튼의 터치 범위와 전투 화면 및 각인 탭의 알림을 갱신한다.</summary>
    private void Update()
    {
        if (_service == null)
        {
            return;
        }

        // 계층 보스전이나 던전에서는 비활성 버튼이 뒤쪽 전투 입력까지 막지 않게 한다.
        GameManager game = GameManager.Instance;
        bool canOpenPopup = game.IsGameInitialized && !game.IsPaused && _service.CanOpen;
        if (_openButton.interactable != canOpenPopup)
        {
            _openButton.interactable = canOpenPopup;
        }
        _entryHitArea.raycastTarget = canOpenPopup;

        // 환생 기준에 못 미쳐도 남은 포인트가 있으면 각인 분배를 안내한다.
        RebirthProgress progress = _service.Progress;
        bool hasPoints = progress.Points > 0;
        bool reachedMinimumStage = _service.Stage >= progress.MinimumStage;
        bool showEntryBadge = canOpenPopup && (hasPoints || reachedMinimumStage);
        if (_entryBadge.activeSelf != showEntryBadge)
        {
            _entryBadge.SetActive(showEntryBadge);
        }

        if (_treeBadge.activeSelf != hasPoints)
        {
            _treeBadge.SetActive(hasPoints);
        }
    }

    /// <summary>현재 층이 환생 기준보다 낮아도 각인을 관리할 수 있도록 팝업을 연다.</summary>
    public override void Open()
    {
        GameManager game = GameManager.Instance;
        if (_service == null || !game.IsGameInitialized || game.IsPaused || !_service.CanOpen || _pausedByPopup)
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

    /// <summary>환생 전후 수치를 비교하고 저장 상태와 전투 정산 여부에 따라 실행 버튼과 안내를 갱신한다.</summary>
    private void ShowPreview()
    {
        SetTreeVisible(false);

        // 잠긴 상태에서는 다음 기록도 현재 값이므로 보너스가 오르는 것처럼 표시되지 않는다.
        RebirthProgress current = _service.Progress;
        int stage = _service.Stage;
        bool canEarnReward = current.TryRebirth(stage, out RebirthProgress next);
        int layer = StageProgression.GetClearedLayerCount(stage) + 1;
        _stage.text = $"{stage:N0}층  ×  제{layer}계층";
        _reward.text = canEarnReward ? $"+{RebirthProgress.GetReward(stage):N0}" : "잠김";

        _level.text = $"Lv.{current.Level}   →   <color=#77FFDC>Lv.{next.Level}</color>";
        _damage.text = $"×{current.DamageMultiplier:N2}   →   <color=#77FFDC>×{next.DamageMultiplier:N2}</color>";
        _points.text = $"{current.Points}   →   <color=#77FFDC>{next.Points}</color>";

        // 보상을 미리 볼 수 있어도 저장 충돌이나 진행 중인 정산이 있으면 실행은 보류한다.
        _rebirth.interactable = canEarnReward && !_service.RequiresLobby && !_service.NeedsSettlement;
        if (_service.RequiresLobby)
        {
            _hint.text = "로비에서 저장 상태를 확인하세요.";
        }
        else if (_service.NeedsSettlement)
        {
            _hint.text = "현재 전투 정산을 마친 후 환생할 수 있습니다.";
        }
        else if (!canEarnReward)
        {
            _hint.text = $"{current.MinimumStage}층부터 환생할 수 있습니다.";
        }
        else
        {
            _hint.text = "환생 후 1층에서 다시 시작합니다.";
        }
    }

    /// <summary>확인 시점의 층을 기준으로 영혼석 보상과 1층 복귀를 표시한다. 진행은 확정 전까지 유지한다.</summary>
    private void ShowConfirmation()
    {
        _confirmedStage = _service.Stage;
        _confirmReward.text = $"+{RebirthProgress.GetReward(_confirmedStage):N0}";
        _confirmStage.text = $"<color=#DED3EC>{_confirmedStage:N0}층  →  </color>1층";
        _confirmation.SetActive(true);
    }

    /// <summary>취소한 회차를 비우고 보상 탭으로 돌아간다.</summary>
    private void HideConfirmation()
    {
        _confirmedStage = 0;
        _confirmation.SetActive(false);
    }

    /// <summary>최종 확인 시 한 번만 연출을 재생하고 현재 전투의 유효성을 다시 확인한다.</summary>
    private void HandleConfirmClicked()
    {
        if (!_casting && _confirmation.activeSelf && _service.CanOpen)
        {
            _casting = true;
            _confirmation.SetActive(false);
            StartCoroutine(PlayRebirthRoutine());
        }
    }

    /// <summary>시전 후 저장에 성공하면 새 씬에 환생 층을 전달하고 실패하면 현재 회차로 복귀한다.</summary>
    private IEnumerator PlayRebirthRoutine()
    {
        // 시전 중에는 팝업만 숨기고 전투는 계속 멈춰 둔다.
        base.Close();
        yield return _cast.PlayRoutine();

        if (GameManager.Instance.TryRestartAfterRebirth(_confirmedStage))
        {
            _completedStage = _confirmedStage;
            yield break;
        }

        // 저장 실패 시 시전 화면의 입력 차단을 풀고 재시도를 허용한다.
        _casting = false;
        _cast.Hide();
        base.Open();
        ShowPreview();
        _hint.text = "환생을 저장하지 못했습니다. 기존 진행이 유지됩니다.";
    }

    /// <summary>환생 완료 안내를 닫고 열린 각인 트리에서 바로 분배할 수 있게 한다.</summary>
    private void HideResult()
    {
        _result.SetActive(false);
    }
}
