using System.Collections.Generic;
using UnityEngine;

public class SkillView : MonoBehaviour
{
    [SerializeField] private SkillSlotUI[] _slots = new SkillSlotUI[6]; // 슬롯 순서로 묶은 UI 참조다.
    [SerializeField] private Transform _listRoot; // 스킬 목록 행의 부모다.
    [SerializeField] private SkillRowReferences _rowPrefab; // UI 참조가 연결된 목록 프리팹이다.
    private readonly List<SkillRowReferences> _rows = new(); // 생성된 목록 행이다.
    private SkillManager _manager; // 구매 이벤트 구독 대상이다.

    /// <summary>
    /// 슬롯 입력과 구매 및 장착 알림을 연결한다.
    /// </summary>
    private void OnEnable()
    {
        foreach (SkillSlotUI slot in _slots)
        {
            if (slot == null || slot.SlotButton == null || slot.Executor == null)
            {
                continue;
            }
            slot.SlotButton.onClick.AddListener(slot.Executor.HandleSkillSlotClicked);
        }
        foreach (SkillRowReferences row in _rows)
        {
            row.UI.ActionButton.onClick.AddListener(row.Controller.HandleSkillButtonClicked);
        }
        _manager = SkillManager.Instance;
        if (_manager != null)
        {
            _manager.OnSkillPurchased += HandleSkillPurchased;
        }
        SkillExecutor.OnEquipmentChanged += UpdateEquipmentUI;
        UpdateEquipmentUI();
    }

    /// <summary>
    /// 입력 및 상태 구독을 해제한다.
    /// </summary>
    private void OnDisable()
    {
        foreach (SkillSlotUI slot in _slots)
        {
            if (slot == null || slot.SlotButton == null || slot.Executor == null)
            {
                continue;
            }
            slot.SlotButton.onClick.RemoveListener(slot.Executor.HandleSkillSlotClicked);
        }
        foreach (SkillRowReferences row in _rows)
        {
            if (row == null)
            {
                continue;
            }
            row.UI.ActionButton.onClick.RemoveListener(row.Controller.HandleSkillButtonClicked);
        }
        if (_manager != null)
        {
            _manager.OnSkillPurchased -= HandleSkillPurchased;
        }
        SkillExecutor.OnEquipmentChanged -= UpdateEquipmentUI;
    }

    /// <summary>
    /// 슬롯 여섯 개의 재사용 대기 표시를 갱신한다.
    /// </summary>
    private void LateUpdate()
    {
        foreach (SkillSlotUI slot in _slots)
        {
            if (slot != null && slot.Executor != null && slot.Executor.Skill != null && slot.Executor.Skill.Config != null)
            {
                UpdateCooldownUI(slot);
            }
        }
    }

    /// <summary>
    /// 설정된 스킬 목록을 생성하고 구매 입력과 데이터를 연결한다.
    /// </summary>
    public void CreateSkillButtons()
    {
        foreach (SkillRowReferences row in _rows)
        {
            if (row == null)
            {
                continue;
            }
            row.UI.ActionButton.onClick.RemoveListener(row.Controller.HandleSkillButtonClicked);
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
            if (isActiveAndEnabled)
            {
                row.UI.ActionButton.onClick.AddListener(row.Controller.HandleSkillButtonClicked);
            }
            _rows.Add(row);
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
            if (row.Controller.Skill.Config.skillID == skillId)
            {
                UpdatePurchaseUI(row);
            }
        }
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
    /// 보유 레벨과 구매 비용을 표시하고 설정이 있는 슬롯에서만 장착 상태를 확인한다.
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
        row.UI.SetDetail(!owned ? "미습득" : slot >= 0 ? "장착 중 · " + (slot + 1) + "번 슬롯" : "장착 가능", slot >= 0, !owned);
        SkillPurchaseSettings settings = skill.Config.purchaseSettings;
        string cost = owned || settings == null ? "—" : NumberFormatter.Format(settings.requiredGold);
        bool interactable = !owned && settings != null && settings.CanPurchase(double.MaxValue);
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
