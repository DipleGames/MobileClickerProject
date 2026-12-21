using System;
using System.Collections;
using UnityEngine;

/// <summary>
/// 로비에서 계정별 저장본을 비교하고 자동 결정할 수 없는 진행만 선택받는다.
/// </summary>
public sealed class LobbyCloudSaveFlow
{
    private readonly LobbyView _view; // 저장 확인과 복원 선택 화면
    private readonly SaveManager _manager; // 계정 선택과 저장 서비스를 소유하는 매니저
    private readonly CloudSaveService _cloud; // 계정에 고정된 클라우드 저장 서비스
    private readonly Func<string> _getPlayerId; // 현재 인증 계정 확인 함수
    private readonly Func<bool> _isAuthenticationComplete; // 자동 인증 대기 완료 확인 함수
    private LocalSaveService _local; // 선택한 계정의 백업 서비스
    private string _playerId; // 준비를 시작할 때 확인한 로그인 계정
    private bool _active = true; // 요청이 아직 유효한지 여부
    private bool _accountChecked; // 인증 대기 이후 실제 계정 식별자를 확인했는지 여부
    private bool _newAccount; // 양쪽 저장이 비어 있어 실제 전투 시작 시 최초 저장을 만들 계정
    private bool _choosing; // 서버 충돌 선택 대기 여부
    private bool _readFinished; // 클라우드 응답 완료 여부
    private bool _readSuccess; // 클라우드 읽기 성공 여부
    private string _cloudJson; // 읽어 온 클라우드 원문
    private float _deadline; // 이전 업로드 대기와 클라우드 조회에 함께 적용하는 제한 시각이다.

    public bool IsReady { get; private set; }
    public bool HasAccountChanged => _accountChecked && !IsSameAccount();

    /// <summary>
    /// 로비 화면과 저장 조율 매니저를 연결한다.
    /// </summary>
    public LobbyCloudSaveFlow(LobbyView view, SaveManager manager, Func<string> getPlayerId, Func<bool> isAuthenticationComplete)
    {
        _view = view;
        _manager = manager;
        _cloud = manager.CloudSaveService;
        _getPlayerId = getPlayerId;
        _isAuthenticationComplete = isAuthenticationComplete;
    }

    /// <summary>인증 후 저장본을 준비하고 오프라인은 유효한 기기 백업만 허용한다. 게스트 확인은 시작 요청 후에 진행한다.</summary>
    public IEnumerator PrepareSaveDataRoutine(Func<bool> startRequested)
    {
        float authenticationDeadline = Time.realtimeSinceStartup + 10f;
        while (_active && !_isAuthenticationComplete() && Time.realtimeSinceStartup < authenticationDeadline)
        {
            yield return null;
        }
        if (!_active)
        {
            yield break;
        }

        _playerId = _getPlayerId();
        _accountChecked = true;
        _deadline = Time.realtimeSinceStartup + 30f;
        if (_playerId != _manager.PlayerId)
        {
            _cloud.DisableUploads();
        }
        // 연결이 끊겨 있으면 서버 대기를 생략하고 같은 계정의 백업으로 진행한다.
        bool connected = Application.internetReachability != NetworkReachability.NotReachable;
        while (_active && connected && !string.IsNullOrEmpty(_playerId) && _cloud.IsWriting && Time.realtimeSinceStartup < _deadline)
        {
            yield return null;
        }
        if (!_active || !IsSameAccount())
        {
            yield break;
        }

        _manager.SelectProfile(_playerId);
        _local = _manager.LocalSaveService;
        if (string.IsNullOrEmpty(_playerId))
        {
            if (startRequested())
            {
                yield return ContinueWithBackupRoutine("로그인 계정을 확인하지 못했습니다.\n계정별 백업은 보호됩니다. 게스트로 진행할까요?");
            }
            yield break;
        }

        if (connected && !_cloud.IsWriting && Time.realtimeSinceStartup < _deadline)
        {
            _cloud.RequestLoad(HandleCloudReadCompleted, HandleServerConflict);
            while (_active && !_readFinished && (_choosing || Time.realtimeSinceStartup < _deadline))
            {
                yield return null;
            }
        }
        if (!_active || !IsSameAccount())
        {
            yield break;
        }
        if (!_readFinished || !_readSuccess)
        {
            IsReady = TryLoadBackup(out SaveData backup) && backup != null;
            _cloud.DeferSync(backup);
            if (!IsReady && startRequested())
            {
                _view.ShowFeedbackMessage("클라우드에 접근할 수 없고 유효한 로컬 저장도 없습니다. 다시 시도해주세요.");
            }
            yield break;
        }

        SaveData cloud = null;
        if (_cloudJson != null && !SaveDataComparison.TryRead(_cloudJson, out cloud))
        {
            yield return ContinueWithBackupRoutine("클라우드 저장 형식을 읽지 못했습니다.\n클라우드를 보존하고 이 계정의 백업으로 진행할까요?");
            yield break;
        }
        if (!TryLoadBackup(out SaveData local))
        {
            _view.ShowFeedbackMessage("백업을 안전하게 보존하지 못했습니다. 저장 공간을 확인한 뒤 다시 시도해주세요.");
            yield break;
        }

        yield return SelectSaveRoutine(local, cloud);
    }

