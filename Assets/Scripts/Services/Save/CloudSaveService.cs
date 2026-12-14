using System;

/// <summary>이벤트 기반으로 하나의 저장을 전송하고 최신 대기본만 유지한다.</summary>
public sealed class CloudSaveService
{
    private readonly ICloudSaveClient _client; // 비동기 GPGS 클라이언트다.
    private readonly Func<string> _getPlayerId; // 현재 인증 계정 공급자다.
    private string _playerId; // 선택한 저장 계정이다.
    private string _cloudSnapshot; // 쓰기 직전에 비교할 조회 또는 SDK 접수 원문이다.
    private string _pendingJson; // 다음에 보낼 최신 불변 저장본이다.
    private string _pendingKey; // 대기 저장본의 Revision과 내용 해시다.
    private bool _isWriting; // 실제 네이티브 작업이 끝나기 전까지 유지하는 잠금이다.
    private bool _canUpload; // 조회와 선택을 마친 계정의 쓰기 허용 여부다.
    private bool _saveFailed; // 실패 상태를 UI에 표시하며 자동 반복하지 않는다.
    private int _version; // 계정·로비 준비 흐름이 바뀌면 이전 콜백을 차단한다.

    public string StatusMessage { get; private set; } = "클라우드 저장 확인 전";
    public string BaseHistoryKey { get; set; }
    public bool IsCloudSaveEnabled => _canUpload && !_saveFailed && IsSameAccount();
    public bool IsWriting => _isWriting;

    public event Action<string> OnStatusChanged;

    /// <summary>계정 공급자와 비동기 클라이언트를 연결한다.</summary>
    public CloudSaveService(Func<string> getPlayerId, ICloudSaveClient client = null)
    {
        _getPlayerId = getPlayerId;
        _client = client ?? new GooglePlayCloudSaveClient();
    }

    /// <summary>이전 계정의 대기본을 해제하고 소유 계정을 고정한다.</summary>
    public void BindAccount(string playerId)
    {
        DisableUploads();
        _playerId = playerId;
        _cloudSnapshot = null;
        BaseHistoryKey = null;
        SetStatus(string.IsNullOrEmpty(playerId) ? "게스트 백업 사용 중" : "클라우드 저장 확인 전");
    }

    /// <summary>로비에서만 조회하고 실패와 성공한 빈 저장을 구분해 전달한다.</summary>
    public void RequestLoad(Action<bool, string> completed, Action<string, string, Action<bool>> chooseConflict)
    {
        DisableUploads();
        if (_isWriting)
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
            SetStatus(success ? "클라우드 조회 완료" : "클라우드 접근 실패 · 로컬 백업 사용");
            completed(success, json);
        }, chooseConflict, () => !finished && IsCurrentRequest(version));
    }

    /// <summary>선택이 끝난 동일 계정의 저장을 허용한다.</summary>
    public void EnableUploads()
    {
        _canUpload = IsSameAccount();
        _saveFailed = false;
        SetStatus(_canUpload ? "클라우드 저장 준비됨" : "로컬 백업 사용 중");
    }

    /// <summary>대기본과 이전 흐름을 무효화하고 네이티브 잠금은 보존한다.</summary>
    public void DisableUploads()
    {
        _version++;
        _canUpload = false;
        _pendingJson = null;
        _pendingKey = null;
    }

    /// <summary>클라우드를 확인하지 못한 계정은 로컬만 저장한다.</summary>
    public void UseBackupOnly()
    {
        DisableUploads();
        SetStatus("로컬 백업 사용 중 · 다음 로비에서 동기화");
    }

    /// <summary>기존 객체 호출부를 불변 JSON 요청으로 연결한다.</summary>
    public void RequestSave(SaveData data)
    {
        string hash = SaveDataComparison.GetContentHash(data);
        RequestSnapshot(SaveDataComparison.Serialize(data), SaveDataComparison.GetHistoryKey(data, hash));
    }

    /// <summary>최신 대기본으로 교체하고 작업이 없으면 바로 전송한다.</summary>
    public void RequestSnapshot(string json, string historyKey)
    {
        SaveDiagnostics.Count(SaveDiagnostics.Metric.CloudRequest);
        if (!_canUpload || !IsSameAccount())
        {
            return;
        }
        if (_pendingJson != null)
        {
            SaveDiagnostics.Count(SaveDiagnostics.Metric.Merged);
        }
        _pendingJson = json;
        _pendingKey = historyKey;
        _saveFailed = false;
        UploadNext();
    }

    /// <summary>앱 복귀 등 명시적인 기회에 남은 최신본을 한 번 다시 요청한다.</summary>
    public void RetryPending()
    {
        UploadNext();
    }

    /// <summary>동시 실행을 막고 성공 후 대기본을 즉시 처리하며 실패 시 반복을 멈춘다.</summary>
    private void UploadNext()
    {
        if (_isWriting || !_canUpload || _pendingJson == null || !IsSameAccount())
        {
            return;
        }
        string json = _pendingJson;
        string key = _pendingKey;
        _pendingJson = null;
        _pendingKey = null;
        if (json == _cloudSnapshot)
        {
            return;
        }
        int version = _version;
        bool finished = false;
        _isWriting = true;
        SaveDiagnostics.Count(SaveDiagnostics.Metric.CloudWrite);
        SetStatus("클라우드 저장 요청 중");
        _client.Write(_cloudSnapshot, json, (success, conflict) =>
        {
            if (finished)
            {
                return;
            }
            finished = true;
            _isWriting = false;
            if (!IsCurrentRequest(version))
            {
                return;
            }
            SaveDiagnostics.Count(success ? SaveDiagnostics.Metric.CloudSuccess : SaveDiagnostics.Metric.CloudFailure);
            _saveFailed = !success;
            if (success)
            {
                _cloudSnapshot = json;
                BaseHistoryKey = key;
                SetStatus("SDK 저장 접수 완료 · 서버 반영은 별도 동기화");
                UploadNext();
            }
            else
            {
                if (_pendingJson == null)
                {
                    _pendingJson = json;
                    _pendingKey = key;
                }
                if (conflict)
                {
                    _canUpload = false;
                }
                SetStatus(conflict ? "다른 저장 발견 · 로비에서 동기화 필요" : "저장 요청 실패 · 최신 로컬 보존");
            }
        }, () => !finished && IsCurrentRequest(version));
    }

    /// <summary>인증 계정과 선택한 저장 계정이 같은지 확인한다.</summary>
    private bool IsSameAccount()
    {
        return !string.IsNullOrEmpty(_playerId) && _getPlayerId() == _playerId;
    }

    /// <summary>과거 계정 또는 로비 흐름의 콜백을 무효화한다.</summary>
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
