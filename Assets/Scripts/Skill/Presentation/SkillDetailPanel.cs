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

    /// <summary>표시 중인 스킬에 대한 동작을 화면 생성 시 한 번만 연결한다.</summary>
    public void Initialize(SkillInfoPopup popup)
    {
        _info.onClick.AddListener(() => popup.Show(_card.Skill));
        _equip.onClick.AddListener(() => SkillLoadout.Instance.SelectSkill(_card.Skill.Config.skillID));
        _purchase.onClick.AddListener(() => _card.RequestPurchase());
    }

    /// <summary>현재 스킬의 설명과 재사용 시간, 개방 조건 및 강화 가능 여부를 갱신한다.</summary>
    public void Show(SkillRowReferences card, int clearedLayers, int slot)
    {
        _card = card;
        SkillRuntime skill = card.Skill;
        SkillConfig config = skill.Config;
        bool owned = skill.Data.isUnlocked;
        int level = owned ? skill.Data.skillLevel : 1;
        _title.text = config.skillName;
        _level.text = owned ? $"Lv.{level}" : "미습득";
        RefreshCooldown();
        _description.text = config.skillDesc;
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
            ShowPrice("강화", null, upgrade != null && upgrade.maxLevel > 0 && level >= upgrade.maxLevel ? "MAX" : "강화 불가");
        }
    }

    /// <summary>선택한 스킬의 다음 시전 시간을 유물과 축복에 맞춰 갱신한다.</summary>
    internal void RefreshCooldown()
    {
        if (_card != null && _card.Skill != null)
        {
            float seconds = _card.Skill.CalculateCooldown(SkillManager.GetCooldownMultiplier());
            _cooldown.text = $"재사용 대기시간  {seconds:0.##}초";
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

    /// <summary>다단 공격과 조건부 공격에서 기본 계수가 적용되는 단위를 명시한다.</summary>
    private static string GetDamageBasis(SkillConfig config)
    {
        string unit = config.skillEffect switch
        {
            CurseEffect curse => curse.Kind switch
            {
                CurseKind.Poison => "초당",
                CurseKind.Bleed => "중첩당 초당",
                CurseKind.Mark => "폭발",
                CurseKind.Shock => "감전당",
                CurseKind.Death => "다음 적",
                _ => "기본"
            },
            BladeRain => "한 타",
            Execution or RageBurst => "기본",
            _ => string.Empty
        };
        return unit.Length == 0 ? "주문력 대비 피해" : $"주문력 대비 {unit} 피해";
    }

    /// <summary>전투에서 사용하는 피해 계수를 백분율로 변환한다.</summary>
    private static string FormatPercent(SkillConfig config, int level)
    {
        return $"{config.CalculateDamageMultiplier(level).ToDouble() * 100d:#,0.##}%";
    }
}
