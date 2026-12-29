using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class MenuUIContainer : MonoBehaviour
{
    [SerializeField] private List<Button> _menuButtonList = new List<Button>(); // 콘텐츠 패널 순서에 맞춘 메뉴 버튼 목록이다.
    public List<Button> MenuButtonList => _menuButtonList;

    [SerializeField] private GridLayoutGroup _gridLayoutGroup; // 메뉴 버튼 배치 레이아웃이다.

    /// <summary>
    /// 자식 오브젝트에서 메뉴 버튼을 수집한다.
    /// </summary>
    void Awake()
    {
        if (_menuButtonList.Count > 0)
        {
            return;
        }
        for (int i = 0; i < transform.childCount; i++)
        {
            Button menuButton = transform.GetChild(i).GetComponent<Button>();
            if (menuButton != null)
            {
                _menuButtonList.Add(menuButton);
            }
        }
    }

    /// <summary>
    /// 메뉴 영역에 버튼을 맞추고 초기 패널 상태를 강조 표시에 반영한다.
    /// </summary>
    void Start()
    {
        UpdateButtonSize();
        UpdateMenuSelection(false);
    }

    /// <summary>화면을 접거나 펼쳐 메뉴 영역이 바뀌면 버튼 크기를 다시 맞춘다.</summary>
    private void OnRectTransformDimensionsChange()
    {
        UpdateButtonSize();
    }

    /// <summary>하단 메뉴의 가로 폭을 버튼 수에 맞춰 균등하게 나눈다.</summary>
    private void UpdateButtonSize()
    {
        if (_gridLayoutGroup == null || _menuButtonList.Count == 0)
        {
            return;
        }

        Rect bounds = ((RectTransform)transform).rect;
        _gridLayoutGroup.cellSize = new Vector2(bounds.width / _menuButtonList.Count, bounds.height);
    }

    /// <summary>
    /// 콘텐츠 패널을 전환하고 열려 있는 메뉴에만 강조를 표시한다.
    /// </summary>
    public void HandleMenuButtonClicked(int index)
    {
        if (index < 0 || index >= _menuButtonList.Count)
        {
            return;
        }
        HUDManager.Instance.ShowContentPanelUI(index);
        UpdateMenuSelection(true);
    }

    /// <summary>
    /// 각 패널의 실제 활성 상태를 메뉴 버튼의 선택 표시에 전달한다.
    /// </summary>
    private void UpdateMenuSelection(bool animate)
    {
        for (int i = 0; i < _menuButtonList.Count; i++)
        {
            Button button = _menuButtonList[i];
            if (button == null)
            {
                continue;
            }
            MenuButtonUI menuUI = button.GetComponent<MenuButtonUI>();
            if (menuUI != null)
            {
                menuUI.SetSelected(HUDManager.Instance.IsContentPanelOpen(i), animate);
            }
        }
    }
}
