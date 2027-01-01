using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>환경 설정과 일시정지 창의 프레임 선택 버튼과 안내 문구를 표시한다.</summary>
public sealed class FrameRateView : MonoBehaviour
{
    [Serializable]
    private sealed class FrameRateOption
    {
        [SerializeField] private int _fps; // 이 버튼이 요청하는 초당 프레임 수다.
        [SerializeField] private Button _button; // 프리팹에서 지정한 목표 FPS를 선택하는 버튼이다.
        [SerializeField] private TMP_Text _label; // 지원 여부에 관계없이 숫자와 FPS를 한 줄로 표시한다.
        [SerializeField] private GameObject _selection; // 선택한 버튼에만 표시하는 금색 선과 체크다.
        [SerializeField] private GameObject _unavailable; // 지원하지 않는 항목 아래에 보이는 미지원 표시다.

        /// <summary>이 버튼에 지정한 목표 FPS를 클릭 시 전달한다.</summary>
        public void Bind(Action<int> select)
        {
            _button.onClick.AddListener(() => select(_fps));
        }

        /// <summary>지원 여부와 선택 상태에 맞춰 버튼 배경, 체크와 글자색을 갱신한다.</summary>
        public void Show(Sprite selectedSprite, Sprite normalSprite)
        {
            bool supported = FrameRateSettings.IsSupported(_fps);
            bool selected = FrameRateSettings.Current == _fps;
            _button.interactable = supported;
            _button.image.sprite = selected ? selectedSprite : normalSprite;
            _selection.SetActive(selected);
            _unavailable.SetActive(!supported);
            _label.color = !supported ? new Color32(160, 152, 173, 255)
                : selected ? new Color32(255, 207, 120, 255) : new Color32(249, 238, 227, 255);
        }
    }

    [SerializeField] private FrameRateOption[] _options; // 30, 60, 90, 120 FPS 순서의 공용 버튼이다.
    [SerializeField] private TMP_Text _hint; // 배터리 사용량과 즉시 적용 여부를 안내한다.
    [SerializeField] private Sprite _selectedSprite; // 선택한 항목에 쓰는 갈색 배경이다.
    [SerializeField] private Sprite _normalSprite; // 선택하지 않은 항목에 쓰는 남색 배경이다.

    /// <summary>창을 다시 열어도 클릭이 중복되지 않도록 버튼마다 한 번만 연결한다.</summary>
    private void Awake()
    {
        foreach (FrameRateOption option in _options)
        {
            option.Bind(SelectFrameRate);
        }
    }

    /// <summary>창을 열 때 다른 씬에서 선택한 값과 현재 기기의 지원 상태를 반영한다.</summary>
    private void OnEnable()
    {
        FrameRateSettings.Refresh();
        UpdateSelection();
    }

    /// <summary>선택을 즉시 적용하고 창을 닫지 않은 채 화면을 갱신한다.</summary>
    private void SelectFrameRate(int fps)
    {
        FrameRateSettings.SetFrameRate(fps);
        UpdateSelection();
    }

    /// <summary>네 버튼과 현재 목표 FPS에 맞는 안내 문구를 함께 표시한다.</summary>
    private void UpdateSelection()
    {
        foreach (FrameRateOption option in _options)
        {
            option.Show(_selectedSprite, _normalSprite);
        }

        _hint.text = FrameRateSettings.Current switch
        {
            30 => "배터리를 아껴요",
            60 => "선택 즉시 적용",
            _ => "배터리 소모가 늘어날 수 있어요"
        };
        _hint.color = FrameRateSettings.Current > 60
            ? new Color32(255, 177, 138, 255) : new Color32(191, 179, 203, 255);
    }
}
