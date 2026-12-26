using UnityEngine;
using UnityEngine.UI;

/// <summary>강화 패널 안에서 용사와 정령 목록을 전환한다.</summary>
public sealed class StatUpgradeTabs : MonoBehaviour
{
    [SerializeField] private Button _playerTab; // 용사 스탯 선택 버튼이다.
    [SerializeField] private Button _spiritTab; // 정령 스탯 선택 버튼이다.
    [SerializeField] private GameObject _playerList; // 용사 다섯 능력치 목록이다.
    [SerializeField] private GameObject _spiritList; // 정령 네 능력치 목록이다.

    /// <summary>첫 진입만 용사로 시작하고, 패널을 다시 열 때는 선택한 탭을 유지한다.</summary>
    private void Awake()
    {
        _playerTab.onClick.AddListener(() => ShowTab(false));
        _spiritTab.onClick.AddListener(() => ShowTab(true));
        ShowTab(false);
    }

    /// <summary>선택한 계열의 전체 능력치 목록과 탭 강조를 함께 전환한다.</summary>
    private void ShowTab(bool showSpirit)
    {
        _playerTab.interactable = showSpirit;
        _spiritTab.interactable = !showSpirit;
        _playerList.SetActive(!showSpirit);
        _spiritList.SetActive(showSpirit);
    }
}
