using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>전투 화면에서 던전 목록과 선택한 던전의 입장 준비 화면을 전환한다.</summary>
public sealed class DungeonSelectionPopup : Popup
{
    [SerializeField] private Button _openButton; // 전투 화면 왼쪽 위의 던전 버튼이다.
    [SerializeField] private GameObject _entryBadge; // 입장할 수 있는 던전이 하나라도 있을 때 표시할 알림이다.
    [SerializeField] private Button _closeButton; // 현재 화면에서 팝업을 닫는 버튼이다.
    [SerializeField] private Button _backdropButton; // 팝업 밖의 전투 입력을 막고 바깥 터치로 닫는다.
    [SerializeField] private TMP_Text _title; // 목록과 입장 준비 화면의 공통 제목이다.
    [SerializeField] private GameObject _selection; // 두 탭과 스크롤 목록을 담는 영역이다.
    [SerializeField] private Button _dailyTab; // 일일 던전 목록을 여는 버튼이다.
    [SerializeField] private Button _weeklyTab; // 주간 던전 목록을 여는 버튼이다.
    [SerializeField] private ScrollRect _scroll; // 등록한 던전이 늘어나면 세로로 스크롤하는 목록이다.
    [SerializeField] private DungeonRow _template; // 목록에 필요한 수만큼 복제할 비활성 행이다.
    [SerializeField] private DungeonConfig[] _dungeons; // 각 탭 안에서 등록 순서대로 표시할 던전이다.
    [SerializeField, Min(1)] private int _minimumRows = 3; // 공개된 던전이 적을 때 예고를 포함해 표시할 최소 행 수다.
    [SerializeField] private DungeonPreparationView _preparation; // 선택한 던전의 입장 정보 화면이다.
    [SerializeField] private Button _backButton; // 기존 탭과 스크롤 위치로 돌아가는 버튼이다.

    [SerializeField] private DungeonTransition _transition; // 선택한 던전으로 입장하는 동안 배경과 전투 대상 교체를 가린다.
    [SerializeField] private Button _enterButton; // 선택한 던전의 실제 전투를 시작한다.
    [SerializeField] private DungeonEncounter[] _encounters; // 설정별로 연결한 전투 진입점이다.

    [SerializeField] private TMP_Text _selectionReset; // 현재 목록 탭의 횟수가 초기화되기까지 남은 시간이다.
    [SerializeField] private TMP_Text _preparationReset; // 입장 준비 중에도 같은 초기화 시각을 표시한다.

    private DungeonPeriod _period; // 선택한 탭과 준비 화면이 공유하는 초기화 주기다.
    private double _nextBadgeRefresh; // 팝업이 닫힌 동안 던전별 잔여 횟수 확인을 초 단위로 제한한다.
    private double _nextRefresh; // 전투가 일시 정지되어도 실시간으로 초 단위 표시를 갱신한다.
    private readonly HashSet<int> _duplicateIds = new(); // 저장 기록을 공유하게 되는 중복 번호는 목록에서 제외한다.
    private DungeonEncounter _selectedEncounter; // 현재 입장 준비 화면에 대응하는 전투다.
    private bool _pausedByPopup; // 이 팝업이 멈춘 전투만 재개한다.
    private readonly List<DungeonRow> _rows = new(); // 첫 표시 이후 두 탭에서 재사용하는 행이다.

    /// <summary>목록의 고유 번호를 확인하고 팝업 열기와 닫기, 탭 전환, 목록 복귀와 입장 입력을 연결한다.</summary>
    private void OnEnable()
    {
        _nextBadgeRefresh = 0d;
        _duplicateIds.Clear();
        HashSet<int> registered = new();
        foreach (DungeonConfig dungeon in _dungeons)
        {
            if (dungeon != null && (dungeon.DungeonId <= 0 || !registered.Add(dungeon.DungeonId)))
            {
                _duplicateIds.Add(dungeon.DungeonId);
                Debug.LogError($"던전 고유 번호를 확인하세요. {dungeon.DungeonId}", dungeon);
            }
        }

        _openButton.onClick.AddListener(Open);
        _closeButton.onClick.AddListener(Close);
        _backdropButton.onClick.AddListener(Close);
        _dailyTab.onClick.AddListener(ShowDailyDungeons);
        _weeklyTab.onClick.AddListener(ShowWeeklyDungeons);
        _backButton.onClick.AddListener(ShowSelection);
        _enterButton.onClick.AddListener(HandleEnterClicked);
    }

