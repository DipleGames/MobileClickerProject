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

    /// <summary>씬을 떠날 때 진행 중인 조회만 취소하고 다음 프로필 확인까지 재조회 예약을 유지한다.</summary>
    public void CancelRead()
    {
        if (_readingProfile != null)
        {
            _readingProfile = null;
            _cloud.DeferSync();
        }
    }

    /// <summary>첫 충돌은 다음 연결 확인 때 비교하고 재시도가 반복되면 대기 간격을 늘린다.</summary>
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

        if (_retryAt == 0 && !_cloud.IsCheckingConflict)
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

    /// <summary>두 클라우드 진행이 이어지고 현재 기기에서 계속해도 안전할 때만 원문을 보관하고 SDK 충돌을 해소한다.</summary>
    private void HandleServerConflict(string first, string second, Action<bool> resolve)
    {
        _cloud.BeginConflictCheck();
        LocalSaveService local = _readingProfile;
        if (local.WasRecovered || !SaveDataComparison.TryRead(local.LastJson, out SaveData data) ||
            !SaveDataComparison.TryRead(first, out SaveData original) ||
            !SaveDataComparison.TryRead(second, out SaveData other))
        {
            SaveDiagnostics.Warn("클라우드 충돌 자동 선택 중단 · 복구본 또는 읽을 수 없는 저장본");
            _readingProfile = null;
            _cloud.RequireLobbyChoice();
            return;
        }

        string originalHash = SaveDataComparison.GetContentHash(original);
        string otherHash = SaveDataComparison.GetContentHash(other);
        int choice = SaveDataComparison.ChooseSave(original, originalHash, other, otherHash);
        SaveData selected = choice < 0 ? original : other;
        string selectedHash = choice < 0 ? originalHash : otherHash;
        if (choice == 0 || !CanKeepLocal(data, SaveDataComparison.GetContentHash(data), selected, selectedHash, out _))
        {
            SaveDiagnostics.Log(choice == 0 ? "클라우드 두 저장본의 진행 분기" : "클라우드 선택 후보가 기기보다 앞서거나 진행 분기");
            _readingProfile = null;
            _cloud.RequireLobbyChoice();
            return;
        }

        try
        {
            local.ArchiveCloudSnapshot(first);
            local.ArchiveCloudSnapshot(second);
        }
        catch (Exception exception)
        {
            SaveDiagnostics.Warn($"충돌 원문 보존 실패: {exception.Message}");
            _readingProfile = null;
            _cloud.RequireLobbyChoice();
            return;
        }

        // SDK가 선택한 슬롯을 다시 열면 그때까지 저장된 기기 진행과 한 번 더 비교한다.
        resolve(choice < 0);
    }

    /// <summary>저장 내용과 메타데이터가 같거나 기존 이력 비교에서 기기 진행을 선택한 경우에만 전투를 유지한다.</summary>
    private static bool CanKeepLocal(SaveData data, string localHash, SaveData remote, string remoteHash, out bool same)
    {
        same = remote != null && localHash == remoteHash && SaveDataComparison.HaveSameMetadata(data, remote);
        return same || SaveDataComparison.ChooseSave(data, localHash, remote, remoteHash) < 0;
    }

    /// <summary>재조회 응답 시점의 최신 로컬 원문으로 동기화를 재개하고 선택이 필요한 진행만 로비로 넘긴다.</summary>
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
            SaveDiagnostics.Warn("클라우드 재비교 중단 · 복구본 또는 읽을 수 없는 저장본");
            _cloud.RequireLobbyChoice();
            return;
        }

        string localHash = SaveDataComparison.GetContentHash(data);
        string remoteHash = SaveDataComparison.GetContentHash(remote);

        // 진행 중인 게임에 다른 저장을 적용하면 다음 자동 저장이 그 진행을 다시 덮어쓴다.
        if (!CanKeepLocal(data, localHash, remote, remoteHash, out bool same))
        {
            SaveDiagnostics.Log("클라우드 재비교 중단 · 클라우드 진행이 앞서거나 이력 확인 필요");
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
