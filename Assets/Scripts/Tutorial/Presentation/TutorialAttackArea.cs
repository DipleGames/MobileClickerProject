using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>실전처럼 HUD가 받지 않은 배경 터치를 누르는 순간 훈련용 기본 공격으로 전달한다.</summary>
[RequireComponent(typeof(Image))]
public sealed class TutorialAttackArea : MonoBehaviour, IPointerDownHandler
{
    [SerializeField] private Image _background; // 훈련장 HUD 뒤에 깔린 전체 화면 배경
    [SerializeField] private RectTransform _safeArea; // 실전과 같은 배율로 정렬된 터치 허용 범위
    private Action _onAttack; // 현재 기본 공격 한 번을 기다리는 단계

    internal RectTransform SafeArea => _safeArea;

    /// <summary>일반 공격 안내 중에만 배경이 터치를 받도록 한다.</summary>
    internal void SetAttackHandler(Action onAttack)
    {
        _onAttack = onAttack;
        _background.raycastTarget = onAttack != null;
    }

    /// <summary>안전 영역 안에서 HUD를 통과한 첫 입력만 받는다.</summary>
    public void OnPointerDown(PointerEventData eventData)
    {
        if (_onAttack != null && RectTransformUtility.RectangleContainsScreenPoint(
            _safeArea, eventData.position, eventData.pressEventCamera))
        {
            _onAttack.Invoke();
        }
    }
}
