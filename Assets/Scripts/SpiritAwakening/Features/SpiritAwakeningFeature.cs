using System;
using UnityEngine;

/// <summary>단계별 특수 기능의 공용 설정이다. 전투 중 상태와 구독은 활성화한 정령별로 관리한다.</summary>
public abstract class SpiritAwakeningFeature : ScriptableObject
{
    [SerializeField] private string _displayName; // 각성 효과 창의 기능 이름이다.
    [SerializeField] private Sprite _icon; // 단계별 특수 기능을 구분하는 아이콘이다.
    [SerializeField, TextArea] private string _description; // 효과 확인 창에 표시할 기능 설명이다.

    public string DisplayName => _displayName;
    public Sprite Icon => _icon;
    public virtual string Description => _description;

    /// <summary>현재 각성 상태에 기능을 연결하고 프로필 교체나 전투 종료 때 해제할 구독을 반환한다.</summary>
    public abstract IDisposable Activate(SpiritAwakeningEffects effects);
}
