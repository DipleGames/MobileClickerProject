using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>선택한 던전의 입장 전에 확인할 정보만 표시한다.</summary>
public sealed class DungeonPreparationView : MonoBehaviour
{
    [SerializeField] private Image _icon; // 선택한 던전의 대표 이미지다.
    [SerializeField] private TMP_Text _name; // 던전 이름이다.
    [SerializeField] private TMP_Text _duration; // 도전 제한 시간이다.
    [SerializeField] private TMP_Text _reward; // 한 번에 획득할 수 있는 최대 보상이다.
    [SerializeField] private TMP_Text _instructions; // 진행 방법과 보상 조건이다.

    /// <summary>선택한 설정에서 이름, 제한 시간, 보상과 진행 방법을 읽어 표시한다.</summary>
    public void SetDungeon(DungeonConfig dungeon)
    {
        _icon.sprite = dungeon.Icon;
        _name.text = dungeon.DisplayName;
        _duration.text = $"{dungeon.DurationSeconds}초";
        _reward.text = $"{dungeon.RewardName} {dungeon.MaxReward}개";
        _instructions.text = dungeon.Instructions;
    }
}
