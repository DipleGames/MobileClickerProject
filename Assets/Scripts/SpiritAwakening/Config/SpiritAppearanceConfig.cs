using System;
using UnityEngine;

/// <summary>한 외형의 정면 초상화와 전투 크기, 대기·공격·시전 모션을 함께 관리한다.</summary>
[Serializable]
public sealed class SpiritAppearance
{
    [SerializeField] private Sprite _portrait; // 각성 화면에서 사용할 정면 모습이다.
    [SerializeField, Min(0.01f)] private float _battleScale = 1f; // 기본 정령 표시 크기에 대한 비율이다.
    [ResourcePath(typeof(SpiritMotion))]
    [SerializeField] private string _motionPath; // 선택한 단계의 전투 모션만 읽는 경로다.

    public Sprite Portrait => _portrait;
    public float BattleScale => _battleScale;
    public RuntimeAnimatorController Controller => string.IsNullOrEmpty(_motionPath)
        ? null : Resources.Load<SpiritMotion>(_motionPath)?.Controller;
}

/// <summary>기본 정령과 각성 1~10단계의 표시 리소스를 제공한다.</summary>
[CreateAssetMenu(fileName = "SpiritAppearanceConfig", menuName = "Config/SpiritAppearanceConfig")]
public sealed class SpiritAppearanceConfig : ScriptableObject
{
    public const int LastAppearance = 10; // 이 단계부터는 최종 외형을 유지한다.

    [Tooltip("0은 기본 정령, 1~10은 각성 단계 순서입니다.")]
    [SerializeField] private SpiritAppearance[] _appearances = new SpiritAppearance[LastAppearance + 1]; // 단계 순서로 등록하는 외형이다.

    /// <summary>표시할 외형만 0~10 범위에서 조회한다. 등록하지 않은 단계는 비워 둔다.</summary>
    public SpiritAppearance GetAppearance(int level)
    {
        int index = Mathf.Clamp(level, 0, LastAppearance);
        return _appearances != null && index < _appearances.Length ? _appearances[index] : null;
    }
}