    /// <summary>입력을 해제하고 열려 있던 팝업의 연출과 일시정지를 정리한다.</summary>
    private void OnDisable()
    {
        _openButton.onClick.RemoveListener(Open);
        _closeButton.onClick.RemoveListener(Close);
        _backdropButton.onClick.RemoveListener(Close);
        _dailyTab.onClick.RemoveListener(ShowDailyDungeons);
        _weeklyTab.onClick.RemoveListener(ShowWeeklyDungeons);
        _backButton.onClick.RemoveListener(ShowSelection);
        _enterButton.onClick.RemoveListener(HandleEnterClicked);
        if (overlay.activeSelf)
        {
            Close();
        }
    }

    /// <summary>보스 연출과 훈련 중에는 입구와 배지를 잠그고 열린 팝업에서만 남은 시간과 횟수를 갱신한다.</summary>
    private void Update()
    {
        bool available = GameManager.Instance.IsGameInitialized && !GameManager.Instance.IsPaused &&
            StageManager.Instance.CanEnterDungeon;
        if (_openButton.interactable != available)
        {
            _openButton.interactable = available;
            _nextBadgeRefresh = 0d;
        }
        if (Time.unscaledTimeAsDouble >= _nextBadgeRefresh)
        {
            _nextBadgeRefresh = Time.unscaledTimeAsDouble + 1d;
            bool showBadge = available && HasAvailableDungeon();
            if (_entryBadge.activeSelf != showBadge)
            {
                _entryBadge.SetActive(showBadge);
            }
        }
        if (overlay.activeSelf && Time.unscaledTimeAsDouble >= _nextRefresh)
        {
            RefreshAvailability();
        }
    }

    /// <summary>일일·주간을 통틀어 목록에 공개되고 전투가 연결된 던전 중 남은 도전이 있는지 확인한다.</summary>
    private bool HasAvailableDungeon()
    {
        KoreaCalendar now = GameTimeService.Calendar;
        foreach (DungeonEncounter encounter in _encounters)
        {
            if (encounter == null || encounter.Config == null)
            {
                continue;
            }

            DungeonConfig dungeon = encounter.Config;
            if (!_duplicateIds.Contains(dungeon.DungeonId) && System.Array.IndexOf(_dungeons, dungeon) >= 0 &&
                encounter.CanStartAttempt(now))
            {
                return true;
            }
        }
        return false;
    }

    /// <summary>입장 가능한 일반 전투나 계층 입구를 일시 정지하고 일일 목록을 연다.</summary>
    public override void Open()
    {
        if (overlay.activeSelf || !GameManager.Instance.IsGameInitialized || GameManager.Instance.IsPaused ||
            !StageManager.Instance.CanEnterDungeon)
        {
            return;
        }

        _pausedByPopup = true;
        GameManager.Instance.PauseGame();
        ShowSelection();
        ShowDailyDungeons();
        base.Open();
    }

    /// <summary>팝업을 닫고 전환 중이면 연출이 끝날 때까지 전투 재개를 보류한다.</summary>
    public override void Close()
    {
        base.Close();
        _selectedEncounter = null;
        if (!_transition.IsPlaying)
        {
            ResumeCombat();
        }
    }

    /// <summary>입장이 취소되어 준비 화면에 남은 경우에는 계속 전투를 멈춰 둔다.</summary>
    private void ResumeCombat()
    {
        if (overlay.activeSelf)
        {
            return;
        }

        if (_pausedByPopup && GameManager.Instance != null)
        {
            GameManager.Instance.ResumeGame();
        }
        _pausedByPopup = false;
    }

    /// <summary>입장 준비 화면의 일시정지를 유지한 채 선택한 던전의 전환을 시작한다.</summary>
    private void HandleEnterClicked()
    {
        if (_pausedByPopup && _selectedEncounter != null && _enterButton.interactable)
        {
            DungeonConfig config = _selectedEncounter.Config;
            _transition.Play(config.DisplayName, config.Icon, EnterSelectedDungeon, ResumeCombat);
        }
    }

    /// <summary>화면이 완전히 가려졌을 때 입장 조건을 다시 확인하고 성공한 경우에만 팝업을 닫는다.</summary>
    private void EnterSelectedDungeon()
    {
        if (_selectedEncounter != null && _selectedEncounter.TryEnter())
        {
            Close();
        }
        else if (overlay.activeSelf)
        {
            RefreshAvailability();
        }
    }

    /// <summary>일일 던전을 표시한다.</summary>
    private void ShowDailyDungeons()
    {
        ShowDungeons(DungeonPeriod.Daily);
    }

    /// <summary>주간 던전을 표시한다.</summary>
    private void ShowWeeklyDungeons()
    {
        ShowDungeons(DungeonPeriod.Weekly);
    }

