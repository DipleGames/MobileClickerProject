using UnityEngine;
using TMPro;
using UnityEngine.UI;

public class SkillView : MonoBehaviour
{
    [SerializeField] private SkillSlotUI[] _slots = new SkillSlotUI[6]; // 슬롯 순서로 묶은 UI 참조다.
    [SerializeField] private Button[] _categoryTabs; // 공격, 저주 순서로 배치한 탭이다.
    [SerializeField] private SkillRowReferences[] _cards; // 탭마다 재사용하는 여섯 개의 카드다.
    [SerializeField] private SkillDetailPanel _detail; // 선택한 스킬의 설명과 구매, 장착 영역이다.
    [SerializeField] private TMP_Text _equippedCount; // 전체 장착 슬롯의 사용 개수다.
    [SerializeField] private SkillInfoPopup _infoPopup; // 긴 설명과 추가 타격 수치를 표시하는 공용 창이다.
    private SkillCategory _category = SkillCategory.Attack; // 마지막으로 연 계열이다.
    private SkillRowReferences _current; // 장착 선택과 별도로 보고 있는 카드다.
    private SkillManager _manager; // 구매 이벤트 구독 대상이다.
    private StageManager _stageManager; // 계층 돌파 수가 달라질 때 스킬 목록을 갱신한다.
    private ArtifactManager _artifacts; // 유물 획득 시 재사용 시간 표시를 갱신한다.
    private BuffManager _buffs; // 축복 적용과 만료 시 재사용 시간 표시를 갱신한다.
    private SkillLoadout _loadout; // 스킬 목록과 슬롯이 공유하는 장착 선택 상태다.
    [SerializeField] private TextMeshProUGUI _selectionHint; // 장착할 슬롯을 고르는 동안 선택 안내와 교체 제한을 표시한다.
    [SerializeField] private Button _cancelSelectionButton; // 장착 선택 취소 버튼이다.

    private int ClearedLayerCount => _stageManager != null ? _stageManager.ClearedLayerCount : 0;

    /// <summary>계열 전환과 카드 선택, 상세 영역의 입력을 한 번만 연결한다.</summary>
    private void Awake()
    {
        _detail.Initialize(_infoPopup);
        foreach (SkillRowReferences card in _cards)
        {
            card.BindSelection(() => SelectCard(card));
        }
        for (int i = 0; i < _categoryTabs.Length; i++)
        {
            SkillCategory category = (SkillCategory)(i + 1);
            _categoryTabs[i].onClick.AddListener(() => ShowCategory(category));
        }
    }

    /// <summary>초기화된 스킬 중 현재 계열만 설정 순서로 카드에 연결하고 첫 카드를 선택한다.</summary>
    private void ShowCategory(SkillCategory category)
    {
        _category = category;
        _infoPopup.Close();
        for (int i = 0; i < _categoryTabs.Length; i++)
        {
            _categoryTabs[i].interactable = i + 1 != (int)category;
        }

        int count = 0;
        foreach (SkillRuntime skill in SkillManager.Instance.OrderedSkills)
        {
            if (skill.Config.Category != category)
            {
                continue;
            }
            if (count == _cards.Length)
            {
                Debug.LogWarning($"[스킬] {category} 표시 카드가 부족합니다.");
                break;
            }
            _cards[count++].SetSkill(skill);
        }
        for (int i = count; i < _cards.Length; i++)
        {
            _cards[i].SetSkill(null);
        }
        _detail.gameObject.SetActive(count > 0);
        SelectCard(count > 0 ? _cards[0] : null);
    }

    /// <summary>장착 모드를 열지 않고 카드 강조와 상세 정보만 갱신한다.</summary>
    private void SelectCard(SkillRowReferences card)
    {
        _current = card;
        if (isActiveAndEnabled && _loadout != null)
        {
            RefreshSkillRows();
        }
    }

