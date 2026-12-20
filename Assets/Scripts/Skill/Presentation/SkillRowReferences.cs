using BreakInfinity;
using UnityEngine;
using UnityEngine.UI;

public class SkillRowReferences : MonoBehaviour
{
    public SkillBtn Controller; // 구매 요청 담당이다.
    public ActionRowUI UI; // 공통 행 표시와 버튼 참조다.
    public Button SelectButton; // 아이콘과 이름 영역에서 장착할 스킬을 고르는 버튼이다.
    public Button InfoButton; // 습득 여부에 관계없이 스킬 상세 정보를 여는 버튼이다.

    private SkillLoadout _loadout; // 장착을 요청하고 현재 슬롯을 조회한다.
    private SkillInfoPopup _infoPopup; // 목록에서 공유하는 상세 정보 창이다.

    public SkillRuntime Skill => Controller.Skill;

    /// <summary>목록을 만들 때 행이 표시할 스킬과 아이콘을 한 번 연결한다.</summary>
    public void SetSkill(SkillRuntime skill)
    {
        Controller.SetSkill(skill);
        UI.SetIcon(skill.Config.skillIcon);
    }

    /// <summary>목록이 열려 있는 동안 구매와 장착, 상세 보기 입력을 받는다.</summary>
    public void BindButtons(SkillLoadout loadout, SkillInfoPopup infoPopup)
    {
        _loadout = loadout;
        _infoPopup = infoPopup;
        UI.ActionButton.onClick.AddListener(Controller.HandleSkillButtonClicked);
        SelectButton.onClick.AddListener(HandleSelectClicked);
        InfoButton.onClick.AddListener(HandleInfoClicked);
    }

    /// <summary>목록을 닫거나 행을 교체할 때 입력 연결을 해제한다.</summary>
    public void UnbindButtons()
    {
        UI.ActionButton.onClick.RemoveListener(Controller.HandleSkillButtonClicked);
        SelectButton.onClick.RemoveListener(HandleSelectClicked);
        InfoButton.onClick.RemoveListener(HandleInfoClicked);
    }

    /// <summary>행에 연결된 스킬을 장착 대상으로 선택한다.</summary>
    private void HandleSelectClicked()
    {
        _loadout.SelectSkill(Skill.Config.skillID);
    }

    /// <summary>해당 스킬의 상세 정보를 연다.</summary>
    private void HandleInfoClicked()
    {
        _infoPopup.Show(Skill);
    }

    /// <summary>습득 여부에 따라 개방 조건 또는 장착 상태와 강화 비용을 표시한다.</summary>
    public void Refresh(int clearedLayers)
    {
        bool owned = Skill.Data.isUnlocked;
        int level = Skill.Data.skillLevel;
        UI.SetHeader(Skill.Config.skillName, owned ? level : 0);
        SelectButton.interactable = owned;
        if (!owned)
        {
            ShowPurchaseOption(Skill.Config.purchaseSettings, clearedLayers);
            return;
        }

        ShowEquipment();
        ShowUpgradeOption(Skill.Config.upgradeSettings, level);
    }

    /// <summary>계층이 열리기 전에는 개방 조건을, 열린 후에는 습득 가격을 표시한다.</summary>
    private void ShowPurchaseOption(SkillPurchaseSettings settings, int clearedLayers)
    {
        if (settings != null && !settings.MeetsLayerRequirement(clearedLayers))
        {
            UI.SetDetail($"{settings.requiredClearedLayers}계층 돌파 시 개방", muted: true);
            UI.ShowLockedAction();
            return;
        }

        bool validPrice = settings != null && settings.HasValidPrice;
        string cost = validPrice ? NumberFormatter.Format(settings.requiredGold) : "—";
        UI.SetDetail("미습득", muted: true);
        UI.SetAction("습득", cost, validPrice, ActionRowTone.Purchase);
    }

    /// <summary>선택 중인 스킬은 취소 안내를, 장착된 스킬은 슬롯 번호를 표시한다.</summary>
    private void ShowEquipment()
    {
        if (_loadout.SelectedSkill == Skill)
        {
            UI.SetDetail("장착할 슬롯 선택 중 · 다시 누르면 취소", true);
            return;
        }

        int slot = _loadout.GetEquippedSlotIndex(Skill.Config.skillID);
        UI.SetDetail(slot >= 0 ? $"장착 중 · {slot + 1}번 슬롯" : "눌러서 장착", slot >= 0);
    }

    /// <summary>강화 가능한 스킬에만 다음 강화 비용과 활성 버튼을 표시한다.</summary>
    private void ShowUpgradeOption(SkillUpgradeSettings settings, int level)
    {
        if (settings != null && settings.TryGetUpgradeCost(level, out BigDouble cost))
        {
            UI.SetAction("강화", NumberFormatter.Format(cost), true, ActionRowTone.Upgrade);
            return;
        }

        bool atMax = settings != null && settings.maxLevel > 0 && level >= settings.maxLevel;
        UI.SetAction("강화", atMax ? "MAX" : "—", false, ActionRowTone.Upgrade);
    }
}
