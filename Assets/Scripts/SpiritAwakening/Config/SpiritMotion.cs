using UnityEngine;

/// <summary>초상화 목록을 조회할 때 모든 단계의 전투 모션이 함께 로드되지 않도록 분리한다.</summary>
[CreateAssetMenu(menuName = "Config/Spirit Motion")]
public sealed class SpiritMotion : ScriptableObject
{
    [SerializeField] private RuntimeAnimatorController _controller; // 해당 각성 단계의 원본 또는 오버라이드다.

    public RuntimeAnimatorController Controller => _controller;
}
