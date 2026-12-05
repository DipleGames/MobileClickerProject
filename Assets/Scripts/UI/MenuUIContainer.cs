using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class MenuUIContainer : MonoBehaviour
{
    [SerializeField] private List<Button> _menuButtonList = new List<Button>();
    public List<Button> MenuButtonList => _menuButtonList;

    [SerializeField] private GridLayoutGroup _gridLayoutGroup;

    private float _width;
    private float _height;

    /// <summary>
    /// 자식 오브젝트에서 메뉴 버튼을 수집한다.
    /// </summary>
    void Awake()
    {
        for (int i = 0; i < transform.childCount; i++)
        {
            Button menuButton = transform.GetChild(i).GetComponent<Button>();
            _menuButtonList.Add(menuButton);
        }
    }

    void Start()
    {
        _width = GetComponent<RectTransform>().rect.width;
        _height = GetComponent<RectTransform>().rect.height;

        _gridLayoutGroup.cellSize = new Vector2(_width / transform.childCount, _height);
    }

    /// <summary>
    /// 클릭한 메뉴 인덱스에 해당하는 콘텐츠 패널을 표시한다.
    /// </summary>
    public void HandleMenuButtonClicked(int index)
    {
        HUDManager.Instance.ShowContentPanelUI(index);
    }
}
