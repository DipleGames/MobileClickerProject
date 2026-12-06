using System;
using UnityEngine;

/// <summary>계정별 최신 스냅샷과 제한된 클라우드 저장을 관리한다.</summary>
public sealed class CloudSaveService
{
    private const float _uploadTimeout = 30f; // 네이티브 쓰기 시간 제한이다.
    private const float _minimumInterval = 5f; // 연속 클라우드 요청의 최소 간격이다.
    private const int _maximumAttempts = 3; // 연속 실패 시 자동 시도 상한이다.
    private readonly ICloudSaveClient _client; // 실제 클라우드 읽기와 쓰기 구현이다.
    private readonly Func<string> _getPlayerId; // 현재 인증 계정 공급자다.
    private string _playerId; // 선택한 저장 소유 계정이다.
    private string _cloudSnapshot; // 조건부 쓰기에서 비교할 원문이다.
    private string _pendingJson; // 전송할 최신 불변 JSON이다.
    private string _pendingHash; // 최신 대기 스냅샷의 해시다.
    private bool _isWriting; // 네이티브 쓰기 완료 전 잠금이다.
    private bool _canUpload; // 조회와 선택을 완료한 업로드 허용 상태다.
    private bool _timedOut; // 재조회가 필요한 결과 미확정 상태다.
    private int _version; // 계정과 준비 흐름의 유효성 번호다.
    private int _requestId; // 중복 콜백 차단용 메모리 내 요청 번호다.
    private int _failures; // 연속 실패 횟수다.
    private float _uploadStartedAt; // 네이티브 쓰기 시작 시각이다.
    private float _nextUploadAt; // 다음 전송 허용 시각이다.

    public string StatusMessage { get; private set; } = "클라우드 저장 확인 전";
    public bool IsCloudSaveEnabled => _canUpload && !_timedOut && _failures == 0 && IsSameAccount();
    public event Action<string> OnStatusChanged;
    public event Action<string, string> OnSaved;
    public Func<string, string, bool> PrepareUpload { get; set; }

    /// <summary>계정별 최신 스냅샷과 제한된 클라우드 저장을 관리한다.</summary>
    public CloudSaveService(Func<string> getPlayerId, ICloudSaveClient client = null)
    {
        _getPlayerId = getPlayerId;
        _client = client ?? new GooglePlayCloudSaveClient();
    }

    /// <summary>계정 변경 시 대기 작업과 비교 기준을 해제한다.</summary>
    public void BindAccount(string playerId)
    {
        DisableUploads();
        _playerId = playerId;
        _cloudSnapshot = null;
        SetStatus(string.IsNullOrEmpty(playerId) ? "게스트 백업 사용 중" : "클라우드 저장 확인 전");
    }

    /// <summary>네이티브 쓰기와 겹치지 않게 저장을 조회한다.</summary>
    public void RequestLoad(Action<bool, string> completed, Action<string, string, Action<bool>> chooseConflict)
    {
        DisableUploads();
        if (_isWriting)
        {
            SetStatus("이전 저장 결과 확인 중 · 잠시 후 다시 시도 필요");
            completed(false, null);
            return;
        }
        SetStatus("클라우드 저장 확인 중");
        int version = _version;
        bool finished = false;
        _client.Read((success, json) =>
        {
            if (finished || version != _version)
            {
                return;
            }
            finished = true;
            if (!IsSameAccount())
            {
                completed(false, null);
                return;
            }
            if (success)
            {
                _cloudSnapshot = json;
                _timedOut = false;
                _failures = 0;
                _nextUploadAt = 0;
            }
            else
            {
                SetStatus("클라우드 확인 실패 · 계정별 백업 사용 가능");
            }
            completed(success, json);
        }, chooseConflict, () => !finished && IsCurrentRequest(version));
    }

    /// <summary>선택을 완료한 동일 계정의 쓰기를 허용한다.</summary>
    public void EnableUploads()
    {
        _canUpload = IsSameAccount() && !_timedOut;
        SetStatus(_canUpload ? "클라우드 저장 준비됨" : "계정 확인 필요 · 백업만 저장");
    }

    /// <summary>대기 작업을 무효화하고 네이티브 요청 잠금은 보존한다.</summary>
    public void DisableUploads()
    {
        _version++;
        _canUpload = false;
        _pendingJson = null;
        _pendingHash = null;
    }

    /// <summary>재확인 전까지 백업만 저장한다.</summary>
    public void UseBackupOnly()
    {
        DisableUploads();
        SetStatus("백업만 저장 중 · 다음 로비에서 클라우드 확인 필요");
    }