    /// <summary>구매·계층·선택·장착과 재사용 시간 변경 알림을 연결하고 슬롯과 카드를 갱신한다.</summary>
    private void OnEnable()
    {
        _loadout = SkillLoadout.Instance;
        _manager = SkillManager.Instance;
        _stageManager = StageManager.Instance;
        _artifacts = ArtifactManager.Instance;
        _buffs = BuffManager.Instance;
        if (_artifacts != null)
        {
            _artifacts.OnArtifactChanged += RefreshCooldown;
        }
        if (_buffs != null)
        {
            _buffs.OnBuffChanged += RefreshCooldown;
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
        _loadout.OnEquipmentChanged += UpdateEquipmentUI;
        UpdateEquipmentUI();
        UpdateSelectionUI();
    }

    /// <summary>장착·선택과 재사용 시간 변경 구독을 해제하고 상세창과 장착 선택을 닫는다.</summary>
    private void OnDisable()
    {
        if (_artifacts != null)
        {
            _artifacts.OnArtifactChanged -= RefreshCooldown;
        }
        if (_buffs != null)
        {
            _buffs.OnBuffChanged -= RefreshCooldown;
        }
        if (_infoPopup != null)
        {
            _infoPopup.Close();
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
        if (_loadout != null)
        {
            _loadout.OnEquipmentChanged -= UpdateEquipmentUI;
            _loadout.OnSelectionChanged -= UpdateSelectionUI;
            _cancelSelectionButton.onClick.RemoveListener(_loadout.CancelSelection);
            _loadout.CancelSelection();
        }
    }

    /// <summary>선택 상태와 팝업 애니메이션을 유지하며 다음 시전의 재사용 시간만 갱신한다.</summary>
    private void RefreshCooldown()
    {
        if (_current != null && _current.Skill != null)
        {
            _detail.RefreshCooldown();
            _infoPopup.RefreshCooldown(_current.Skill);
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

    /// <summary>저장 복원 후 기존 카드에 새 스킬 런타임을 연결한다.</summary>
    public void CreateSkillButtons()
    {
        SkillLoadout.Instance.CancelSelection();
        ShowCategory(_category);
    }

    /// <summary>장착 선택에 따라 안내와 취소 버튼, 슬롯 강조만 갱신한다.</summary>
    private void UpdateSelectionUI()
    {
        bool selected = _loadout.HasSelectedSkill;
        _selectionHint.text = selected ? _loadout.SelectionMessage : string.Empty;
        _selectionHint.gameObject.SetActive(selected);
        _cancelSelectionButton.gameObject.SetActive(selected);
        foreach (SkillSlotUI slot in _slots)
        {
            if (slot != null && slot.SelectionHighlight != null)
            {
                slot.SelectionHighlight.enabled = selected;
            }
        }
    }

    /// <summary>습득하거나 강화한 스킬이 현재 탭에 있으면 상세 정보까지 갱신한다.</summary>
    private void RefreshSkillRow(int skillId)
    {
        foreach (SkillRowReferences card in _cards)
        {
            if (card.Skill != null && card.Skill.Config.skillID == skillId)
            {
                RefreshSkillRows();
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

    /// <summary>장착 수, 현재 계열의 카드와 선택한 스킬의 상세 정보를 함께 표시한다.</summary>
    private void RefreshSkillRows()
    {
        int count = 0;
        foreach (SkillExecutor executor in _loadout.SkillExecutors)
        {
            if (executor != null && executor.Skill != null && executor.Skill.Config != null)
            {
                count++;
            }
        }
        _equippedCount.text = $"장착  {count}/{_slots.Length}";
        foreach (SkillRowReferences card in _cards)
        {
            if (card.Skill == null)
            {
                continue;
            }
            int slot = _loadout.GetEquippedSlotIndex(card.Skill.Config.skillID);
            card.Refresh(ClearedLayerCount, slot, card == _current);
            if (card == _current)
            {
                _detail.Show(card, ClearedLayerCount, slot);
            }
        }
    }
}