    /// <summary>입장 직전에 계정을 확인하고 빈 계정은 여기서만 생성해 로비 대기 시간을 보상에서 제외한다.</summary>
    public bool TryStartGame()
    {
        if (!_active || !IsReady || !IsSameAccount() || _cloud.RequiresLobby)
        {
            return false;
        }
        if (!_newAccount || _local.HasSaveData())
        {
            return true;
        }

        var data = new SaveData { currentStage = 1, lastSaveTime = DateTime.UtcNow.ToString("O") };
        if (!TryPrepareBackup(data, null, false, false, out string json))
        {
            return false;
        }

        _newAccount = false;
        _cloud.RequestSnapshot(json, data, SaveDataComparison.GetContentHash(data));
        return true;
    }

    /// <summary>같은 이력은 자동으로 이어 가고, 독립된 진행이나 이전 공용 백업만 사용자에게 확인한다.</summary>
    private IEnumerator SelectSaveRoutine(SaveData local, SaveData cloud)
    {
        string localHash = SaveDataComparison.GetContentHash(local);
        string cloudHash = SaveDataComparison.GetContentHash(cloud);
        int choice = SaveDataComparison.ChooseSave(local, localHash, cloud, cloudHash);
        SaveData selected = choice < 0 ? local : cloud;
        bool restoreBackup = choice < 0;
        bool needsChoice = choice == 0;
        if (needsChoice)
        {
            SaveDataComparison.LogDifferences(local, cloud);
            bool? useCloud = null;
            _view.ShowSaveChoice("이 계정의 로컬 백업과 클라우드가 다릅니다. 안전한 자동 선택 근거가 부족합니다.\n기본 진행은 클라우드입니다. 백업 복원은 현재 계정의 클라우드를 교체합니다.\n\n[클라우드]\n" +
                Describe(cloud) + "\n\n[이 계정 백업]\n" + Describe(local),
                "클라우드 사용", "이 계정에 백업 복원", first => useCloud = first);
            while (_active && !useCloud.HasValue)
            {
                yield return null;
            }
            if (!_active)
            {
                yield break;
            }
            restoreBackup = !useCloud.Value;
            if (restoreBackup)
            {
                selected = local;
            }
        }
        else if (cloud == null && local == null && CanRestoreLegacy())
        {
            bool? startNew = null;
            _view.ShowSaveChoice("클라우드 저장이 없는 계정입니다.\n이 기기에 계정이 연결되지 않은 기존 백업이 있습니다.\n복원하면 현재 계정 한 곳에만 연결됩니다.",
                "새 게임 선택", "기존 백업을 이 계정에 연결", first => startNew = first);
            while (_active && !startNew.HasValue)
            {
                yield return null;
            }
            if (!_active)
            {
                yield break;
            }
            if (!startNew.Value)
            {
                if (!TryClaimLegacy(out selected))
                {
                    yield break;
                }
                restoreBackup = true;
            }
        }

        if (!IsSameAccount())
        {
            _cloud.UseBackupOnly();
            _view.ShowFeedbackMessage("로그인 계정이 변경되었습니다. 게임 시작을 다시 눌러주세요.");
            yield break;
        }
        if (selected == null)
        {
            _newAccount = true;
            _cloud.EnableUploads(null, null);
            IsReady = true;
            yield break;
        }

        bool keepLocal = ReferenceEquals(selected, local) ||
            (local != null && localHash == cloudHash && SaveDataComparison.HaveSameMetadata(selected, local));
        bool replaceCloud = restoreBackup || cloud?.wasMigrated == true;
        if (!TryPrepareBackup(selected, local, replaceCloud, keepLocal, out string selectedJson))
        {
            yield break;
        }
        _cloud.EnableUploads(cloud, cloudHash);
        if (replaceCloud)
        {
            string selectedHash = ReferenceEquals(selected, local) ? localHash :
                ReferenceEquals(selected, cloud) ? cloudHash : SaveDataComparison.GetContentHash(selected);
            _cloud.RequestSnapshot(selectedJson, selected, selectedHash);
        }
        IsReady = _active && IsSameAccount();
        if (IsReady && (!keepLocal || _local.WasRecovered))
        {
            _view.SetHighestStage(selected.GetHighestReachedStage());
        }
    }

