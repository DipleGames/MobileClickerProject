using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>공격과 저주 탭이 공유하는 스킬 카드 한 칸의 표시와 상세 선택을 담당한다.</summary>
public sealed class SkillRowReferences : MonoBehaviour
{
    [SerializeField] private SkillBtn _controller; // 선택한 스킬의 습득·강화 요청을 전달한다.
    [SerializeField] private Button _select; // 장착과 구분되는 상세 보기 입력이다.
    [SerializeField] private Image _icon; // 스킬 설정에 등록된 아이콘이다.
    [SerializeField] private TMP_Text _name; // 스킬 이름이다.
    [SerializeField] private TMP_Text _level; // 레벨 또는 미습득 상태다.
    [SerializeField] private GameObject _lock; // 계층 조건이 남았을 때 표시한다.
    [SerializeField] private TMP_Text _slot; // 장착된 전투 슬롯의 번호다.
    [SerializeField] private GameObject _badge; // 장착 번호와 배경을 함께 표시한다.
    [SerializeField] private GameObject _highlight; // 오른쪽에서 보고 있는 스킬의 금색 테두리다.

    public SkillRuntime Skill => _controller.Skill;

    /// <summary>카드를 눌렀을 때 공용 상세 영역에 이 위치의 스킬을 표시한다.</summary>
    public void BindSelection(UnityEngine.Events.UnityAction select)
    {
        _select.onClick.AddListener(select);
    }

    /// <summary>탭을 바꿀 때 같은 위치의 카드에 새 스킬을 연결하고 빈 위치는 숨긴다.</summary>
    public void SetSkill(SkillRuntime skill)
    {
        _controller.SetSkill(skill);
        gameObject.SetActive(skill != null);
        if (skill != null)
        {
            _icon.sprite = skill.Config.skillIcon;
            _name.text = skill.Config.skillName;
        }
    }

    /// <summary>상세 패널의 결제 버튼으로 현재 카드의 습득 또는 강화를 요청한다.</summary>
    public void RequestPurchase()
    {
        _controller.HandleSkillButtonClicked();
    }

    /// <summary>미습득 스킬의 계층 개방 여부를 상세 영역과 공유한다.</summary>
    public bool IsLocked(int clearedLayers)
    {
        SkillPurchaseSettings settings = Skill.Config.purchaseSettings;
        return !Skill.Data.isUnlocked && settings != null && !settings.MeetsLayerRequirement(clearedLayers);
    }

    /// <summary>선택 강조와 잠금, 현재 레벨, 장착 위치를 구분해 표시한다.</summary>
    public void Refresh(int clearedLayers, int slot, bool selected)
    {
        bool locked = IsLocked(clearedLayers);
        _highlight.SetActive(selected);
        _lock.SetActive(locked);
        _badge.SetActive(slot >= 0);
        _slot.text = slot >= 0 ? (slot + 1).ToString() : string.Empty;
        _icon.color = locked ? new Color32(73, 65, 89, 255) : Color.white;
        _name.color = locked ? new Color32(167, 161, 190, 255) :
            selected ? new Color32(255, 227, 160, 255) : new Color32(255, 242, 218, 255);
        _level.text = Skill.Data.isUnlocked ? $"Lv.{Skill.Data.skillLevel}" : locked ? "잠김" : "미습득";
        _level.color = Skill.Data.isUnlocked || locked ? new Color32(157, 181, 223, 255) : new Color32(255, 227, 160, 255);
    }
}
