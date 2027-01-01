using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>선택한 스킬의 상세 수치와 장착·결제 입력을 한 곳에서 관리한다.</summary>
public sealed class SkillDetailPanel : MonoBehaviour
{
    [SerializeField] private TMP_Text _title; // 선택한 스킬의 이름이다.
    [SerializeField] private TMP_Text _level; // 습득 전에는 미리보기 기준을 안내한다.
    [SerializeField] private TMP_Text _cooldown; // 다음 시전에 적용할 재사용 시간이다.
    [SerializeField] private TMP_Text _description; // 상세창으로 이어지는 효과 설명이다.
    [SerializeField] private TMP_Text _basis; // 공격별 피해 계산 기준이다.
    [SerializeField] private TMP_Text _damage; // 현재 및 다음 단계의 계수다.
    [SerializeField] private Button _info; // 전체 설명과 다단 공격 수치를 보여 주는 버튼이다.
    [SerializeField] private Button _equip; // 장착 위치를 고르는 기존 선택 모드를 연다.
    [SerializeField] private TMP_Text _equipLabel; // 장착 여부에 따라 장착 또는 이동을 표시한다.
    [SerializeField] private Button _purchase; // 선택 스킬의 습득과 강화를 요청한다.
    [SerializeField] private GameObject _price; // 골드 아이콘과 가격, 행동 문구 묶음이다.
    [SerializeField] private TMP_Text _cost; // 현재 단계의 골드 비용이다.
    [SerializeField] private TMP_Text _action; // 습득과 강화를 구분한다.
    [SerializeField] private TMP_Text _limit; // 잠금 조건이나 최대 단계 안내다.
    private SkillRowReferences _card; // 현재 선택한 카드다.

    /// <summary>화면 생성 시 상세 정보, 장착과 습득·강화 버튼을 한 번만 연결한다.</summary>
    public void Initialize(SkillInfoPopup popup)
    {
        _info.onClick.AddListener(() => popup.Show(_card.Skill));
        _equip.onClick.AddListener(() => SkillLoadout.Instance.SelectSkill(_card.Skill.Config.skillID));
        _purchase.onClick.AddListener(HandlePurchaseClicked);
    }

    /// <summary>버튼을 누른 시점에 선택한 스킬이 있으면 보유 여부에 따라 강화 또는 습득을 요청한다.</summary>
    private void HandlePurchaseClicked()
    {
        SkillRuntime skill = _card.Skill;
        if (skill == null)
        {
            return;
        }

        if (skill.Data.isUnlocked)
        {
            SkillManager.Instance.TryUpgradeSkill(skill.Config.skillID);
        }
        else
        {
            SkillManager.Instance.TryPurchaseSkill(skill.Config.skillID);
        }
    }

    /// <summary>선택한 스킬의 효과 수치와 설명, 피해율, 재사용 시간, 장착 상태 및 습득·강화 조건을 표시한다.</summary>
    public void Show(SkillRowReferences card, int clearedLayers, int slot)
    {
        _card = card;
        SkillRuntime skill = card.Skill;
        SkillConfig config = skill.Config;
        bool owned = skill.Data.isUnlocked;
        int level = SkillDisplay.GetLevel(skill);
        _title.text = config.skillName;
        _level.text = owned ? $"Lv.{level}" : "미습득";
        RefreshCooldown();
        _description.text = SkillDisplay.FormatDescription(config);
        _basis.text = GetDamageBasis(config) + (owned ? string.Empty : " · Lv.1");
        _equip.interactable = owned;
        _equipLabel.text = slot >= 0 ? "이동" : "장착";

        SkillUpgradeSettings upgrade = config.upgradeSettings;
        BreakInfinity.BigDouble cost = default;
        bool canUpgrade = upgrade != null && upgrade.TryGetUpgradeCost(level, out cost);
        string current = FormatPercent(config, level);
        _damage.text = owned && canUpgrade
            ? $"{current}  <color=#FFC777>→</color>  <color=#88F7E7>{FormatPercent(config, level + 1)}</color>" : current;

        if (!owned)
        {
            SkillPurchaseSettings purchase = config.purchaseSettings;
            bool locked = card.IsLocked(clearedLayers);
            bool available = !locked && purchase != null && purchase.HasValidPrice;
            ShowPrice("습득", available ? NumberFormatter.Format(purchase.requiredGold) : null,
                locked ? $"{purchase.requiredClearedLayers}계층 돌파 시 개방" : "습득 불가");
        }
        else if (canUpgrade)
        {
            ShowPrice("강화", NumberFormatter.Format(cost), null);
        }
        else
        {
            ShowPrice("강화", null, SkillDisplay.IsMaxLevel(upgrade, level) ? "MAX" : "강화 불가");
        }
    }

    /// <summary>선택한 스킬의 재사용 시간만 상세 패널 문구와 함께 갱신한다.</summary>
    internal void RefreshCooldown()
    {
        if (_card != null && _card.Skill != null)
        {
            _cooldown.text = $"재사용 대기시간  {SkillDisplay.FormatCooldown(_card.Skill)}";
        }
    }

    /// <summary>결제할 수 있을 때만 가격과 버튼을 활성화한다.</summary>
    private void ShowPrice(string action, string price, string reason)
    {
        _price.SetActive(price != null);
        _purchase.interactable = price != null;
        _limit.gameObject.SetActive(price == null);
        _limit.text = reason ?? string.Empty;
        _action.text = action;
        _cost.text = price ?? string.Empty;
    }

    /// <summary>주문력 대비 피해의 단위를 안내하고 빙결은 기본 피해로 표시한다.</summary>
    private static string GetDamageBasis(SkillConfig config)
    {
        string unit = SkillDisplay.GetDamageUnit(config.skillEffect, defaultCurseUnit: "기본");
        return unit.Length == 0 ? "주문력 대비 피해" : $"주문력 대비 {unit} 피해";
    }

    /// <summary>전투에서 사용하는 피해 계수를 백분율로 변환한다.</summary>
    private static string FormatPercent(SkillConfig config, int level)
    {
        return $"{config.CalculateDamageMultiplier(level).ToDouble() * 100d:#,0.##}%";
    }
}
