using System;

/// <summary>계정을 확인한 뒤 한 번에 한 건을 전송하고, 쓰는 동안 바뀐 최신본만 대기시킨다.</summary>
public sealed class CloudSaveService
{
    private readonly ICloudSaveClient _client; // 비동기 GPGS 클라이언트
    private readonly Func<string> _getPlayerId; // 현재 인증 계정 공급자
    private string _playerId; // 선택한 저장 계정
    private CloudSaveReceipt _receipt; // 앱을 재시작해도 유지할 마지막 확인 기록
    private string _cloudSnapshot; // 쓰기 직전에 다시 비교할 클라우드 원문
    private (string Json, string HistoryKey, string SavedAt) _pending; // 전송 중 갱신된 로컬 저장본
    private bool _canUpload; // 현재 계정의 조회와 선택이 끝났는지 여부
    private int _version; // 계정 전환과 조회 취소 이전의 콜백을 구분하는 번호

    public string StatusMessage { get; private set; } = "클라우드 저장 확인 전";
    public string BaseHistoryKey { get; private set; }
    internal string UploadHistoryKey { get; private set; }
    public bool IsCloudSaveEnabled => _canUpload && IsSameAccount();
    internal bool CanUpload => _canUpload;
    public bool IsWriting { get; private set; }
    public bool NeedsRefresh { get; private set; }
    public bool RequiresLobby { get; private set; }
    internal bool IsCheckingConflict { get; private set; } // 쓰기 불일치나 SDK 충돌을 최신 저장 이력으로 확인하는 중이다.
    internal bool BlocksProgressChanges => IsCheckingConflict || RequiresLobby; // 저장 선택 전에 되돌리기 어려운 변경을 막는다.
    internal string ProgressBlockMessage => RequiresLobby ? "로비에서 저장 상태를 확인하세요."
        : IsCheckingConflict ? "저장 상태를 확인하고 있습니다." : null; // 자동 확인과 로비 선택을 구분하는 안내다.

    public event Action<string> OnStatusChanged;

    /// <summary>계정 공급자와 비동기 클라이언트를 연결한다.</summary>
    public CloudSaveService(Func<string> getPlayerId, ICloudSaveClient client = null)
    {
        _getPlayerId = getPlayerId;
        _client = client ?? new GooglePlayCloudSaveClient();
    }

    /// <summary>이전 계정의 요청을 취소하고 오프라인 진행 중에도 보존할 이력 기준을 복원한다.</summary>
    public void BindAccount(string playerId, string savePath)
    {
        DisableUploads();
        FlushReceipt();
        _playerId = playerId;
        _cloudSnapshot = null;
        _receipt = string.IsNullOrEmpty(playerId) ? null : new CloudSaveReceipt(savePath);
        BaseHistoryKey = _receipt?.HistoryKey;
        UploadHistoryKey = null;
        SetStatus(_receipt == null ? "게스트 백업 사용 중" : "클라우드 저장 확인 전");
    }

    /// <summary>접수 기준만 별도로 기록하고 저장 원문과 진행 번호는 변경하지 않는다.</summary>
    public void FlushReceipt()
    {
        _receipt?.Flush();
    }

    /// <summary>같은 계정의 클라우드를 다시 읽는 동안 쓰기를 보류하고 미해결 충돌의 진행 제한을 유지한다.</summary>
    public void RequestLoad(Action<bool, string> completed, Action<string, string, Action<bool>> chooseConflict)
    {
        PauseUploads();
        if (IsWriting || !IsSameAccount())
        {
            completed(false, null);
            return;
        }

        int version = _version;
        bool finished = false;
        SetStatus("클라우드 저장 확인 중");
        _client.Read((success, json) =>
        {
            if (finished || version != _version)
            {
                return;
            }
            finished = true;
            success &= IsSameAccount();
            if (success)
            {
                _cloudSnapshot = json;
            }
            completed(success, json);
        }, (first, second, resolve) =>
        {
            if (!finished && IsCurrentRequest(version))
            {
                chooseConflict(first, second, resolve);
            }
        }, () => !finished && IsCurrentRequest(version));
    }

    /// <summary>같은 계정에서 비교를 마친 원문으로 쓰기 기준을 갱신하고 충돌 확인을 마친다.</summary>
    public void EnableUploads(SaveData remote, string remoteHash)
    {
        if (!IsSameAccount())
        {
            DisableUploads();
            return;
        }

        BaseHistoryKey = remote == null ? null : SaveDataComparison.GetHistoryKey(remote, remoteHash);
        if (remote != null)
        {
            _receipt.Record(BaseHistoryKey, remote.lastSaveTime);
        }
        UploadHistoryKey = null;
        IsCheckingConflict = false;
        RequiresLobby = false;
        _canUpload = true;
        SetStatus("클라우드 저장 확인 완료");
    }

    /// <summary>계정 전환이나 저장 선택 취소 시 이전 요청과 충돌 확인 상태를 함께 정리한다.</summary>
    public void DisableUploads()
    {
        PauseUploads();
        IsCheckingConflict = false;
        RequiresLobby = false;
    }

    /// <summary>이전 콜백과 대기본을 무효화한다. 진행 중인 쓰기의 잠금은 완료 콜백이 해제한다.</summary>
    private void PauseUploads()
    {
        _version++;
        _canUpload = false;
        _pending = default;
        NeedsRefresh = false;
    }

