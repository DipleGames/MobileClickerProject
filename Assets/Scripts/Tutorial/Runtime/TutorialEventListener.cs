using System.Collections.Generic;
using UnityEngine.Events;
using UnityEngine.UI;

/// <summary>배경 터치 또는 버튼 클릭을 받으면 현재 단계의 입력을 즉시 닫는다.</summary>
internal sealed class TutorialEventListener
{
    private readonly List<(Button button, UnityAction action)> _bindings = new(); // 현재 열려 있는 입력과 해제할 콜백이다.
    private TutorialAttackArea _attackArea; // 일반 공격을 기다리는 동안만 연결한 훈련장 배경
    internal bool Waiting => _attackArea != null || _bindings.Count > 0;
    internal int Selection { get; private set; } // 장착할 때 누른 슬롯의 순번이다.

    /// <summary>배경을 누르면 다음 전투 동작이 끝날 때까지 추가 입력을 닫는다.</summary>
    internal void ListenForAttack(TutorialAttackArea area)
    {
        _attackArea = area;
        area.SetAttackHandler(Close);
    }

    /// <summary>현재 단계에 허용된 대상 하나를 등록한다.</summary>
    internal void Listen(Button button, int index)
    {
        UnityAction action = () =>
        {
            Selection = index;
            Close();
        };
        _bindings.Add((button, action));
        button.onClick.AddListener(action);
        button.interactable = true;
        button.image.raycastTarget = true;
    }

    /// <summary>단계 종료와 건너뛰기 때 배경 터치와 버튼 구독을 모두 해제한다.</summary>
    internal void Close()
    {
        if (_attackArea != null)
        {
            _attackArea.SetAttackHandler(null);
            _attackArea = null;
        }
        foreach (var binding in _bindings)
        {
            if (binding.button != null)
            {
                binding.button.onClick.RemoveListener(binding.action);
                binding.button.interactable = false;
                binding.button.image.raycastTarget = false;
            }
        }
        _bindings.Clear();
    }
}
