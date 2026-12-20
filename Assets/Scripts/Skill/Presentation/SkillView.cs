using System.Collections.Generic;
using UnityEngine;
using TMPro;
using UnityEngine.UI;

public class SkillView : MonoBehaviour
{
    [SerializeField] private SkillSlotUI[] _slots = new SkillSlotUI[6]; // 슬롯 순서로 묶은 UI 참조다.
    [SerializeField] private Button[] _categoryTabs; // 공격, 저주, 정령 순서로 배치한 탭이다.
    [SerializeField] private ScrollRect _skillScroll; // 계열을 전환할 때 첫 행으로 되돌릴 목록이다.
    private SkillCategory _category = SkillCategory.Attack; // 마지막으로 연 계열이다.
    [SerializeField] private Transform _listRoot; // 스킬 목록 행의 부모다.
    [SerializeField] private SkillRowReferences _rowPrefab; // UI 참조가 연결된 목록 프리팹이다.
    [SerializeField] private SkillInfoPopup _infoPopup; // 모든 스킬 행이 공유하는 상세 정보 팝업이다.
    private readonly List<SkillRowReferences> _rows = new(); // 생성된 목록 행이다.
    private SkillManager _manager; // 구매 이벤트 구독 대상이다.
    private StageManager _stageManager; // 계층 돌파 수가 달라질 때 스킬 목록을 갱신한다.
    private SkillLoadout _loadout; // 스킬 목록과 슬롯이 공유하는 장착 선택 상태다.
    [SerializeField] private TextMeshProUGUI _selectionHint; // 슬롯 선택 및 길게 누르기 안내다.
    [SerializeField] private Button _cancelSelectionButton; // 장착 선택 취소 버튼이다.

    private int ClearedLayerCount => _stageManager != null ? _stageManager.ClearedLayerCount : 0;

    /// <summary>씬에 배치된 탭마다 계열 전환 동작을 한 번만 연결한다.</summary>
    private void Awake()
    {
        for (int i = 0; i < _categoryTabs.Length; i++)
        {
            SkillCategory category = (SkillCategory)(i + 1);
            _categoryTabs[i].onClick.AddListener(() => ShowCategory(category));
        }
    }

    /// <summary>기존 행의 표시만 바꾸고 선택한 계열의 첫 스킬부터 보여 준다.</summary>
    private void ShowCategory(SkillCategory category)
    {
        _category = category;
        _infoPopup.Close();
        for (int i = 0; i < _categoryTabs.Length; i++)
        {
            _categoryTabs[i].interactable = i + 1 != (int)category;
        }
        foreach (SkillRowReferences row in _rows)
        {
            row.gameObject.SetActive(row.Skill.Config.Category == category);
        }
        _skillScroll.StopMovement();
        _skillScroll.content.anchoredPosition = Vector2.zero;
    }

    /// <summary>목록의 입력과 변경 알림을 연결하고 닫혀 있던 동안 바뀐 상태를 표시한다.</summary>
    private void OnEnable()
    {
        _loadout = SkillLoadout.Instance;
        _manager = SkillManager.Instance;
        _stageManager = StageManager.Instance;
        foreach (SkillRowReferences row in _rows)
        {
            row.BindButtons(_loadout, _infoPopup);
        }

        _loadout.OnSelectionChanged += UpdateSelectionUI;
        _cancelSelectionButton.onClick.AddListener(_loadout.CancelSelection);
        if (_manager != null)
        {
            _manager.OnSkillPurchased += RefreshSkillRow;
            _manager.OnSkillUpgraded += RefreshSkillRow;
        }
        if (_stageManager != null)
        {
            _stageManager.OnClearedLayerCountChanged += RefreshSkillRows;
        }
        SkillExecutor.OnEquipmentChanged += UpdateEquipmentUI;
        RefreshSlots();
        UpdateSelectionUI();
    }

