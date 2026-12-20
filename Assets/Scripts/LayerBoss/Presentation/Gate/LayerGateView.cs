using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>계층의 입구에서 흑일과 계층 이름을 표시하고 준비와 도전 버튼을 함께 전환한다.</summary>
public sealed class LayerGateView : MonoBehaviour
{
    [SerializeField] private TMP_Text _floor; // 현재 계층 번호와 도전할 보스 이름
    [SerializeField] private Button _summon; // 샌드백 소환
    [SerializeField] private Button _challenge; // 계층 보스 도전

    public Button.ButtonClickedEvent SummonRequested => _summon.onClick;
    public Button.ButtonClickedEvent ChallengeRequested => _challenge.onClick;

    /// <summary>도전 대기로 돌아와 두 버튼을 복원하고 훈련 대상이 없는 경우 소환만 막는다.</summary>
    public void Show(LayerBossChallenge challenge, bool canTrain)
    {
        _floor.text = $"제 {challenge.Layer} 계층  ·  {challenge.Name}";
        _summon.interactable = canTrain;
        _summon.gameObject.SetActive(true);
        _challenge.gameObject.SetActive(true);
        gameObject.SetActive(true);
    }

    /// <summary>연출과 두 버튼을 숨겨 훈련이나 컷신 중 추가 입력을 받지 않는다.</summary>
    public void Hide()
    {
        gameObject.SetActive(false);
        _summon.gameObject.SetActive(false);
        _challenge.gameObject.SetActive(false);
    }
}
