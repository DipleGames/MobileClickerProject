using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>계층 입구에서 흑일과 계층 번호를 표시하고 소환과 도전 버튼을 함께 전환한다.</summary>
public sealed class LayerGateView : MonoBehaviour
{
    [SerializeField] private TMP_Text _floor; // 입구에 표시할 계층 번호
    [SerializeField] private Button _summon; // 샌드백 소환
    [SerializeField] private Button _challenge; // 계층 보스 도전

    public Button.ButtonClickedEvent SummonRequested => _summon.onClick;
    public Button.ButtonClickedEvent ChallengeRequested => _challenge.onClick;

    /// <summary>계층 번호와 두 버튼을 표시하고 훈련 대상이 없으면 소환을 막는다.</summary>
    public void Show(int layer, bool canTrain)
    {
        _floor.text = $"제 {layer} 계층";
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
