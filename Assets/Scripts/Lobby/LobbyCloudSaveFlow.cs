using System;
using System.Collections;
using UnityEngine;

/// <summary>
/// 현재 계정의 클라우드를 우선 복원하고 미반영 백업은 명시적으로 선택받는다.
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
    private bool _completed; // 게임 시작으로 전달을 마쳤는지 여부
    private bool _choosing; // 서버 충돌 선택 대기 여부
    private bool _readFinished; // 클라우드 응답 완료 여부
    private bool _readSuccess; // 클라우드 읽기 성공 여부
    private string _cloudJson; // 읽어 온 클라우드 원문
    private float _deadline; // 클라우드 읽기 응답 제한 시각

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

    /// <summary>
    /// 인증 계정의 클라우드를 확인한 뒤 해당 계정으로만 게임을 시작한다.
    /// </summary>
    public IEnumerator PrepareSaveDataRoutine(Action ready)
    {
        _cloud.DisableUploads();
        float authenticationDeadline = Time.realtimeSinceStartup + 10f;
        _view.ShowFeedbackMessage("클라우드 저장을 확인하고 있습니다.");
        while (_active && !_isAuthenticationComplete() && Time.realtimeSinceStartup < authenticationDeadline)
        {
            yield return null;
        }
        if (!_active)
        {
            yield break;
        }
        _playerId = _getPlayerId();
        _manager.SelectProfile(_playerId);
        _local = _manager.LocalSaveService;
        if (string.IsNullOrEmpty(_playerId))
        {
            yield return ContinueWithBackupRoutine("로그인 계정을 확인하지 못했습니다.\n계정별 백업은 보호됩니다. 게스트로 진행할까요?", ready);
            yield break;
        }

        while (_active)
        {
            _readFinished = false;
            _readSuccess = false;
            _deadline = Time.realtimeSinceStartup + 30f;
            _cloud.RequestLoad(HandleCloudReadCompleted, HandleServerConflict);
            while (_active && !_readFinished && (_choosing || Time.realtimeSinceStartup < _deadline))
            {
                yield return null;
            }
            if (!_active)
            {
                yield break;
            }
            if (!IsSameAccount())
            {
                _cloud.UseBackupOnly();
                _view.ShowFeedbackMessage("로그인 계정이 변경되었습니다. 게임 시작을 다시 눌러주세요.");
                yield break;
            }
            if (!_readFinished || !_readSuccess)
            {
                bool? retry = null;
                _cloud.UseBackupOnly();
                _view.ShowSaveChoice("클라우드를 확인하지 못했습니다.\n백업으로 진행한 내용은 자동으로 클라우드를 덮어쓰지 않습니다.",
                    "다시 시도", "이 계정 백업으로 진행", first => retry = first);
                while (_active && !retry.HasValue)
                {
                    yield return null;
                }
                if (!_active)
                {
                    yield break;
                }
                if (retry.Value)
                {
                    continue;
                }
                yield return ContinueWithBackupRoutine("현재 계정의 백업으로 임시 플레이합니다.\n백업이 없으면 새 진행으로 시작합니다.", ready);
                yield break;
            }

            SaveData cloud = null;
            if (_cloudJson != null && !SaveDataComparison.TryRead(_cloudJson, out cloud))
            {
                yield return ContinueWithBackupRoutine("클라우드 저장 형식을 읽지 못했습니다.\n클라우드를 보존하고 이 계정의 백업으로 진행할까요?", ready);
                yield break;
            }
            if (!TryLoadBackup(out SaveData local))
            {
                _view.ShowFeedbackMessage("백업을 안전하게 보존하지 못했습니다. 저장 공간을 확인한 뒤 다시 시도해주세요.");
                yield break;
            }
            string localHash = SaveDataComparison.GetContentHash(local);
            string cloudHash = SaveDataComparison.GetContentHash(cloud);
            bool hasCheckpoint = _local.TryGetCheckpoint(out string checkpointHash, out bool pendingUpload);
            bool localChanged = !hasCheckpoint || localHash != checkpointHash;
            bool cloudChanged = !hasCheckpoint || cloudHash != checkpointHash;
            SaveData selected = cloud;
            bool restoreBackup = false;
            bool needsChoice = false;
            string reason = "동일 진행 또는 로컬 없음";
            if (local != null && localHash != cloudHash)
            {
                if (hasCheckpoint && localChanged && !cloudChanged && !_local.WasRecovered &&
                    SaveDataComparison.CanAdvance(local, cloud))
                {
                    selected = local;
                    restoreBackup = true;
                    reason = "로컬만 변경 · 복구 이력과 진행 후퇴 없음";
                }
                else if (hasCheckpoint && !localChanged && cloudChanged && !pendingUpload &&
                    !_local.WasRecovered && SaveDataComparison.CanAdvance(cloud, local))
                {
                    reason = "클라우드만 변경 · 미확인 업로드와 진행 후퇴 없음";
                }
                else
                {
                    needsChoice = true;
                    reason = "양쪽 변경, 기준 미상, 미확인 업로드 또는 복구·후퇴 의심";
                }
            }
            else if (local != null && cloud != null &&
                DateTimeOffset.Parse(local.lastSaveTime) > DateTimeOffset.Parse(cloud.lastSaveTime))
            {
                // 진행은 같아도 마지막 플레이 시각은 잃지 않는다.
                selected = local;
                restoreBackup = true;
            }
            SaveDiagnostics.Log($"저장 판단: Local={localHash}, Cloud={cloudHash}, Checkpoint={checkpointHash}, " +
                $"localChanged={localChanged}, cloudChanged={cloudChanged}, pending={pendingUpload}, 이유={reason}");
            if (needsChoice)
            {
                SaveDataComparison.LogDifferences(local, cloud);
                bool? useCloud = null;
                _view.ShowSaveChoice("이 계정의 로컬 백업과 클라우드가 다릅니다. 안전한 자동 선택 근거가 부족합니다.\n기본 진행은 클라우드입니다. 백업 복원은 현재 계정의 클라우드를 교체합니다.\n\n[클라우드]\n" +
                    Describe(cloud) + "\n\n[이 계정 백업]\n" + Describe(local),
                    "클라우드로 시작", "이 계정에 백업 복원", first => useCloud = first);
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
                    "새 게임 시작", "기존 백업을 이 계정에 연결", first => startNew = first);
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
            if (!TryPrepareBackup(selected, cloudHash, localHash, restoreBackup, out string selectedJson, out string selectedHash))
            {
                yield break;
            }
            _cloud.EnableUploads();
            if (restoreBackup)
            {
                _cloud.RequestSnapshot(selectedJson, selectedHash, true);
            }
            CompletePreparation(ready);
            yield break;
        }
    }

    /// <summary>
    /// 클라우드 원문을 변경하지 않고 게임 스레드의 준비 흐름에 전달한다.
    /// </summary>
    private void HandleCloudReadCompleted(bool success, string json)
    {
        if (_active)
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
        data = null;
        try
        {
            return _local.TryLoad(out data);
        }
        catch (Exception exception)
        {
            SaveDiagnostics.Warn($"계정 백업 확인 실패: {exception.Message}");
            return false;
        }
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
    /// 이전 백업을 보존하고 선택한 진행과 클라우드 비교 기준을 기록한다.
    /// </summary>
    private bool TryPrepareBackup(SaveData selected, string cloudHash, string previousHash, bool restoreBackup, out string selectedJson, out string selectedHash)
    {
        selectedJson = null;
        selectedHash = null;
        try
        {
            SaveData initial = selected ?? new SaveData { lastSaveTime = DateTime.UtcNow.ToString("O") };
            selectedHash = selected == null || (restoreBackup && string.IsNullOrEmpty(previousHash)) ? SaveDataComparison.GetContentHash(initial) :
                (restoreBackup ? previousHash : cloudHash);
            if (!string.IsNullOrEmpty(previousHash) && previousHash != selectedHash)
            {
                _local.Archive();
            }
            if (restoreBackup && selectedHash != cloudHash)
            {
                _local.ArchiveCloudSnapshot(_cloudJson);
            }
            selectedJson = SaveDataComparison.Serialize(initial);
            _local.SaveJson(selectedJson);
            _local.RecordCloudSnapshot(cloudHash);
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
        if (SaveDataComparison.AreEqual(originalData, otherData))
        {
            SaveDiagnostics.Log("SDK 충돌 자동 해결: 실제 진행 동일, 더 최근 플레이 시각 선택");
            resolved(DateTimeOffset.Parse(originalData.lastSaveTime) >= DateTimeOffset.Parse(otherData.lastSaveTime));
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
    /// 계정별 백업 또는 게스트 진행으로 시작하되 클라우드 업로드는 허용하지 않는다.
    /// </summary>
    private IEnumerator ContinueWithBackupRoutine(string message, Action ready)
    {
        _cloud.UseBackupOnly();
        bool? start = null;
        _view.ShowSaveChoice(message, "백업으로 게임 시작", "로비로 돌아가기", first => start = first);
        while (_active && !start.HasValue)
        {
            yield return null;
        }
        if (_active && start == true && IsSameAccount() && TryLoadBackup(out _))
        {
            CompletePreparation(ready);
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
        if (!_completed)
        {
            _cloud.DisableUploads();
        }
    }

    /// <summary>
    /// 확인한 진행으로 게임을 시작하고 저장 계정 선택을 유지한다.
    /// </summary>
    private void CompletePreparation(Action ready)
    {
        _completed = true;
        ready();
    }
}
