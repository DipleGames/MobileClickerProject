using System;

/// <summary>스테이지, 재련과 각성 이벤트를 수집한다.</summary>
internal sealed class GrowthCollector : IArtifactCollector
{
    private Action<ArtifactEvent> _record; // 진행 기록을 한 곳에서 갱신하는 콜백이다.
    private StageManager _stageManager; // 스테이지 전환과 현재 전투 구역을 제공한다.
    private RefinementManager _refinement; // 결제가 확정된 묶음의 최고 단계를 전달한다.
    private SpiritAwakeningManager _awakening; // 현재 계정의 각성 단계를 제공한다.

    /// <summary>최고 스테이지 경신, 재련과 각성 이벤트를 연결한다.</summary>
    public void Subscribe(Action<ArtifactEvent> record)
    {
        _record = record;
        _stageManager = StageManager.Instance;
        _refinement = RefinementManager.Instance;
        _awakening = GameManager.Instance.Awakening;

        _stageManager.OnHighestStageChanged += RecordHighestStage;
        _refinement.RefinementSettled += RecordRefinement;
        _awakening.GradeChanged += RecordAwakening;
    }

    /// <summary>최고층과 재련, 각성 이벤트를 구독했던 대상에서 해제한다.</summary>
    public void Unsubscribe()
    {
        if (_stageManager != null)
        {
            _stageManager.OnHighestStageChanged -= RecordHighestStage;
        }
        if (_refinement != null)
        {
            _refinement.RefinementSettled -= RecordRefinement;
        }
        if (_awakening != null)
        {
            _awakening.GradeChanged -= RecordAwakening;
        }
    }

    /// <summary>새로 도달한 최고층을 유물 해금 조건에 전달한다.</summary>
    private void RecordHighestStage(int stage)
    {
        _record(new ArtifactEvent(ArtifactConditionType.HighestStage, value: stage));
    }

    /// <summary>중간 단계가 하락하기 전에도 실제로 도달한 최고 기록을 남긴다.</summary>
    private void RecordRefinement(int level)
    {
        _record(new ArtifactEvent(ArtifactConditionType.RefinementLevel, value: level));
    }

    /// <summary>저장이 끝난 각성 단계가 바뀌면 해당 유물만 검사한다.</summary>
    private void RecordAwakening(int grade)
    {
        _record(new ArtifactEvent(ArtifactConditionType.AwakeningGrade));
    }
}