    /// <summary>변경 알림과 입력을 해제하고 상세 정보와 장착 선택을 닫는다.</summary>
    private void OnDisable()
    {
        if (_infoPopup != null)
        {
            _infoPopup.Close();
        }
        foreach (SkillRowReferences row in _rows)
        {
            if (row != null)
            {
                row.UnbindButtons();
            }
        }

        if (_manager != null)
        {
            _manager.OnSkillPurchased -= RefreshSkillRow;
            _manager.OnSkillUpgraded -= RefreshSkillRow;
        }
        if (_stageManager != null)
        {
            _stageManager.OnClearedLayerCountChanged -= RefreshSkillRows;
        }
        SkillExecutor.OnEquipmentChanged -= UpdateEquipmentUI;
        if (_loadout != null)
        {
            _loadout.OnSelectionChanged -= UpdateSelectionUI;
            _cancelSelectionButton.onClick.RemoveListener(_loadout.CancelSelection);
            _loadout.CancelSelection();
        }
    }

    /// <summary>슬롯별 쿨타임과 길게 누르기 진행률을 갱신한다.</summary>
    private void LateUpdate()
    {
        foreach (SkillSlotUI slot in _slots)
        {
            slot?.UpdateProgress();
        }
    }

    /// <summary>새로 불러온 스킬로 목록을 다시 만들고 마지막으로 선택한 계열을 연다.</summary>
    public void CreateSkillButtons()
    {
        _infoPopup.Close();
        SkillLoadout.Instance.CancelSelection();
        foreach (SkillRowReferences row in _rows)
        {
            if (row != null)
            {
                row.UnbindButtons();
                Destroy(row.gameObject);
            }
        }
        _rows.Clear();

        SkillManager manager = SkillManager.Instance;
        foreach (SkillConfig config in manager.SkillConfigs)
        {
            if (config == null)
            {
                continue;
            }

            SkillRuntime skill = manager.GetSkill(config.skillID);
            if (skill == null)
            {
                continue;
            }

            SkillRowReferences row = Instantiate(_rowPrefab, _listRoot);
            row.SetSkill(skill);
            _rows.Add(row);
            if (isActiveAndEnabled)
            {
                row.BindButtons(_loadout, _infoPopup);
                row.Refresh(ClearedLayerCount);
            }
        }
        ShowCategory(_category);
    }

    /// <summary>장착할 스킬을 선택하거나 취소할 때 안내와 슬롯 강조, 목록을 갱신한다.</summary>
    private void UpdateSelectionUI()
    {
        bool selected = _loadout.HasSelectedSkill;
        _selectionHint.text = selected ? _loadout.SelectionMessage : "스킬 목록에서 장착 · 슬롯을 길게 눌러 해제";
        _cancelSelectionButton.gameObject.SetActive(selected);
        foreach (SkillSlotUI slot in _slots)
        {
            if (slot != null && slot.SelectionHighlight != null)
            {
                slot.SelectionHighlight.enabled = selected;
            }
        }
        RefreshSkillRows();
    }

    /// <summary>습득하거나 강화한 스킬의 행만 갱신한다.</summary>
    private void RefreshSkillRow(int skillId)
    {
        foreach (SkillRowReferences row in _rows)
        {
            if (row.Skill.Config.skillID == skillId)
            {
                row.Refresh(ClearedLayerCount);
                return;
            }
        }
    }

    /// <summary>장착 변경을 슬롯과 목록에 함께 반영한다.</summary>
    private void UpdateEquipmentUI()
    {
        RefreshSlots();
        RefreshSkillRows();
    }

    /// <summary>각 슬롯에 현재 장착한 스킬을 표시한다.</summary>
    private void RefreshSlots()
    {
        foreach (SkillSlotUI slot in _slots)
        {
            slot?.RefreshEquipment();
        }
    }

    /// <summary>모든 계열의 습득 조건과 장착 상태를 갱신한다.</summary>
    private void RefreshSkillRows()
    {
        int clearedLayers = ClearedLayerCount;
        foreach (SkillRowReferences row in _rows)
        {
            row.Refresh(clearedLayers);
        }
    }
}
