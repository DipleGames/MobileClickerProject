using System;

/// <summary>전투 씬의 현재 편성과 다음 편성을 유지하고, 입구에서만 별도 훈련 편성을 허용한다.</summary>
public sealed class StageAssetCache
{
    private readonly StageConfig _config; // 스테이지 진행에 따른 편성 키를 제공한다.
    private readonly IAssetProvider _provider; // 로컬 편성의 로딩과 반환을 담당한다.
    private IAssetHandle<StageMonsterGroup> _current; // 현재 전투에 사용 중인 다섯 단계다.
    private IAssetHandle<StageMonsterGroup> _next; // 다음 구간의 선행 요청을 승격할 때까지 보관한다.
    private IAssetHandle<StageMonsterGroup> _training; // 훈련 설정이 현재 편성과 다른 경우에만 유지한다.

    /// <summary>씬의 편성 목록을 공유하며 저장된 첫 단계가 확정될 때까지 로딩을 미룬다.</summary>
    public StageAssetCache(StageConfig config, IAssetProvider provider)
    {
        _config = config;
        _provider = provider;
    }

    /// <summary>편성을 승격하고 화면 교체가 끝날 때 호출자가 반환할 이전 핸들을 넘긴다.</summary>
    public IDisposable ActivateGroup(int stage)
    {
        string key = _config.GetMonsterGroupKey(stage);
        if (_current?.Key == key)
        {
            return null;
        }

        int nextStage = StageProgression.GetGroupStart(stage) + StageProgression.StagesPerGroup;
        string nextKey = _config.GetMonsterGroupKey(nextStage);
        // 첫 진입, 강제 이동, 미리 읽기보다 빠른 처치는 기존의 즉시 대상 교체 순서를 지킨다.
        var incoming = TakeGroup(key);
        var previous = _current;
        _current = incoming;
        if (_next?.Key != nextKey || nextKey == key)
        {
            _next?.Dispose();
            _next = null;
            if (nextKey != key)
            {
                _next = _provider.Load<StageMonsterGroup>(nextKey);
            }
        }
        return previous;
    }

    /// <summary>이미 요청한 편성은 다시 로드하지 않고, 실패한 선행 요청은 실제 진입 시 새로 시도한다.</summary>
    private IAssetHandle<StageMonsterGroup> TakeGroup(string key)
    {
        IAssetHandle<StageMonsterGroup> handle;
        if (_next?.Key == key && !_next.HasFailed)
        {
            handle = _next;
            _next = null;
        }
        else
        {
            if (_next?.Key == key)
            {
                _next.Dispose();
                _next = null;
            }
            handle = _provider.Load<StageMonsterGroup>(key);
        }

        try
        {
            handle.GetAsset();
            return handle;
        }
        catch
        {
            handle.Dispose();
            throw;
        }
    }

    /// <summary>일반 전투와 입구 훈련에 사용할 원본을 찾고 훈련 중에도 원본 모션을 유지한다.</summary>
    public MonsterData GetTemplate(int stage)
    {
        string key = _config.GetMonsterGroupKey(stage);
        if (_current?.Key == key)
        {
            return _current.GetAsset().GetTemplate(stage);
        }
        if (stage != _config.trainingStage)
        {
            throw new InvalidOperationException($"활성 편성과 다른 스테이지입니다. {stage}");
        }
        _training ??= TakeGroup(key);
        return _training.GetAsset().GetTemplate(stage);
    }

    /// <summary>입구에서 일반 전투로 돌아와 샌드백 모션을 교체한 뒤 별도 훈련 편성을 놓는다.</summary>
    public void ReleaseTrainingGroup()
    {
        _training?.Dispose();
        _training = null;
    }

    /// <summary>씬 종료 시 진행 중인 선행 요청과 활성 편성의 모든 참조를 반환한다.</summary>
    public void Release()
    {
        ReleaseTrainingGroup();
        _next?.Dispose();
        _next = null;
        _current?.Dispose();
        _current = null;
    }
}