    /// <summary>선택한 탭의 던전을 먼저 배치하고 남는 자리는 미공개 행으로 채운다.</summary>
    private void ShowDungeons(DungeonPeriod period)
    {
        _period = period;
        _dailyTab.interactable = period != DungeonPeriod.Daily;
        _weeklyTab.interactable = period != DungeonPeriod.Weekly;

        int index = 0;
        foreach (DungeonConfig dungeon in _dungeons)
        {
            if (dungeon != null && dungeon.Period == period && !_duplicateIds.Contains(dungeon.DungeonId))
            {
                SetRow(index++, dungeon);
            }
        }
        while (index < _minimumRows)
        {
            SetRow(index++, null);
        }
        for (int i = index; i < _rows.Count; i++)
        {
            _rows[i].gameObject.SetActive(false);
        }

        _scroll.StopMovement();
        _scroll.content.anchoredPosition = Vector2.zero;
        RefreshAvailability();
    }

    /// <summary>기존 행을 우선 사용하고 부족할 때만 씬에 배치한 원본을 복제한다.</summary>
    private void SetRow(int index, DungeonConfig dungeon)
    {
        if (index == _rows.Count)
        {
            _rows.Add(Instantiate(_template, _scroll.content));
        }

        DungeonRow row = _rows[index];
        row.SetDungeon(dungeon, ShowPreparation);
        row.gameObject.SetActive(true);
    }

    /// <summary>입장 대상을 비우고 기존 탭과 스크롤 위치를 유지해 목록으로 돌아간다.</summary>
    private void ShowSelection()
    {
        _selectedEncounter = null;
        _title.text = "던전 선택";
        _preparation.gameObject.SetActive(false);
        _selection.SetActive(true);
        if (overlay.activeSelf)
        {
            RefreshAvailability();
        }
    }

    /// <summary>목록에서 선택한 던전의 상세 정보와 연결된 전투의 입장 상태를 표시한다.</summary>
    private void ShowPreparation(DungeonConfig dungeon)
    {
        _scroll.StopMovement();
        _selection.SetActive(false);
        _title.text = "입장 준비";
        _selectedEncounter = System.Array.Find(_encounters, encounter => encounter != null && encounter.Config == dungeon);
        _preparation.SetDungeon(dungeon);
        _preparation.gameObject.SetActive(true);
        RefreshAvailability();
    }

    /// <summary>저장 확인 상태와 목록의 잔여 횟수를 갱신하고 준비 화면은 실제 도전 조건에 따라 입장을 허용한다.</summary>
    private void RefreshAvailability()
    {
        _nextRefresh = Time.unscaledTimeAsDouble + 1d;
        KoreaCalendar now = GameTimeService.Calendar;
        SaveManager save = SaveManager.Instance;
        DungeonEntryLedger ledger = save.DungeonEntries;
        bool selecting = _selection.activeSelf;
        bool reversed = ledger.IsClockReversed(now);
        string saveBlockMessage = save.CloudSaveService.ProgressBlockMessage;
        RefreshResetTime(selecting ? _selectionReset : _preparationReset, now, reversed, saveBlockMessage);

        if (selecting)
        {
            foreach (DungeonRow row in _rows)
            {
                if (row.gameObject.activeSelf)
                {
                    row.RefreshEntries(ledger, now);
                }
            }
            return;
        }

        _enterButton.interactable = _selectedEncounter != null &&
            _selectedEncounter.CanStartAttempt(now) && StageManager.Instance.CanEnterDungeon;
    }

    /// <summary>날짜 역행과 저장 제한 사유, 시간 확인 대기를 우선 안내하고 이후에는 초기화 시간을 표시한다.</summary>
    private void RefreshResetTime(TMP_Text label, KoreaCalendar now, bool reversed, string saveBlockMessage)
    {
        if (reversed || saveBlockMessage != null)
        {
            label.text = reversed ? "저장된 날짜보다 이전입니다" : saveBlockMessage;
            return;
        }
        if (GameTimeService.IsDatePending)
        {
            label.text = now.Day == 0 ? "입장하려면 인터넷에 연결하세요" : "시간 확인 대기 중 · 기존 횟수만 사용 가능";
            return;
        }

        int seconds = _period == DungeonPeriod.Weekly ? now.SecondsUntilMonday : now.SecondsUntilMidnight;
        if (seconds >= KoreaCalendar.SecondsPerDay && _period == DungeonPeriod.Weekly)
        {
            label.SetText("초기화까지  {0}일 {1:00}:{2:00}:{3:00}",
                seconds / KoreaCalendar.SecondsPerDay, seconds / 3600 % 24, seconds / 60 % 60, seconds % 60);
        }
        else
        {
            label.SetText("초기화까지  {0:00}:{1:00}:{2:00}", seconds / 3600, seconds / 60 % 60, seconds % 60);
        }
    }
}