    /// <summary>게스트나 읽을 수 없는 클라우드는 자동 교체하지 않고 기기 저장만 사용한다.</summary>
    public void UseBackupOnly()
    {
        DisableUploads();
        SetStatus("로컬 백업 사용 중");
    }

    /// <summary>전송하지 못한 저장은 로컬에 유지하고 충돌 확인 도중 통신이 끊겨도 다음 비교를 예약한다.</summary>
    public void DeferSync(SaveData backup = null)
    {
        PauseUploads();
        FlushReceipt();
        NeedsRefresh = !string.IsNullOrEmpty(_playerId);
        bool pending = false;
        if (_receipt != null && backup != null)
        {
            string key = SaveDataComparison.GetHistoryKey(backup, SaveDataComparison.GetContentHash(backup));
            pending = !_receipt.Matches(key, backup.lastSaveTime);
            // 확인 기록을 남기기 전에 종료된 경우에도 오프라인 시작 시점의 이력을 유지한다.
            BaseHistoryKey ??= key;
        }
        SetStatus(IsCheckingConflict ? ProgressBlockMessage :
            pending ? "기기 저장 완료 · 업로드 대기 중" : "클라우드 재연결 대기 중");
    }

    /// <summary>재조회 중 SDK에서 두 저장본을 받으면 선택한 원문까지 다시 읽을 동안 진행 변경을 보류한다.</summary>
    internal void BeginConflictCheck()
    {
        IsCheckingConflict = true;
        SetStatus(ProgressBlockMessage);
    }

    /// <summary>자동으로 선택할 수 없는 진행은 로비에서 비교할 때까지 양쪽 저장본을 유지한다.</summary>
    public void RequireLobbyChoice()
    {
        DisableUploads();
        RequiresLobby = true;
        SetStatus("다른 저장 발견 · 로비에서 확인 필요");
    }

    /// <summary>기존 객체 호출부의 진행을 직렬화해 전송한다.</summary>
    public void RequestSave(SaveData data)
    {
        RequestSnapshot(SaveDataComparison.Serialize(data), data, SaveDataComparison.GetContentHash(data));
    }

    /// <summary>충돌 확인 중에는 안내를 유지하고, 업로드가 허용되면 최신 저장 원문과 이력을 전송한다.</summary>
    public void RequestSnapshot(string json, SaveData data, string hash)
    {
        SaveDiagnostics.Count(SaveDiagnostics.Metric.CloudRequest);
        if (!_canUpload)
        {
            if (NeedsRefresh && !IsCheckingConflict)
            {
                SetStatus("기기 저장 완료 · 업로드 대기 중");
            }
            return;
        }
        if (_pending.Json != null)
        {
            SaveDiagnostics.Count(SaveDiagnostics.Metric.Merged);
        }
        _pending = (json, SaveDataComparison.GetHistoryKey(data, hash), data.lastSaveTime);
        UploadNext();
    }

    /// <summary>접수된 저장본만 기록하고 쓰기 충돌은 다음 조회에서 최신 로컬과 비교하도록 예약한다.</summary>
    private void UploadNext()
    {
        if (IsWriting || !_canUpload || _pending.Json == null)
        {
            return;
        }
        if (!IsSameAccount())
        {
            DeferSync();
            return;
        }

        var upload = _pending;
        _pending = default;
        if (upload.Json == _cloudSnapshot)
        {
            return;
        }

        int version = _version;
        bool finished = false;
        UploadHistoryKey = upload.HistoryKey;
        IsWriting = true;
        SaveDiagnostics.Count(SaveDiagnostics.Metric.CloudWrite);
        SetStatus("클라우드 저장 요청 중");
        _client.Write(_cloudSnapshot, upload.Json, (success, conflict) =>
        {
            if (finished)
            {
                return;
            }
            finished = true;
            IsWriting = false;
            if (version != _version)
            {
                return;
            }

            SaveDiagnostics.Count(success ? SaveDiagnostics.Metric.CloudSuccess : SaveDiagnostics.Metric.CloudFailure);
            if (!IsSameAccount() || !success)
            {
                IsCheckingConflict = conflict;
                DeferSync();
                return;
            }

            _cloudSnapshot = upload.Json;
            BaseHistoryKey = upload.HistoryKey;
            UploadHistoryKey = null;
            _receipt.Record(upload.HistoryKey, upload.SavedAt);
            SetStatus("SDK 저장 접수 완료 · 서버 반영은 별도 동기화");
            UploadNext();
        }, () => !finished && IsCurrentRequest(version));
    }

    /// <summary>인증 계정과 선택한 저장 계정이 같은지 확인한다.</summary>
    internal bool IsSameAccount()
    {
        return !string.IsNullOrEmpty(_playerId) && _getPlayerId() == _playerId;
    }

    /// <summary>과거 계정 또는 조회 흐름의 콜백을 무효화한다.</summary>
    private bool IsCurrentRequest(int version)
    {
        return version == _version && IsSameAccount();
    }

    /// <summary>변경된 상태만 화면과 개발 로그에 전달한다.</summary>
    private void SetStatus(string message)
    {
        if (StatusMessage == message)
        {
            return;
        }
        StatusMessage = message;
        SaveDiagnostics.Log(message);
        OnStatusChanged?.Invoke(message);
    }
}