    /// <summary>
    /// 클라우드 원문을 변경하지 않고 게임 스레드의 준비 흐름에 전달한다.
    /// </summary>
    private void HandleCloudReadCompleted(bool success, string json)
    {
        if (_active && !IsReady)
        {
            _readSuccess = success;
            _cloudJson = json;
            _readFinished = true;
        }
    }

    /// <summary>
    /// 계정 변경 중인 백업 연결과 게임 시작을 막는다.
    /// </summary>
    private bool IsSameAccount()
    {
        return _getPlayerId() == _playerId;
    }

    /// <summary>
    /// 현재 계정 백업이 존재하면 검사하고 잘못된 데이터를 사용하지 않는다.
    /// </summary>
    private bool TryLoadBackup(out SaveData data)
    {
        return _local.TryLoad(out data);
    }

    /// <summary>
    /// 소유자가 없는 기존 공용 저장의 복원 가능 여부만 확인한다.
    /// </summary>
    private bool CanRestoreLegacy()
    {
        try
        {
            return _manager.Profiles.CanRestoreLegacy(_playerId);
        }
        catch (Exception exception)
        {
            SaveDiagnostics.Warn($"기존 백업 연결 확인 실패: {exception.Message}");
            return false;
        }
    }

    /// <summary>
    /// 선택 시점에도 계정을 확인하고 기존 백업을 한 계정에만 연결한다.
    /// </summary>
    private bool TryClaimLegacy(out SaveData data)
    {
        data = null;
        try
        {
            if (IsSameAccount())
            {
                data = _manager.Profiles.ClaimLegacy(_playerId);
                return true;
            }
        }
        catch (Exception exception)
        {
            SaveDiagnostics.Warn($"기존 백업 복원 실패: {exception.Message}");
        }
        _view.ShowFeedbackMessage("기존 백업을 연결하지 못했습니다. 다시 시도해주세요.");
        return false;
    }