    /// <summary>저장 객체를 불변 스냅샷으로 변환한다.</summary>
    public void RequestSave(SaveData data)
    {
        RequestSnapshot(SaveDataComparison.Serialize(data), SaveDataComparison.GetContentHash(data));
    }

    /// <summary>최신 JSON과 해시 하나만 보관한다.</summary>
    public void RequestSnapshot(string json, string contentHash, bool flush = false)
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
        _pendingHash = contentHash;
        UploadNext(flush);
    }

    /// <summary>복귀 시에도 실패 간격과 상한을 지킨다.</summary>
    public void RetryPending()
    {
        UploadNext(false);
    }

    /// <summary>직렬화 없이 숫자 상태와 예약 전송만 확인한다.</summary>
    public void Tick()
    {
        if (_canUpload && !IsSameAccount())
        {
            DisableUploads();
            SetStatus("로그인 계정 변경 · 기존 계정 백업 보존");
        }
        if (_isWriting && !_timedOut && Time.realtimeSinceStartup - _uploadStartedAt >= _uploadTimeout)
        {
            _timedOut = true;
            _canUpload = false;
            SaveDiagnostics.Count(SaveDiagnostics.Metric.Timeout);
            SetStatus("클라우드 저장 시간 초과 · 결과 미확정, 로비 재확인 필요");
        }
        UploadNext(false);
    }

    /// <summary>간격과 네이티브 잠금을 지켜 조건부 쓰기를 시작한다.</summary>
    private void UploadNext(bool flush)
    {
        if (_isWriting || _timedOut || !_canUpload || _pendingJson == null || _failures >= _maximumAttempts ||
            ((!flush || _failures > 0) && Time.realtimeSinceStartup < _nextUploadAt))
        {
            return;
        }
        if (!IsSameAccount())
        {
            DisableUploads();
            return;
        }
        string json = _pendingJson;
        string hash = _pendingHash;
        if (json == _cloudSnapshot)
        {
            _pendingJson = null;
            _pendingHash = null;
            SaveDiagnostics.Count(SaveDiagnostics.Metric.Merged);
            return;
        }
        if (PrepareUpload == null || !PrepareUpload(_playerId, hash))
        {
            _canUpload = false;
            SetStatus("저장 요청 보호 실패 · 백업만 저장, 로비 재확인 필요");
            return;
        }
        _pendingJson = null;
        _pendingHash = null;
        int version = _version;
        int requestId = ++_requestId;
        bool finished = false;
        _isWriting = true;
        _uploadStartedAt = Time.realtimeSinceStartup;
        SaveDiagnostics.Count(SaveDiagnostics.Metric.CloudWrite);
        SetStatus("클라우드 저장 요청 중");
        _client.Write(_cloudSnapshot, json, (success, conflict) =>
        {
            if (finished || requestId != _requestId)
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
            if (success)
            {
                _cloudSnapshot = json;
                _failures = 0;
                _nextUploadAt = Time.realtimeSinceStartup + _minimumInterval;
                OnSaved?.Invoke(_playerId, json);
                SetStatus(_timedOut ? "저장 접수 확인 · 로비에서 다시 확인 필요" : "SDK 저장 접수 완료 · 서버 동기화 대기 가능");
                return;
            }
            if (_pendingJson == null)
            {
                _pendingJson = json;
                _pendingHash = hash;
            }
            _failures++;
            _nextUploadAt = Time.realtimeSinceStartup + (_failures == 1 ? 5f : 15f);
            if (conflict)
            {
                _canUpload = false;
            }
            SetStatus(conflict ? "클라우드 변경 발견 · 로비에서 확인 필요" :
                (_failures >= _maximumAttempts ? "클라우드 저장 실패 · 자동 재시도 중단, 백업 보존" : "클라우드 저장 실패 · 백업 보존, 재시도 대기"));
        }, () => !finished && requestId == _requestId && IsCurrentRequest(version));
    }

    /// <summary>인증 계정과 저장 계정의 일치를 확인한다.</summary>
    private bool IsSameAccount()
    {
        return !string.IsNullOrEmpty(_playerId) && _getPlayerId() == _playerId;
    }

    /// <summary>이전 계정이나 준비 흐름의 응답을 차단한다.</summary>
    private bool IsCurrentRequest(int version)
    {
        return version == _version && IsSameAccount();
    }

    /// <summary>중복 상태 갱신을 생략하고 개발용 로그만 출력한다.</summary>
    private void SetStatus(string message)
    {
        if (StatusMessage == message)
        {
            return;
        }
        StatusMessage = message;
        SaveDiagnostics.Log($"클라우드 저장: {message}");
        OnStatusChanged?.Invoke(message);
    }
}
