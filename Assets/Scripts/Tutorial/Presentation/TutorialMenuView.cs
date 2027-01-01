using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>훈련용 하단 메뉴의 선택 표시와 강화·스킬 패널의 값만 갱신한다.</summary>
[Serializable]
internal sealed class TutorialMenuView
{
    [SerializeField] private GameObject[] _panels; // 실전 메뉴와 같은 순서의 훈련용 패널
    [SerializeField] private MenuButtonUI[] _menuViews; // 본게임의 메뉴 선택 효과
    [SerializeField] private TMP_Text _preview; // 다음 공격력 수치
    [SerializeField] private TMP_Text _attackValue; // 공격력과 강화 후 미리보기
    [SerializeField] private TMP_Text _attackLevel; // 훈련용 공격력 레벨
    [SerializeField] private TMP_Text _upgradeCost; // 1회 강화 후 완료 문구
    [SerializeField] private TMP_Text _skillLevel; // 습득 여부를 나타내는 상세 레벨
    [SerializeField] private TMP_Text _cardLevel; // 선택 카드에 표시할 레벨
    [SerializeField] private TMP_Text _equippedCount; // 훈련에서 장착한 스킬 수
    [SerializeField] private GameObject _detail; // 급소 강타 카드 상세
    [SerializeField] private GameObject _selected; // 선택한 카드 테두리
    [SerializeField] private TMP_Text _skillName; // 카드 상세의 스킬 이름
    [SerializeField] private Image _skillIcon; // 훈련용 스킬 카드 아이콘
    [SerializeField] private GameObject _purchase; // 최초 습득 버튼
    [SerializeField] private GameObject _equip; // 습득 후 장착 버튼
    [SerializeField] private GameObject[] _highlights; // 장착 가능한 슬롯 테두리
    [SerializeField] private Image[] _slotFrames; // 왼쪽부터 배치한 슬롯 테두리
    [SerializeField] private Image[] _slotIcons; // 선택한 슬롯 안에 표시하는 스킬 아이콘
    [SerializeField] private Sprite _equipped; // 실전과 같은 장착 테두리
    private TutorialMenu _selectedMenu = TutorialMenu.None; // 직전에 연 패널과 메뉴만 닫는다.

    /// <summary>변경된 두 메뉴만 갱신해 다른 버튼의 강조 애니메이션을 다시 만들지 않는다.</summary>
    internal void SelectMenu(TutorialMenu menu)
    {
        if (_selectedMenu == menu)
        {
            return;
        }
        if (_selectedMenu != TutorialMenu.None)
        {
            SetMenuVisible(_selectedMenu, false);
        }
        _selectedMenu = menu;
        if (menu != TutorialMenu.None)
        {
            SetMenuVisible(menu, true);
        }
    }

    /// <summary>동일 순번의 패널과 버튼 강조를 함께 전환한다.</summary>
    private void SetMenuVisible(TutorialMenu menu, bool visible)
    {
        _panels[(int)menu].SetActive(visible);
        _menuViews[(int)menu].SetSelected(visible);
    }

    /// <summary>연습 골드로 강화할 공격력 행을 표시한다.</summary>
    internal void OpenUpgrade()
    {
        SelectMenu(TutorialMenu.Upgrade);
        _upgradeCost.text = TutorialFlow.Cost.ToString();
    }

    /// <summary>공격력 행에 강화 결과와 다음 미리보기 수치를 표시한다.</summary>
    internal void ShowUpgrade(TutorialFlow flow)
    {
        _attackValue.text = $"<color=#71FFCA>{flow.Attack}</color>";
        _attackLevel.text = "Lv.2";
        _preview.text = flow.NextAttack.ToString();
        _upgradeCost.text = "완료";
        AudioManager.Instance?.PlaySoundEffect(SoundEffectId.RefinementSuccess);
    }

    /// <summary>대상 스킬 원본의 이름과 그림을 카드에 반영한다.</summary>
    internal void OpenSkills(SkillConfig skill)
    {
        _skillName.text = skill.skillName;
        _skillIcon.sprite = skill.skillIcon;
        SelectMenu(TutorialMenu.Skills);
    }

    /// <summary>선택한 카드와 구매 버튼을 함께 표시한다.</summary>
    internal void ShowSkillDetail()
    {
        _selected.SetActive(true);
        _detail.SetActive(true);
    }

    /// <summary>연습 골드를 차감한 화면에서 습득 버튼을 장착 버튼으로 교체한다.</summary>
    internal void ShowPurchase()
    {
        _skillLevel.text = _cardLevel.text = "Lv.1";
        _purchase.SetActive(false);
        _equip.SetActive(true);
        AudioManager.Instance?.PlaySoundEffect(SoundEffectId.RewardClaim);
    }

    /// <summary>장착 위치를 고르는 동안 패널을 닫고 모든 슬롯을 강조한다.</summary>
    internal void ShowSlotChoices()
    {
        SelectMenu(TutorialMenu.None);
        foreach (GameObject highlight in _highlights)
        {
            highlight.SetActive(true);
        }
    }

    /// <summary>선택한 슬롯의 테두리와 아이콘, 스킬 목록의 장착 상태를 함께 표시한다.</summary>
    internal void ShowEquippedSkill(int slot, Sprite icon)
    {
        foreach (GameObject highlight in _highlights)
        {
            highlight.SetActive(false);
        }
        _slotFrames[slot].sprite = _equipped;
        _slotIcons[slot].sprite = icon;
        _slotIcons[slot].gameObject.SetActive(true);
        _equippedCount.text = $"장착  1/{_slotFrames.Length}";
        _equip.SetActive(false);
        _cardLevel.text = "장착 중";
        SelectMenu(TutorialMenu.Skills);
        AudioManager.Instance?.PlaySoundEffect(SoundEffectId.SkillEquip);
    }
}