    /// <summary>
    /// 교체 대상만 보관하고, 로컬 저장을 그대로 보낼 수 있으면 이미 검증한 원문을 사용한다.
    /// </summary>
    private bool TryPrepareBackup(SaveData selected, SaveData local, bool replaceCloud, bool keepLocal, out string selectedJson)
    {
        selectedJson = null;
        try
        {
            bool replaceLocal = !keepLocal || local?.wasMigrated == true;
            if (!replaceLocal && !replaceCloud)
            {
                return true;
            }

            selectedJson = replaceLocal ? SaveDataMigration.SerializeForReplacement(selected) : _local.LastJson;
            if (replaceLocal && local != null)
            {
                _local.Archive();
            }
            if (replaceCloud)
            {
                _local.ArchiveCloudSnapshot(_cloudJson);
            }
            if (replaceLocal)
            {
                _local.SaveJson(selectedJson);
            }
            return true;
        }
        catch (Exception exception)
        {
            _cloud.UseBackupOnly();
            SaveDiagnostics.Warn($"계정 백업 준비 실패: {exception.Message}");
            _view.ShowFeedbackMessage("진행을 안전하게 백업하지 못했습니다. 저장 공간을 확인해주세요.");
            return false;
        }
    }

    /// <summary>
    /// 서버에 충돌한 두 클라우드 저장 중 사용할 진행을 선택받는다.
    /// </summary>
    private void HandleServerConflict(string original, string other, Action<bool> resolved)
    {
        if (!_active)
        {
            return;
        }
        if (!SaveDataComparison.TryRead(original, out SaveData originalData) ||
            !SaveDataComparison.TryRead(other, out SaveData otherData))
        {
            HandleCloudReadCompleted(false, null);
            return;
        }
        string originalHash = SaveDataComparison.GetContentHash(originalData);
        string otherHash = SaveDataComparison.GetContentHash(otherData);
        int choice = SaveDataComparison.ChooseSave(originalData, originalHash, otherData, otherHash);
        // 구형 원문이 포함된 자동 선택도 양쪽 백업을 먼저 완료한다.
        try
        {
            if (choice == 0 || originalData.wasMigrated || otherData.wasMigrated)
            {
                _local.ArchiveCloudSnapshot(original);
                _local.ArchiveCloudSnapshot(other);
            }
        }
        catch (Exception exception)
        {
            SaveDiagnostics.Warn($"충돌 원문 보존 실패: {exception.Message}");
            HandleCloudReadCompleted(false, null);
            return;
        }
        if (choice != 0)
        {
            resolved(choice < 0);
            return;
        }
        SaveDataComparison.LogDifferences(originalData, otherData);
        _choosing = true;
        _view.ShowSaveChoice("두 기기의 클라우드 저장이 충돌했습니다.\n사용할 클라우드 진행을 선택하세요.\n\n[저장 A]\n" +
            Describe(originalData) + "\n\n[저장 B]\n" + Describe(otherData),
            "저장 A 사용", "저장 B 사용", first =>
            {
                if (_active && IsSameAccount())
                {
                    _choosing = false;
                    _deadline = Time.realtimeSinceStartup + 30f;
                    resolved(first);
                }
            });
    }

    /// <summary>
    /// 기기 저장만 사용하도록 확인받고 계정 백업이 없으면 손상된 클라우드를 보존한다.
    /// </summary>
    private IEnumerator ContinueWithBackupRoutine(string message)
    {
        _cloud.UseBackupOnly();
        bool? start = null;
        _view.ShowSaveChoice(message, "기기 저장 사용", "취소", first => start = first);
        while (_active && !start.HasValue)
        {
            yield return null;
        }
        if (!_active || start != true || !IsSameAccount())
        {
            yield break;
        }

        IsReady = TryLoadBackup(out SaveData backup) && (backup != null || string.IsNullOrEmpty(_playerId));
        if (!IsReady)
        {
            _view.ShowFeedbackMessage("사용할 수 있는 기기 백업이 없습니다.");
        }
    }

    /// <summary>
    /// 비어 있는 클라우드와 유효한 진행을 선택 화면용으로 설명한다.
    /// </summary>
    private static string Describe(SaveData data)
    {
        return data == null ? "저장된 진행 없음" : SaveDataComparison.Describe(data);
    }

    /// <summary>
    /// 로비 이탈 후의 요청과 아직 끝나지 않은 선택 창을 닫는다.
    /// </summary>
    public void Cancel()
    {
        _active = false;
        _view.HideSaveChoice();
        if (!IsReady)
        {
            _cloud.DisableUploads();
        }
    }
}
