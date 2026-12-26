using System;

/// <summary>자동 재련의 목표 단계와 진행 속도, 저장 요청 간격을 관리한다.</summary>
public sealed class AutoRefinement
{
    private const int AttemptsPerBatch = 10; // 한 번의 정산에서 처리할 최대 시도 횟수다.
    private const float BatchInterval = 0.1f; // 정산 사이에 중지 입력을 받을 게임 시간이다.
    private const int BatchesPerSave = 10; // 자동 재련 중 약 1초 분량의 정산을 모아 저장한다.
    private readonly RefinementManager _manager; // 수동 재련과 같은 확률과 비용을 적용한다.
    private float _elapsed; // 다음 정산을 기다린 시간이다.
    private int _unsavedBatches; // 마지막 저장 요청 이후 골드를 지불한 묶음 수다.

    public int TargetLevel { get; private set; }
    public long Attempts { get; private set; }
    public bool IsRunning { get; private set; }
    public bool TargetReached => _manager.CurrentLevel >= TargetLevel;

    /// <summary>다음 무기 외형을 얻는 단계를 첫 목표로 지정한다.</summary>
    public AutoRefinement(RefinementManager manager)
    {
        _manager = manager;
        int interval = RefinementConfig.WeaponChangeInterval;
        SetTarget((manager.CurrentLevel / interval + 1) * interval);
    }

    /// <summary>정지 중에만 현재보다 높은 단계부터 최고 단계까지 목표를 지정한다.</summary>
    public void SetTarget(int level)
    {
        if (IsRunning)
        {
            return;
        }

        int minimum = Math.Min(_manager.CurrentLevel + 1, RefinementConfig.MaxLevel);
        TargetLevel = Math.Clamp(level, minimum, RefinementConfig.MaxLevel);
        Attempts = 0;
    }

    /// <summary>목표가 남아 있을 때만 새 시도를 시작한다.</summary>
    public void Start()
    {
        if (IsRunning || TargetReached)
        {
            return;
        }

        Attempts = 0;
        _elapsed = 0f;
        IsRunning = true;
    }

    /// <summary>목표와 시도 횟수를 유지한 채 재련을 멈추고 남은 정산분의 저장을 요청한다.</summary>
    public void Stop()
    {
        IsRunning = false;
        RequestSaveIfNeeded();
    }

    /// <summary>한 번에 한 묶음씩 정산하고 저장 간격에 도달하거나 재련이 끝나면 저장을 요청한다.</summary>
    public bool TryAdvance(float deltaTime)
    {
        if (!IsRunning || deltaTime <= 0f)
        {
            return false;
        }

        _elapsed += deltaTime;
        if (_elapsed < BatchInterval)
        {
            return false;
        }

        _elapsed %= BatchInterval;
        int attempts = _manager.RefineUpTo(TargetLevel, AttemptsPerBatch, out bool canContinue);
        if (attempts > 0)
        {
            Attempts += attempts;
            _unsavedBatches++;
        }

        if (!canContinue)
        {
            Stop();
        }
        else if (_unsavedBatches >= BatchesPerSave)
        {
            RequestSaveIfNeeded();
        }

        return true;
    }

    /// <summary>정산 후 중지와 패널 닫기가 이어져도 같은 결과로 두 번 요청하지 않는다.</summary>
    private void RequestSaveIfNeeded()
    {
        if (_unsavedBatches == 0)
        {
            return;
        }

        _unsavedBatches = 0;
        SaveDataChanges.Notify();
    }
}
