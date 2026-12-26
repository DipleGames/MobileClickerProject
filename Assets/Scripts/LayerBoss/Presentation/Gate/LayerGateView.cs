using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>계층 입구에서 흑일과 계층 번호를 표시하고 소환과 도전 버튼을 함께 전환한다.</summary>
public sealed class LayerGateView : MonoBehaviour
{
    [SerializeField] private TMP_Text _floor; // 입구에 표시할 계층 번호
    [SerializeField] private Button _summon; // 샌드백 소환
    [SerializeField] private Button _challenge; // 계층 보스 도전

    private HUDManager _hud; // 계층 입구가 열려 있는 동안 하단 메뉴의 변경을 구독한다.

    public Button.ButtonClickedEvent SummonRequested => _summon.onClick;
    public Button.ButtonClickedEvent ChallengeRequested => _challenge.onClick;

    /// <summary>메뉴를 열어 둔 채 계층 입구에 도착해도 현재 패널 상태부터 반영한다.</summary>
    private void OnEnable()
    {
        _hud = HUDManager.Instance;
        if (_hud != null)
        {
            _hud.ContentPanelChanged += UpdateButtonVisibility;
        }
        UpdateButtonVisibility();
    }

    /// <summary>계층 입구를 떠나면 메뉴를 닫아도 입구 버튼이 다시 나타나지 않도록 구독을 해제한다.</summary>
    private void OnDisable()
    {
        if (_hud != null)
        {
            _hud.ContentPanelChanged -= UpdateButtonVisibility;
            _hud = null;
        }
    }

    /// <summary>콘텐츠 패널이 열리면 입구 연출과 소환 가능 상태는 유지하고 두 버튼의 표시와 입력만 끈다.</summary>
    private void UpdateButtonVisibility()
    {
        bool visible = _hud == null || !_hud.HasOpenContentPanel();
        _summon.gameObject.SetActive(visible);
        _challenge.gameObject.SetActive(visible);
    }

    /// <summary>계층 입구를 열고 훈련 대상이 없으면 소환을 막는다.</summary>
    public void Show(int layer, bool canTrain)
    {
        _floor.text = $"제 {layer} 계층";
        _summon.interactable = canTrain;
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
