using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>디버프를 적용 순서대로 표시한다. 동시에 걸린 개수가 늘 때만 새 칸을 만든다.</summary>
public sealed class DebuffIconList : MonoBehaviour
{
    [SerializeField] private DebuffIcon _firstIcon; // 씬에서 편집할 첫 칸이자 추가 칸의 원본
    private readonly List<DebuffIcon> _icons = new(); // 다음 도전에서도 재사용할 칸
    private int _visibleCount; // 세로 목록에 표시 중인 개수

    /// <summary>만료된 칸을 채우고 열려 있던 설명을 같은 디버프의 새 위치로 옮긴다.</summary>
    public void Refresh(PartyDebuffs debuffs)
    {
        DebuffIcon selected = _icons.Find(icon => icon.IsSelected);
        DebuffPattern selectedPattern = selected?.Pattern;
        DebuffIcon nextSelection = null;

        int count = debuffs.Active.Count;
        for (int i = 0; i < count; i++)
        {
            if (i == _icons.Count)
            {
                _icons.Add(i == 0 ? _firstIcon : Instantiate(_firstIcon, transform));
            }

            DebuffPattern pattern = debuffs.Active[i].pattern;
            _icons[i].Show(pattern, debuffs.GetRemainingSeconds(i));
            if (pattern == selectedPattern)
            {
                nextSelection = _icons[i];
            }
        }

        HideFrom(count);
        if (selected != nextSelection && EventSystem.current != null)
        {
            EventSystem.current.SetSelectedGameObject(nextSelection?.gameObject);
        }
    }

    /// <summary>목록을 다시 배치하지 않고 테두리와 설명창의 남은 시간을 갱신한다.</summary>
    public void UpdateTimers(PartyDebuffs debuffs)
    {
        for (int i = 0; i < _visibleCount; i++)
        {
            _icons[i].SetRemaining(debuffs.GetRemainingSeconds(i));
        }
    }

    /// <summary>전투가 끝나면 남은 아이콘을 모두 감춘다.</summary>
    public void Clear()
    {
        HideFrom(0);
    }

    /// <summary>사용하지 않는 칸은 세로 정렬에서 제외한다.</summary>
    private void HideFrom(int count)
    {
        for (int i = count; i < _visibleCount; i++)
        {
            _icons[i].gameObject.SetActive(false);
        }
        _visibleCount = count;
    }
}
