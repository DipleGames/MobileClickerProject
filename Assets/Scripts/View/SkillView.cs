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
    private SkillManagement _management; // 장착 선택을 관리하는 담당이다.
    [SerializeField] private TextMeshProUGUI _selectionHint; // 슬롯 선택 및 길게 누르기 안내다.
    [SerializeField] private Button _cancelSelectionButton; // 장착 선택 취소 버튼이다.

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
            row.gameObject.SetActive(row.Controller.Skill.Config.Category == category);
        }
        _skillScroll.StopMovement();
        _skillScroll.content.anchoredPosition = Vector2.zero;
    }

    /// <summary>
    /// 목록의 상세 정보·구매·장착 입력과 스킬 상태 알림을 연결한다.
    /// </summary>
    private void OnEnable()
    {
        foreach (SkillRowReferences row in _rows)
        {
            BindRowButtons(row);
        }
        _management = SkillManagement.Instance;
        _management.OnSelectionChanged += UpdateSelectionUI;
        _cancelSelectionButton.onClick.AddListener(_management.CancelSelection);
        _manager = SkillManager.Instance;
        if (_manager != null)
        {
            _manager.OnSkillPurchased += HandleSkillPurchased;
            _manager.OnSkillUpgraded += HandleSkillUpgraded;
        }
        SkillExecutor.OnEquipmentChanged += UpdateEquipmentUI;
        UpdateEquipmentUI();
        UpdateSelectionUI();
    }

    /// <summary>
    /// 상세 정보를 닫고 목록 입력과 상태 알림 구독을 해제한다.
    /// </summary>
    private void OnDisable()
    {
        if (_infoPopup != null)
        {
            _infoPopup.Close();
        }
        foreach (SkillRowReferences row in _rows)
        {
            if (row == null)
            {
                continue;
            }
            UnbindRowButtons(row);
        }
        if (_manager != null)
        {
            _manager.OnSkillPurchased -= HandleSkillPurchased;
            _manager.OnSkillUpgraded -= HandleSkillUpgraded;
        }
        SkillExecutor.OnEquipmentChanged -= UpdateEquipmentUI;
        if (_management != null)
        {
            _management.OnSelectionChanged -= UpdateSelectionUI;
            _cancelSelectionButton.onClick.RemoveListener(_management.CancelSelection);
            _management.CancelSelection();
        }
    }

    /// <summary>
    /// 슬롯의 재사용 대기와 길게 누르기 진행 표시를 갱신한다.
    /// </summary>
    private void LateUpdate()
    {
        foreach (SkillSlotUI slot in _slots)
        {
            if (slot != null && slot.HoldProgress != null && slot.Input != null)
            {
                float progress = slot.Input.HoldProgress;
                slot.HoldProgress.enabled = progress > 0f;
                slot.HoldProgress.fillAmount = progress;
            }
            if (slot != null && slot.Executor != null && slot.Executor.Skill != null && slot.Executor.Skill.Config != null)
            {
                UpdateCooldownUI(slot);
            }
        }
    }

    /// <summary>
    /// 계열별로 공유할 스킬 행의 구매·장착·상세 정보 버튼을 연결하고 현재 탭을 표시한다.
    /// </summary>
    public void CreateSkillButtons()
    {
        _infoPopup.Close();
        SkillManagement.Instance.CancelSelection();
        foreach (SkillRowReferences row in _rows)
        {
            if (row == null)
            {
                continue;
            }
            UnbindRowButtons(row);
            Destroy(row.gameObject);
        }
        _rows.Clear();
        foreach (SkillConfig config in SkillManager.Instance.SkillConfigs)
        {
            if (config == null)
            {
                continue;
            }
            SkillRuntime skill = SkillManager.Instance.GetSkill(config.skillID);
            if (skill == null)
            {
                continue;
            }
            SkillRowReferences row = Instantiate(_rowPrefab, _listRoot);
            row.Controller.SetSkill(skill);
            int skillId = skill.Config.skillID;
            row.SelectionAction = () => SkillManagement.Instance.SelectSkill(skillId);
            row.InfoAction = () => _infoPopup.Show(skill);
            if (isActiveAndEnabled)
            {
                BindRowButtons(row);
            }
            _rows.Add(row);
            UpdatePurchaseUI(row);
        }
        ShowCategory(_category);
    }

    /// <summary>한 행의 구매·장착·상세 정보 입력을 연결한다.</summary>
    private void BindRowButtons(SkillRowReferences row)
    {
        row.UI.ActionButton.onClick.AddListener(row.Controller.HandleSkillButtonClicked);
        row.SelectButton.onClick.AddListener(row.SelectionAction);
        row.InfoButton.onClick.AddListener(row.InfoAction);
    }

    /// <summary>목록을 닫거나 다시 만들 때 한 행의 입력 연결을 해제한다.</summary>
    private void UnbindRowButtons(SkillRowReferences row)
    {
        row.UI.ActionButton.onClick.RemoveListener(row.Controller.HandleSkillButtonClicked);
        row.SelectButton.onClick.RemoveListener(row.SelectionAction);
        row.InfoButton.onClick.RemoveListener(row.InfoAction);
    }

    /// <summary>
    /// 선택한 스킬과 취소 안내 및 장착 대상 슬롯의 강조를 갱신한다.
    /// </summary>
    private void UpdateSelectionUI()
    {
        bool selected = _management.HasSelectedSkill;
        _selectionHint.text = selected ? _management.SelectionMessage : "스킬 목록에서 장착 · 슬롯을 길게 눌러 해제";
        _cancelSelectionButton.gameObject.SetActive(selected);
        foreach (SkillSlotUI slot in _slots)
        {
            if (slot != null && slot.SelectionHighlight != null)
            {
                slot.SelectionHighlight.enabled = selected;
            }
        }
        foreach (SkillRowReferences row in _rows)
        {
            UpdatePurchaseUI(row);
        }
    }

    /// <summary>
    /// 구매한 스킬의 목록 표시를 갱신한다.
    /// </summary>
    private void HandleSkillPurchased(int skillId)
    {
        foreach (SkillRowReferences row in _rows)
        {
            if (row.Controller.Skill != null && row.Controller.Skill.Config != null && row.Controller.Skill.Config.skillID == skillId)
            {
                UpdatePurchaseUI(row);
            }
        }
    }

    /// <summary>
    /// 강화한 스킬의 레벨과 다음 강화 비용 표시를 갱신한다.
    /// </summary>
    private void HandleSkillUpgraded(int skillId)
    {
        HandleSkillPurchased(skillId);
    }

    /// <summary>
    /// 슬롯과 목록의 장착 표시를 함께 갱신한다.
    /// </summary>
    private void UpdateEquipmentUI()
    {
        foreach (SkillSlotUI slot in _slots)
        {
            if (slot == null || slot.Executor == null)
            {
                continue;
            }
            UpdateSlotUI(slot);
        }
        foreach (SkillRowReferences row in _rows)
        {
            UpdatePurchaseUI(row);
        }
    }

    /// <summary>
    /// 슬롯의 스킬과 빈 슬롯 상태를 표시한다.
    /// </summary>
    private void UpdateSlotUI(SkillSlotUI slot)
    {
        SkillRuntime skill = slot.Executor.Skill;
        bool equipped = skill != null && skill.Config != null;
        slot.SlotImage.sprite = equipped ? slot.EquippedFrame : slot.EmptySlot;
        slot.SkillIcon.sprite = equipped ? skill.Config.skillIcon : null;
        slot.SkillIcon.enabled = slot.SkillIcon.sprite != null;
        slot.SkillIcon.color = Color.white;
        slot.CooldownSlider.value = 0f;
        slot.CooldownLabel.enabled = false;
        slot.DisplayedSeconds = -1;
        if (equipped)
        {
            UpdateCooldownUI(slot);
        }
    }

    /// <summary>
    /// 보유 레벨과 다음 구매·강화 비용을 표시하고 장착 상태를 확인한다.
    /// </summary>
    private void UpdatePurchaseUI(SkillRowReferences row)
    {
        SkillRuntime skill = row.Controller.Skill;
        if (skill == null || skill.Config == null)
        {
            return;
        }
        bool owned = skill.Data.isUnlocked;
        row.UI.SetIcon(skill.Config.skillIcon);
        row.UI.SetHeader(skill.Config.skillName, owned ? skill.Data.skillLevel : 0);
        int slot = -1;
        SkillManagement management = SkillManagement.Instance;
        if (owned && management != null)
        {
            for (int i = 0; i < management.SkillExecutors.Count; i++)
            {
                SkillExecutor executor = management.SkillExecutors[i];
                if (executor != null && executor.Skill != null && executor.Skill.Config != null && executor.Skill.Config.skillID == skill.Config.skillID)
                {
                    slot = i;
                    break;
                }
            }
        }
        bool selecting = SkillManagement.Instance.SelectedSkill == skill;
        row.SelectButton.interactable = owned;
        row.UI.SetDetail(!owned ? "미습득" : selecting ? "장착할 슬롯 선택 중 · 다시 누르면 취소" : slot >= 0 ? "장착 중 · " + (slot + 1) + "번 슬롯" : "눌러서 장착", selecting || slot >= 0, !owned);
        SkillPurchaseSettings purchaseSettings = skill.Config.purchaseSettings;
        SkillUpgradeSettings upgradeSettings = skill.Config.upgradeSettings;
        string cost = "—";
        bool interactable = false;
        if (owned)
        {
            if (upgradeSettings != null && upgradeSettings.TryGetUpgradeCost(skill.Data.skillLevel, out double upgradeCost))
            {
                cost = NumberFormatter.Format(upgradeCost);
                interactable = true;
            }
            else if (upgradeSettings != null && upgradeSettings.maxLevel > 0 && skill.Data.skillLevel >= upgradeSettings.maxLevel)
            {
                cost = "MAX";
            }
        }
        else if (purchaseSettings != null)
        {
            cost = NumberFormatter.Format(purchaseSettings.requiredGold);
            interactable = purchaseSettings.CanPurchase(double.MaxValue);
        }
        row.UI.SetAction(owned ? "강화" : "습득", cost, interactable, owned ? ActionRowTone.Upgrade : ActionRowTone.Purchase);
    }

    /// <summary>
    /// 남은 쿨타임을 금색 진행바와 초 단위 숫자로 표시한다.
    /// </summary>
    private void UpdateCooldownUI(SkillSlotUI slot)
    {
        SkillRuntime skill = slot.Executor.Skill;
        float coolTime = skill.Config.skillCoolTime;
        float remaining = skill.RemainingCoolTime;

        slot.CooldownSlider.value = coolTime > 0f ? Mathf.Clamp01(remaining / coolTime) : 0f;
        int seconds = Mathf.CeilToInt(remaining);
        if (seconds == slot.DisplayedSeconds)
        {
            return;
        }

        slot.DisplayedSeconds = seconds;
        slot.SkillIcon.color = seconds > 0 ? new Color32(105, 105, 105, 255) : Color.white;
        slot.CooldownLabel.enabled = seconds > 0;
        if (seconds > 0)
        {
            slot.CooldownLabel.SetText("{0:0}", seconds);
        }
    }

}
