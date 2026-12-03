using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 기존 로비 버튼과 폰트를 사용해 저장 비교 또는 실패 안내 창을 표시한다.
/// </summary>
public sealed class CloudSaveChoiceView : MonoBehaviour
{
    private GameObject _panel; // 현재 표시 중인 선택 창

    /// <summary>
    /// 기존 로비 스타일로 두 선택지를 표시한다.
    /// </summary>
    public void Show(Button template, string message, string firstLabel, string secondLabel, Action<bool> completed)
    {
        Hide();
        _panel = new GameObject("CloudSaveChoice", typeof(RectTransform), typeof(Image));
        _panel.transform.SetParent(template.transform.parent, false);
        SetRect(_panel.GetComponent<RectTransform>(), Vector2.zero, Vector2.one);
        _panel.GetComponent<Image>().color = new Color(0.03f, 0.03f, 0.05f, 0.98f);

        var labelObject = new GameObject("Comparison", typeof(RectTransform), typeof(TextMeshProUGUI));
        labelObject.transform.SetParent(_panel.transform, false);
        SetRect(labelObject.GetComponent<RectTransform>(), new Vector2(0.06f, 0.28f), new Vector2(0.94f, 0.94f));
        var label = labelObject.GetComponent<TextMeshProUGUI>();
        var sourceText = template.GetComponentInChildren<TMP_Text>(true);
        label.font = sourceText.font;
        label.text = message;
        label.richText = false;
        label.alignment = TextAlignmentOptions.Center;
        label.enableAutoSizing = true;
        label.fontSizeMin = 18f;
        label.fontSizeMax = 38f;
        label.raycastTarget = false;

        CreateButton(template, firstLabel, 0.15f, 0.24f, () => Complete(true, completed));
        CreateButton(template, secondLabel, 0.03f, 0.12f, () => Complete(false, completed));
    }

    /// <summary>
    /// 선택 창을 닫고 입력을 즉시 차단한다.
    /// </summary>
    public void Hide()
    {
        if (_panel != null)
        {
            _panel.SetActive(false);
            Destroy(_panel);
            _panel = null;
        }
    }

    /// <summary>
    /// 로비 버튼 이미지를 재사용하고 선택 창 전용 입력을 연결한다.
    /// </summary>
    private void CreateButton(Button template, string label, float minY, float maxY, Action clicked)
    {
        Button button = Instantiate(template, _panel.transform);
        button.name = label;
        button.gameObject.SetActive(true);
        button.interactable = true;
        button.onClick = new Button.ButtonClickedEvent();
        button.onClick.AddListener(() => clicked());
        button.GetComponentInChildren<TMP_Text>(true).text = label;
        SetRect(button.GetComponent<RectTransform>(), new Vector2(0.08f, minY), new Vector2(0.92f, maxY));
    }

    /// <summary>
    /// 중복 입력을 막도록 창을 닫은 뒤 선택 결과를 전달한다.
    /// </summary>
    private void Complete(bool first, Action<bool> completed)
    {
        Hide();
        completed(first);
    }

    /// <summary>
    /// 안전 영역에 대한 상대 위치로 UI를 배치한다.
    /// </summary>
    private static void SetRect(RectTransform rect, Vector2 min, Vector2 max)
    {
        rect.anchorMin = min;
        rect.anchorMax = max;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    /// <summary>
    /// 로비를 떠날 때 남아 있는 선택 창을 정리한다.
    /// </summary>
    private void OnDisable()
    {
        Hide();
    }
}
