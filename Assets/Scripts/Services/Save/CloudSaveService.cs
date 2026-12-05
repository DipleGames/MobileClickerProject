using System;
using UnityEngine;

/// <summary>
/// 선택한 계정의 클라우드 저장을 읽고 변경 확인 후 업로드한다.
/// </summary>
public sealed class CloudSaveService
{
    private const float _uploadTimeout = 30f; // 업로드 응답 제한 시간
    private readonly ICloudSaveClient _client; // 실제 Google API 호출을 수행하는 클라이언트
    private readonly Func<string> _getPlayerId; // SDK의 현재 인증 계정을 확인하는 함수
    private string _playerId; // 이번 게임에서 선택한 저장 소유 계정
    private string _cloudSnapshot; // 쓰기 전에 다시 비교할 클라우드 원문
    private string _pendingJson; // 다음 업로드에 사용할 최신 백업
    private string _writingJson; // 현재 업로드를 요청한 백업
    private bool _isWriting; // 업로드 진행 여부
    private bool _canUpload; // 클라우드 확인과 복원 선택 완료 여부
    private bool _retryRequired; // 다음 저장 또는 앱 복귀 시 재시도할지 여부
    private int _version; // 무효화한 요청의 콜백을 차단하는 번호
    private float _uploadStartedAt; // 업로드 시작 시각

    public string StatusMessage { get; private set; } = "클라우드 저장 확인 전";
    /// <summary>
    /// 현재 계정의 클라우드 저장이 활성화되어 있고 재시도 대기 중이 아닌지 반환한다.
    /// </summary>
    public bool IsCloudSaveEnabled => _canUpload && !_retryRequired && IsSameAccount();
    public event Action<string> OnStatusChanged;
    public event Action<string, string> OnSaved;

    /// <summary>
    /// 계정 식별자 공급자를 전달받아 다른 계정으로의 쓰기를 막는다.
    /// </summary>
    public CloudSaveService(Func<string> getPlayerId, ICloudSaveClient client = null)
    {
        _getPlayerId = getPlayerId;
        _client = client ?? new GooglePlayCloudSaveClient();
    }

    /// <summary>
    /// 이전 요청을 무효화하고 이번 게임에서 사용할 계정을 고정한다.
    /// </summary>
    public void BindAccount(string playerId)
    {
        DisableUploads();
        _playerId = playerId;
        _cloudSnapshot = null;
        SetStatus(string.IsNullOrEmpty(playerId) ? "게스트 백업 사용 중" : "클라우드 저장 확인 전");
    }

    /// <summary>
    /// 클라우드 저장을 읽으며 서버에서 발생한 충돌은 사용자에게 전달한다.
    /// </summary>
    public void RequestLoad(Action<bool, string> completed, Action<string, string, Action<bool>> chooseConflict)
    {
        DisableUploads();
        SetStatus("클라우드 저장 확인 중");
        int version = _version;
        _client.Read((success, json) =>
        {
            if (version != _version)
            {
                return;
            }
            if (!IsSameAccount())
            {
                completed(false, null);
                return;
            }
            if (success)
            {
                _cloudSnapshot = json;
            }
            else
            {
                SetStatus("클라우드 확인 실패 · 계정별 백업 사용 가능");
            }
            completed(success, json);
        }, chooseConflict, () => IsCurrentRequest(version));
    }

    /// <summary>
    /// 확인한 클라우드와 선택한 진행을 같은 계정으로 저장하도록 허용한다.
    /// </summary>
    public void EnableUploads()
    {
        _canUpload = IsSameAccount();
        SetStatus(_canUpload ? "클라우드 저장 준비됨" : "계정 확인 필요 · 백업만 저장");
    }

    /// <summary>
    /// 진행 중인 콜백과 대기 요청을 무효화한다. 디스크 백업은 유지한다.
    /// </summary>
    public void DisableUploads()
    {
        _version++;
        _canUpload = false;
        _isWriting = false;
        _retryRequired = false;
        _pendingJson = null;
        _writingJson = null;
    }

    /// <summary>
    /// 안전하게 클라우드를 확인하기 전에는 계정별 백업만 사용하도록 표시한다.
    /// </summary>
    public void UseBackupOnly()
    {
        DisableUploads();
        SetStatus("백업만 저장 중 · 다음 로비에서 클라우드 확인 필요");
    }

