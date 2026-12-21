using System;

/// <summary>연결이 돌아온 뒤 로비에 재조회를 요청하거나 플레이 중인 계정의 최신 저장을 비교한다.</summary>
internal sealed class CloudSaveRecovery
{
    private const float InitialDelay = 5f; // 통신 실패 후 첫 재시도까지 기다리는 초
    private const float MaxDelay = 60f; // 연속 실패 시 재시도 간격 상한
    private const float ReadTimeout = 30f; // 게임 중 재조회 응답을 기다리는 초
    private readonly CloudSaveService _cloud; // 로비와 게임이 공유하는 계정별 전송 상태
    private LocalSaveService _readingProfile; // 재조회 중인 로컬 프로필
    private float _deadline; // 진행 중인 재조회 종료 시각
    private float _retryAt; // 다음 재조회가 가능한 시각
    private float _delay = InitialDelay; // 다음 실패 시 적용할 대기 시간
    private bool _offline; // 직전 확인에서 연결이 끊긴 상태였는지 여부

    /// <summary>로비와 같은 클라우드 쓰기 잠금과 계정 검사를 사용한다.</summary>
    public CloudSaveRecovery(CloudSaveService cloud)
    {
        _cloud = cloud;
    }

    /// <summary>게임을 떠날 때 진행 중인 조회만 취소한다. 마지막 업로드는 완료될 때까지 유지한다.</summary>
    public void CancelRead()
    {
        if (_readingProfile != null)
        {
            _readingProfile = null;
            _cloud.DisableUploads();
        }
    }

    /// <summary>연결 복구와 앱 복귀에는 바로 재시도하고 통신 실패가 반복되면 대기 간격을 늘린다.</summary>
    public void CheckConnection(float now, bool connected, bool resumed, LocalSaveService playingProfile, Action refreshLobby)
    {
        bool reconnected = _offline && connected;
        _offline = !connected;
        if (_readingProfile != null)
        {
            if (now < _deadline && connected)
            {
                return;
            }

            _readingProfile = null;
            _cloud.DeferSync();
        }

        if (!connected)
        {
            if (_cloud.CanUpload)
            {
                _cloud.DeferSync();
            }
            return;
        }

        if (!_cloud.NeedsRefresh)
        {
            if (_cloud.CanUpload)
            {
                _retryAt = 0;
                _delay = InitialDelay;
            }
            return;
        }

        if (_retryAt == 0)
        {
            _retryAt = now + _delay;
        }
        if ((!resumed && !reconnected && now < _retryAt) || _cloud.IsWriting || !_cloud.IsSameAccount())
        {
            return;
        }

        _delay = Math.Min(_delay * 2, MaxDelay);
        _retryAt = now + _delay;
        if (playingProfile == null)
        {
            refreshLobby?.Invoke();
            return;
        }

        _readingProfile = playingProfile;
        _deadline = now + ReadTimeout;
        _cloud.RequestLoad(HandleReadCompleted, HandleServerConflict);
    }

    /// <summary>서버에 두 진행이 있으면 임의로 결정을 내리지 않고 로비의 선택 창으로 넘긴다.</summary>
    private void HandleServerConflict(string first, string second, Action<bool> resolve)
    {
        _readingProfile = null;
        _cloud.RequireLobbyChoice();
    }

    /// <summary>응답 시점에 로컬 기록까지 성공한 최신 원문을 비교한다. 플레이 중 복구 파일이나 씬 상태는 바꾸지 않는다.</summary>
    private void HandleReadCompleted(bool success, string cloudJson)
    {
        LocalSaveService local = _readingProfile;
        _readingProfile = null;
        if (local == null)
        {
            return;
        }
        if (!success)
        {
            _cloud.DeferSync();
            return;
        }

        string localJson = local.LastJson;
        SaveData remote = null;
        if (local.WasRecovered || !SaveDataComparison.TryRead(localJson, out SaveData data) ||
            (cloudJson != null && !SaveDataComparison.TryRead(cloudJson, out remote)))
        {
            _cloud.RequireLobbyChoice();
            return;
        }

        string localHash = SaveDataComparison.GetContentHash(data);
        string remoteHash = SaveDataComparison.GetContentHash(remote);
        int choice = SaveDataComparison.ChooseSave(data, localHash, remote, remoteHash);
        bool same = remote != null && localHash == remoteHash && SaveDataComparison.HaveSameMetadata(data, remote);

        // 진행 중인 게임에 다른 저장을 적용하면 다음 자동 저장이 그 진행을 다시 덮어쓴다.
        if (!same && choice >= 0)
        {
            _cloud.RequireLobbyChoice();
            return;
        }

        if (same && !remote.wasMigrated)
        {
            _cloud.EnableUploads(remote, remoteHash);
            return;
        }

        try
        {
            local.ArchiveCloudSnapshot(cloudJson);
        }
        catch (Exception exception)
        {
            SaveDiagnostics.Warn($"재접속 시 클라우드 원본 보관 실패: {exception.Message}");
            _cloud.RequireLobbyChoice();
            return;
        }

        _cloud.EnableUploads(remote, remoteHash);
        _cloud.RequestSnapshot(localJson, data, localHash);
    }
}
