using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>선택 가능한 던전 한 개 또는 아직 공개되지 않은 자리를 표시한다.</summary>
public sealed class DungeonRow : MonoBehaviour
{
    [SerializeField] private Button _button; // 행 전체를 누르면 던전을 선택한다.
    [SerializeField] private GameObject _available; // 공개된 던전의 아이콘과 선택 안내 영역이다.
    [SerializeField] private GameObject _comingSoon; // 미공개 던전의 이름과 보상을 가리는 영역이다.
    [SerializeField] private Image _icon; // 현재 던전의 대표 이미지다.
    [SerializeField] private TMP_Text _name; // 현재 던전의 표시 이름이다.
    [SerializeField] private TMP_Text _reward; // 주요 보상 이름이다.

    [SerializeField] private TMP_Text _remaining; // 공개 던전의 이번 주기 잔여 횟수와 한도다.
    private int _lastRemaining; // 같은 횟수로 텍스트를 다시 만들지 않도록 마지막 표시값을 보관한다.
    private DungeonConfig _dungeon; // 탭을 전환할 때 재사용하는 행에 현재 연결된 던전이다.
    private Action<DungeonConfig> _select; // 선택한 던전을 입장 준비 화면으로 전달한다.

    /// <summary>행이 표시될 때 선택 입력을 연결한다.</summary>
    private void OnEnable()
    {
        _button.onClick.AddListener(HandleRowClicked);
    }

    /// <summary>행이 숨겨질 때 선택 입력을 해제한다.</summary>
    private void OnDisable()
    {
        _button.onClick.RemoveListener(HandleRowClicked);
    }

    /// <summary>탭 전환 시 공개 정보만 표시하고 남은 횟수를 확인할 때까지 선택을 잠근다.</summary>
    public void SetDungeon(DungeonConfig dungeon, Action<DungeonConfig> select)
    {
        _dungeon = dungeon;
        _select = select;
        bool available = dungeon != null;
        _button.interactable = false;
        _available.SetActive(available);
        _comingSoon.SetActive(!available);
        if (available)
        {
            _lastRemaining = int.MinValue;
            _icon.sprite = dungeon.Icon;
            _name.text = dungeon.DisplayName;
            _reward.text = dungeon.RewardName;
        }
    }

    /// <summary>잔여 횟수와 한도를 표시하고 최초 날짜 대기 및 횟수 소진 시 선택을 막는다.</summary>
    public void RefreshEntries(DungeonEntryLedger ledger, KoreaCalendar now)
    {
        if (_dungeon == null)
        {
            return;
        }

        int remaining = now.Day == 0 ? -1 : ledger.GetRemainingEntries(_dungeon, now);
        if (_lastRemaining == remaining)
        {
            return;
        }

        _lastRemaining = remaining;
        _button.interactable = remaining > 0;
        _remaining.text = remaining < 0 ? "확인 대기" : $"{remaining}/{_dungeon.EntryLimit}";
    }

    /// <summary>현재 표시 중인 던전만 선택한다.</summary>
    private void HandleRowClicked()
    {
        if (_dungeon != null)
        {
            _select?.Invoke(_dungeon);
        }
    }
}
