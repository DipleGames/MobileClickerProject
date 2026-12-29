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

    private int _displayedSeconds = -1; // 남은 시간이 같은 초에는 문구를 다시 만들지 않는다.

    /// <summary>장착 상태가 바뀌면 테두리와 아이콘을 바꾸고 이전 스킬의 쿨타임 표시를 지운다.</summary>
    public void RefreshEquipment()
    {
        if (Executor == null)
        {
            return;
        }

        SkillRuntime skill = Executor.Skill;
        bool equipped = skill != null && skill.Config != null;
        SlotImage.sprite = equipped ? EquippedFrame : EmptySlot;
        SkillIcon.sprite = equipped ? skill.Config.skillIcon : null;
        SkillIcon.enabled = SkillIcon.sprite != null;
        SkillIcon.color = Color.white;
        CooldownSlider.value = 0f;
        CooldownLabel.enabled = false;
        _displayedSeconds = -1;
        if (equipped)
        {
            UpdateCooldown(skill);
        }
    }

    /// <summary>길게 누르는 진행률과 장착한 스킬의 남은 대기 시간을 표시한다.</summary>
    public void UpdateProgress()
    {
        if (HoldProgress != null && Input != null)
        {
            float progress = Input.HoldProgress;
            HoldProgress.enabled = progress > 0f;
            HoldProgress.fillAmount = progress;
        }

        if (Executor != null && Executor.Skill != null && Executor.Skill.Config != null)
        {
            UpdateCooldown(Executor.Skill);
        }
    }

    /// <summary>시전 당시 전체 시간으로 진행 바를 갱신하고 초가 바뀔 때만 아이콘 색과 숫자를 갱신한다.</summary>
    private void UpdateCooldown(SkillRuntime skill)
    {
        float duration = skill.CooldownDuration;
        float remaining = skill.RemainingCoolTime;
        CooldownSlider.value = duration > 0f ? Mathf.Clamp01(remaining / duration) : 0f;

        int seconds = Mathf.CeilToInt(remaining);
        if (seconds == _displayedSeconds)
        {
            return;
        }

        _displayedSeconds = seconds;
        SkillIcon.color = seconds > 0 ? new Color32(105, 105, 105, 255) : Color.white;
        CooldownLabel.enabled = seconds > 0;
        if (seconds > 0)
        {
            CooldownLabel.SetText("{0:0}", seconds);
        }
    }
}
