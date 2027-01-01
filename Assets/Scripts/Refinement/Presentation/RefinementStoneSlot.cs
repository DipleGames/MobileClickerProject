using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>재련 화면에 배치된 재련석 한 종류의 보유량, 효과와 선택 상태를 표시한다.</summary>
[Serializable]
public sealed class RefinementStoneSlot
{
    [SerializeField] private ItemConfig _item; // 이름과 아이콘, 확률 보정값을 읽을 재련석이다.
    [SerializeField] private Button _button; // 선택한 재련석을 다시 누르면 해제하는 버튼이다.
    [SerializeField] private Image _icon; // 아이템에 등록한 그림을 표시한다.
    [SerializeField] private TextMeshProUGUI _countText; // 현재 프로필의 종류별 재련석 보유량이다.
    [SerializeField] private TextMeshProUGUI _effectText; // 적용 전에는 확률 보정, 적용 중에는 시도당 소모량을 안내한다.
    [SerializeField] private TextMeshProUGUI _actionText; // 적용과 해제, 소진 상태를 안내한다.

    private Action<ItemConfig> _onClicked; // 재련 화면에 선택한 아이템을 전달한다.
    private IRefinementRateEffect _effect; // 등록된 재련석의 확률 보정 효과다.
    private int _displayedCount = -1; // 같은 정산의 수량 알림과 단계 알림이 겹쳐도 표시 문구를 한 번만 만든다.
    private float _displayedRateBonus = float.NaN; // 보정값이 바뀔 때만 안내를 만든다.
    private string _bonusLabel; // 현재 재련석의 확률 보정 안내다.

    public ItemConfig Item => _item;

    /// <summary>재련창을 열 때 설정된 아이템과 효과를 읽고 선택 입력을 연결한다.</summary>
    public void Bind(Action<ItemConfig> onClicked)
    {
        _onClicked = onClicked;
        _effect = RefinementManager.IsRefinementStone(_item) ? (IRefinementRateEffect)_item.Effect : null;
        _icon.sprite = _item != null ? _item.Icon : null;
        _icon.enabled = _icon.sprite != null;
        _displayedCount = -1;
        _button.onClick.AddListener(HandleButtonClicked);
    }

    /// <summary>재련창을 닫을 때 버튼 입력과 화면 참조를 해제한다.</summary>
    public void Unbind()
    {
        _button.onClick.RemoveListener(HandleButtonClicked);
        _onClicked = null;
    }

    /// <summary>눌린 칸에 연결된 재련석을 재련 화면에 알린다.</summary>
    private void HandleButtonClicked()
    {
        _onClicked?.Invoke(_item);
    }

    /// <summary>재련석 보유량과 적용 효과를 표시하고 자동 재련 중에는 선택을 잠근다.</summary>
    public void UpdateDisplay(RefinementManager manager, bool canAttempt, bool running, Color actionColor)
    {
        int count = manager.GetStoneCount(_item);
        if (count != _displayedCount)
        {
            _displayedCount = count;
            _countText.text = _item != null ? $"{_item.DisplayName} {count:N0}개" : "재료 미설정";
        }
        if (_effect != null && _displayedRateBonus != _effect.RateBonus)
        {
            _displayedRateBonus = _effect.RateBonus;
            _bonusLabel = $"성공 +{_displayedRateBonus:0.##}%p  실패 -{_displayedRateBonus:0.##}%p";
        }

        bool applied = _item != null && manager.AppliedStone == _item;
        _button.interactable = canAttempt && _effect != null && count > 0 && !running;
        _actionText.text = GetActionText(canAttempt, count, running, applied);
        if (_effect == null)
        {
            _effectText.text = "효과 미설정";
        }
        else
        {
            _effectText.text = applied ? "적용 중 · 1회당 1개" : _bonusLabel;
        }
        _actionText.color = applied ? new Color32(128, 229, 189, 255) : actionColor;
        _button.image.color = applied ? new Color32(117, 244, 204, 255) : Color.white;
    }

    /// <summary>재련석을 선택할 수 없는 이유를 먼저 표시하고 선택 가능하면 적용 또는 해제를 안내한다.</summary>
    private string GetActionText(bool canAttempt, int count, bool running, bool applied)
    {
        if (!canAttempt)
        {
            return "종료";
        }
        if (_effect == null)
        {
            return "불가";
        }
        if (count == 0)
        {
            return "없음";
        }
        if (running)
        {
            return "잠김";
        }
        return applied ? "해제" : "적용";
    }
}