    /// <summary>
    /// 최신 로컬 백업을 대기열에 넣고 확인된 계정에만 업로드한다.
    /// </summary>
    public void RequestSave(SaveData saveData)
    {
        if (!_canUpload)
        {
            return;
        }
        if (!IsSameAccount())
        {
            StopForAccountChange();
            return;
        }
        _pendingJson = JsonUtility.ToJson(saveData, true);
        _retryRequired = false;
        UploadNext();
    }

    /// <summary>
    /// 앱이 돌아오면 메모리에 남은 업로드를 서버 재확인 후 다시 시도한다.
    /// </summary>
    public void RetryPending()
    {
        _retryRequired = false;
        UploadNext();
    }

    /// <summary>
    /// 계정 변경과 업로드 시간 초과를 확인한다. 주기 저장은 수행하지 않는다.
    /// </summary>
    public void Tick()
    {
        if (_canUpload && !IsSameAccount())
        {
            StopForAccountChange();
        }
        if (_isWriting && Time.realtimeSinceStartup - _uploadStartedAt >= _uploadTimeout)
        {
            _version++;
            _isWriting = false;
            _pendingJson ??= _writingJson;
            _writingJson = null;
            _retryRequired = true;
            SetStatus("클라우드 저장 시간 초과 · 백업 보존, 재시도 대기");
        }
    }

    /// <summary>
    /// 서버 원문이 바뀌지 않았을 때만 대기 중인 최신 데이터를 기록한다.
    /// </summary>
    private void UploadNext()
    {
        if (_isWriting || _retryRequired || _pendingJson == null || !_canUpload)
        {
            return;
        }
        if (!IsSameAccount())
        {
            StopForAccountChange();
            return;
        }
        string json = _pendingJson;
        _pendingJson = null;
        if (json == _cloudSnapshot)
        {
            OnSaved?.Invoke(_playerId, json);
            return;
        }
        int version = _version;
        _isWriting = true;
        _writingJson = json;
        _uploadStartedAt = Time.realtimeSinceStartup;
        SetStatus("클라우드 저장 요청 중");
        _client.Write(_cloudSnapshot, json, (success, conflict) =>
        {
            if (!IsCurrentRequest(version))
            {
                return;
            }
            _isWriting = false;
            _writingJson = null;
            if (!success)
            {
                _pendingJson ??= json;
                _retryRequired = true;
                if (conflict)
                {
                    _canUpload = false;
                }
                SetStatus(conflict
                    ? "클라우드 변경 발견 · 다음 로비에서 확인 필요"
                    : "클라우드 저장 실패 · 백업 보존, 재시도 대기");
                return;
            }
            _cloudSnapshot = json;
            OnSaved?.Invoke(_playerId, json);
            SetStatus("저장 요청 완료 · Google 서버 동기화 대기 가능");
            UploadNext();
        }, () => IsCurrentRequest(version));
    }

    /// <summary>
    /// 인증 계정이 게임 시작 시 선택한 저장 계정과 같은지 확인한다.
    /// </summary>
    private bool IsSameAccount()
    {
        return !string.IsNullOrEmpty(_playerId) && _getPlayerId() == _playerId;
    }

    /// <summary>
    /// 이전 요청이거나 다른 계정으로 바뀐 응답을 무시한다.
    /// </summary>
    private bool IsCurrentRequest(int version)
    {
        return version == _version && IsSameAccount();
    }

    /// <summary>
    /// 다른 계정에 진행이 기록되지 않도록 즉시 업로드를 중단한다.
    /// </summary>
    private void StopForAccountChange()
    {
        DisableUploads();
        SetStatus("로그인 계정 변경 · 기존 계정 백업 보존, 로비에서 다시 시작 필요");
    }

    /// <summary>
    /// 화면과 로그에 같은 저장 처리 상태를 전달한다.
    /// </summary>
    private void SetStatus(string message)
    {
        StatusMessage = message;
        Debug.Log($"클라우드 저장: {message}");
        OnStatusChanged?.Invoke(message);
    }

}
