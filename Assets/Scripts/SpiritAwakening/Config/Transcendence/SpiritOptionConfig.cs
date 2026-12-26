using UnityEngine;

/// <summary>초월 슬롯의 표시 문구와 전투에서 사용하는 피해율을 함께 관리한다.</summary>
public abstract class SpiritOptionConfig : ScriptableObject
{
    [SerializeField, Min(1)] private int _id = 1; // 목록 순서가 바뀌어도 유지하는 효과 식별자다.
    [SerializeField] private string _displayName; // 접힌 슬롯에도 표시하는 짧은 이름이다.
    [SerializeField] private Sprite _icon; // 효과를 구분하는 아이콘이다.
    [SerializeField, TextArea(2, 6)] private string _description; // 선택 시 줄바꿈과 세로 스크롤을 지원하는 설명 원문이다.
    [SerializeField] private string _statLabel; // 발당 피해, 총 피해 등 증폭되는 항목이다.
    [SerializeField] private string _basis; // 정령 공격력 또는 누적 피해 등 백분율을 적용할 기준이다.
    [SerializeField, Min(0)] private int _basePercent = 100; // 증폭 전 피해 계수 또는 피해 저장 비율이다.

    public int Id => _id;
    public string DisplayName => _displayName;
    public Sprite Icon => _icon;
    public virtual string Description => _description ?? string.Empty;
    public string StatLabel => _statLabel;
    public string Basis => _basis;
    protected int BasePercent => _basePercent;

    /// <summary>슬롯 레벨에 따른 전투와 증폭 미리보기 공통 백분율을 계산한다.</summary>
    public abstract double CalculateDamagePercent(int level);
}
