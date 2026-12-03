using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 로비 버튼 입력과 안내 메시지 표시를 담당한다.
/// </summary>
public sealed class LobbyView : MonoBehaviour
{
    [SerializeField] private Button _startButton; // 게임 시작 버튼
    [SerializeField] private Button _leaderboardButton; // 순위표 버튼
    [SerializeField] private Button _privacyButton; // 개인정보 처리방침 버튼
    [SerializeField] private TextMeshProUGUI _feedbackText; // 인증 상태 안내 문구

    public event Action StartGameRequested;
    public event Action LeaderboardRequested;
    public event Action PrivacyPolicyRequested;

    /// <summary>
    /// 버튼 입력을 로비 이벤트에 연결한다.
    /// </summary>
    private void Awake()
    {
        _startButton.onClick.AddListener(RequestStart);
        _leaderboardButton.onClick.AddListener(RequestLeaderboard);
        _privacyButton.onClick.AddListener(RequestPrivacy);
        _feedbackText.gameObject.SetActive(false);
    }

    /// <summary>
    /// 게임 시작 요청을 전달한다.
    /// </summary>
    private void RequestStart()
    {
        StartGameRequested?.Invoke();
    }

    /// <summary>
    /// 순위표 표시 요청을 전달한다.
    /// </summary>
    private void RequestLeaderboard()
    {
        LeaderboardRequested?.Invoke();
    }

    /// <summary>
    /// 개인정보 처리방침 표시 요청을 전달한다.
    /// </summary>
    private void RequestPrivacy()
    {
        PrivacyPolicyRequested?.Invoke();
    }

    /// <summary>
    /// 안내 메시지를 잠시 표시한다.
    /// </summary>
    public void ShowFeedbackMessage(string message)
    {
        CancelInvoke(nameof(HideFeedbackMessage));
        _feedbackText.text = message;
        _feedbackText.gameObject.SetActive(true);
        Invoke(nameof(HideFeedbackMessage), 2.5f);
    }

    /// <summary>
    /// 안내 메시지를 숨긴다.
    /// </summary>
    private void HideFeedbackMessage()
    {
        _feedbackText.gameObject.SetActive(false);
    }

    /// <summary>
    /// 저장 확인 중 로비 버튼의 중복 요청을 막는다.
    /// </summary>
    public void SetBusy(bool busy)
    {
        _startButton.interactable = !busy;
        _leaderboardButton.interactable = !busy;
        _privacyButton.interactable = !busy;
    }

    /// <summary>
    /// 로비의 버튼 스타일로 저장 비교 및 동기화 안내를 표시한다.
    /// </summary>
    public void ShowSaveChoice(string message, string firstLabel, string secondLabel, Action<bool> completed)
    {
        CloudSaveChoiceView choice = GetComponent<CloudSaveChoiceView>();
        if (choice == null)
        {
            choice = gameObject.AddComponent<CloudSaveChoiceView>();
        }
        choice.Show(_startButton, message, firstLabel, secondLabel, completed);
    }
}
