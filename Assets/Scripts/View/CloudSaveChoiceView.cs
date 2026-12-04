using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 씬에 미리 배치한 저장 확인 창의 문구와 선택 입력을 담당한다.
/// </summary>
public sealed class CloudSaveChoiceView : MonoBehaviour
{
    [SerializeField] private GameObject _panel; // 하이라키에서 편집하는 저장 확인 창
    [SerializeField] private TextMeshProUGUI _messageText; // 저장 비교와 복원 안내 문구
    [SerializeField] private Button _firstButton; // 클라우드 우선 선택 또는 재시도 버튼
    [SerializeField] private Button _secondButton; // 백업 복원 또는 취소 버튼
    [SerializeField] private TMP_Text _firstButtonText; // 첫 번째 선택지 문구
    [SerializeField] private TMP_Text _secondButtonText; // 두 번째 선택지 문구
    private Action<bool> _completed; // 현재 선택을 전달할 콜백

    /// <summary>
    /// 씬에 연결된 버튼의 입력을 등록하고 창을 숨긴다.
    /// </summary>
    private void Awake()
    {
        _firstButton.onClick.AddListener(HandleFirstOptionClicked);
        _secondButton.onClick.AddListener(HandleSecondOptionClicked);
        Hide();
    }

    /// <summary>
    /// 배치된 UI의 문구만 갱신하고 두 선택지를 표시한다.
    /// </summary>
    public void Show(string message, string firstLabel, string secondLabel, Action<bool> completed)
    {
        _completed = completed;
        _messageText.text = message;
        _firstButtonText.text = firstLabel;
        _secondButtonText.text = secondLabel;
        _panel.SetActive(true);
    }

    /// <summary>
    /// 선택을 취소하고 배치된 창을 숨긴다.
    /// </summary>
    public void Hide()
    {
        _completed = null;
        _panel.SetActive(false);
    }

    /// <summary>
    /// 첫 번째 선택을 전달한다.
    /// </summary>
    private void HandleFirstOptionClicked()
    {
        CompleteChoice(true);
    }

    /// <summary>
    /// 두 번째 선택을 전달한다.
    /// </summary>
    private void HandleSecondOptionClicked()
    {
        CompleteChoice(false);
    }

    /// <summary>
    /// 중복 입력을 막도록 창을 숨긴 뒤 선택 결과를 전달한다.
    /// </summary>
    private void CompleteChoice(bool first)
    {
        Action<bool> completed = _completed;
        Hide();
        completed?.Invoke(first);
    }

    /// <summary>
    /// 로비 이탈 시 남은 선택을 취소한다.
    /// </summary>
    private void OnDisable()
    {
        Hide();
    }
}
