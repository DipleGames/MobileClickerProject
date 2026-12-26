using UnityEngine;

/// <summary>한 번의 먹이에 필요한 재료와 단계별 천장, 천장 이전 진화 목표를 관리한다.</summary>
[CreateAssetMenu(fileName = "SpiritGrowthConfig", menuName = "Config/SpiritGrowthConfig")]
public sealed class SpiritGrowthConfig : ScriptableObject
{
    [SerializeField] private ItemConfig _essence; // 인벤토리와 정수 광산에서 공유하는 정령의 정수다.
    [SerializeField, Min(0.1f)] private float _feedInterval = 0.4f; // 연속 먹이 한 번과 다음 먹이 사이의 초다.
    [SerializeField, Range(0f, 100f)] private float _earlyEvolutionPercent = 25f; // 한 단계에서 천장 전에 진화할 누적 확률(%)이다.
    [Tooltip("0→1부터 9→10까지 현재 단계 순서대로 입력합니다.")]
    [SerializeField] private int[] _thresholds = { 10, 20, 30, 50, 80, 130, 210, 440, 650, 1190 }; // 해당 수량을 채우는 즉시 확정 진화한다.

    public ItemConfig Essence => _essence;
    public float FeedInterval => Mathf.Max(0.1f, _feedInterval);
    public double EarlyEvolutionProbability => Mathf.Clamp(_earlyEvolutionPercent, 0f, 100f) / 100d;

    /// <summary>현재 단계의 천장을 읽고 잘못된 설정과 최대 단계는 먹이를 줄 수 없도록 0을 반환한다.</summary>
    public int GetThreshold(int grade)
    {
        if (_thresholds == null || grade < 0 || grade >= SpiritAwakeningData.MaxGrade || grade >= _thresholds.Length)
        {
            return 0;
        }
        return Mathf.Max(0, _thresholds[grade]);
    }
}
