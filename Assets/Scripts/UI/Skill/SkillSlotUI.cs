using TMPro;
using UnityEngine;
using UnityEngine.UI;

[System.Serializable]
public class SkillSlotUI
{
    public SkillExecutor Executor; // 슬롯의 스킬 사용 담당이다.
    public Button SlotButton; // 슬롯 입력 버튼이다.
    public Image SlotImage; // 슬롯 테두리 이미지다.
    public Sprite EmptySlot; // 빈 슬롯 이미지다.
    public Sprite EquippedFrame; // 장착 슬롯 이미지다.
    public Slider CooldownSlider; // 재사용 대기 진행률이다.
    public Image SkillIcon; // 스킬 아이콘이다.
    public TextMeshProUGUI CooldownLabel; // 남은 초 표시다.
    public SkillSlotInput Input; // 짧게 누르기와 길게 누르기 입력이다.
    public Image SelectionHighlight; // 장착할 수 있는 슬롯 강조다.
    public Image HoldProgress; // 길게 누르는 동안의 진행 표시다.
    [System.NonSerialized] public int DisplayedSeconds = -1; // 마지막으로 표시한 초다.
}
