using System;
using System.Collections;
using UnityEngine;

/// <summary>
/// 게임 시작 전에 클라우드와 로컬 저장을 비교하고 선택한 진행을 복원한다.
/// </summary>
public sealed class LobbyCloudSaveFlow
{
    private readonly LobbyView _view; // 저장 비교 화면
    private readonly CloudSaveService _cloud; // 저장 매니저가 소유한 클라우드 저장 서비스
    private readonly LocalSaveService _local; // 게임과 같은 파일을 사용하는 로컬 저장 서비스
    private bool _active = true; // 로비에서 아직 유효한 요청인지 여부
    private bool _completed; // 게임 시작으로 전달을 마쳤는지 여부
    private bool _choosing; // 사용자의 저장 선택 대기 여부
    private bool _readFinished; // 클라우드 읽기 완료 여부
    private bool _readSuccess; // 클라우드 읽기 성공 여부
    private string _cloudJson; // 읽어 온 클라우드 원문
    private float _deadline; // 현재 읽기 요청의 응답 제한 시각

    /// <summary>
    /// 로비 화면과 저장 매니저의 로컬 및 클라우드 서비스를 연결한다.
    /// </summary>
    public LobbyCloudSaveFlow(LobbyView view, LocalSaveService local, CloudSaveService cloud)
    {
        _view = view;
        _cloud = cloud;
        _local = local;
    }

    /// <summary>
    /// 저장 확인과 비교 선택이 끝날 때까지 게임 시작을 기다린다.
    /// </summary>
    public IEnumerator Prepare(Action ready)
    {
        _cloud.DisableUploads();
        GooglePlayManager manager = GooglePlayManager.Instance;
        float authenticationDeadline = Time.realtimeSinceStartup + 10f;
        _view.ShowFeedbackMessage("저장 데이터를 확인하고 있습니다.");
        while (_active && !manager.IsAuthenticationComplete && Time.realtimeSinceStartup < authenticationDeadline)
        {
            yield return null;
        }
        if (!_active)
        {
            yield break;
        }
        if (!manager.IsAuthenticated)
        {
            yield return ContinueOffline("Google Play Games에 연결되지 않았습니다.\n이번 플레이는 이 기기에 저장됩니다.", ready);
            yield break;
        }

        while (_active)
        {
            _readFinished = false;
            _readSuccess = false;
            _deadline = Time.realtimeSinceStartup + 30f;
            _cloud.Read(ReadCompleted, ChooseServerConflict);
            while (_active && !_readFinished && (_choosing || Time.realtimeSinceStartup < _deadline))
            {
                yield return null;
            }
            if (!_active)
            {
                yield break;
            }
            if (!_readFinished || !_readSuccess)
            {
                bool? retry = null;
                _cloud.DisableUploads();
                _view.ShowSaveChoice("클라우드 저장을 확인하지 못했습니다.\n로컬로 진행하면 이번 세션은 클라우드에 업로드하지 않습니다.",
                    "다시 시도", "로컬로 게임 시작", first => retry = first);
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
                Finish(ready);
                yield break;
            }

            if (!TryLoadLocal(out SaveData local))
            {
                _cloud.DisableUploads();
                yield return ContinueOffline("기기 저장 파일을 확인하지 못했습니다.\n클라우드 동기화를 중단합니다.", ready);
                yield break;
            }
            SaveData cloud = null;
            if (_cloudJson != null && !SaveDataComparison.TryRead(_cloudJson, out cloud))
            {
                _cloud.DisableUploads();
                yield return ContinueOffline("클라우드 저장 형식을 읽을 수 없습니다.\n클라우드를 유지하고 로컬로 진행합니다.", ready);
                yield break;
            }
            if (local != null && cloud != null && !SaveDataComparison.AreEqual(local, cloud))
            {
                bool? useLocal = null;
                _view.ShowSaveChoice("사용할 진행 상황을 선택하세요.\n선택한 진행으로 두 저장을 맞춥니다.\n\n[이 기기]\n" +
                    SaveDataComparison.Describe(local) + "\n\n[클라우드]\n" + SaveDataComparison.Describe(cloud),
                    "이 기기 저장 사용", "클라우드 저장 사용", first => useLocal = first);
                while (_active && !useLocal.HasValue)
                {
                    yield return null;
                }
                if (!_active)
                {
                    yield break;
                }
                if (!useLocal.Value)
                {
                    local = cloud;
                    if (!TryRestore(cloud))
                    {
                        _cloud.DisableUploads();
                        yield return ContinueOffline("클라우드 저장을 기기에 기록하지 못했습니다.", ready);
                        yield break;
                    }
                }
            }
            else if (local == null && cloud != null)
            {
                local = cloud;
                if (!TryRestore(cloud))
                {
                    _cloud.DisableUploads();
                    yield return ContinueOffline("클라우드 저장을 기기에 기록하지 못했습니다.", ready);
                    yield break;
                }
            }
            _cloud.EnableUploads();
            if (local != null)
            {
                _cloud.Save(local);
            }
            Finish(ready);
            yield break;
        }
    }

    /// <summary>
    /// 읽기 완료 결과를 코루틴에 전달한다.
    /// </summary>
    private void ReadCompleted(bool success, string json)
    {
        if (!_active)
        {
            return;
        }
        _readSuccess = success;
        _cloudJson = json;
        _readFinished = true;
    }

    /// <summary>
    /// 로컬 파일 복구와 기본 데이터 검사를 수행한다.
    /// </summary>
    private bool TryLoadLocal(out SaveData data)
    {
        data = null;
        try
        {
            _local.RecoverSaveFile();
            if (!_local.HasSaveData())
            {
                return true;
            }
            data = _local.Load();
            return SaveDataComparison.TryRead(JsonUtility.ToJson(data), out _);
        }
        catch (Exception exception)
        {
            Debug.LogWarning($"로컬 저장 확인 실패: {exception.Message}");
            return false;
        }
    }

    /// <summary>
    /// 기존 로컬 파일을 백업하는 저장 서비스를 통해 선택한 클라우드 데이터를 복원한다.
    /// </summary>
    private bool TryRestore(SaveData data)
    {
        try
        {
            _local.Save(data);
            return true;
        }
        catch (Exception exception)
        {
            Debug.LogWarning($"클라우드 저장 복원 실패: {exception.Message}");
            return false;
        }
    }

    /// <summary>
    /// 서버에 충돌한 두 저장도 진행 정보를 표시하고 선택받는다.
    /// </summary>
    private void ChooseServerConflict(string original, string other, Action<bool> resolved)
    {
        if (!_active)
        {
            return;
        }
        bool originalValid = SaveDataComparison.TryRead(original, out SaveData originalData);
        bool otherValid = SaveDataComparison.TryRead(other, out SaveData otherData);
        if (!originalValid || !otherValid)
        {
            ReadCompleted(false, null);
            return;
        }
        _choosing = true;
        _view.ShowSaveChoice("클라우드에 서로 다른 저장이 있습니다.\n사용할 클라우드 저장을 선택하세요.\n\n[저장 A]\n" +
            SaveDataComparison.Describe(originalData) + "\n\n[저장 B]\n" + SaveDataComparison.Describe(otherData),
            "저장 A 사용", "저장 B 사용", first =>
            {
                if (!_active)
                {
                    return;
                }
                _choosing = false;
                _deadline = Time.realtimeSinceStartup + 30f;
                resolved(first);
            });
    }

    /// <summary>
    /// 클라우드를 수정하지 않는 로컬 플레이를 안내하고 시작한다.
    /// </summary>
    private IEnumerator ContinueOffline(string message, Action ready)
    {
        bool? start = null;
        _view.ShowSaveChoice(message, "로컬로 게임 시작", "로비로 돌아가기", first => start = first);
        while (_active && !start.HasValue)
        {
            yield return null;
        }
        if (_active && start == true)
        {
            Finish(ready);
        }
    }

    /// <summary>
    /// 늦은 콜백이 로비 이탈 후 게임 상태를 바꾸지 않도록 요청을 취소한다.
    /// </summary>
    public void Cancel()
    {
        _active = false;
        if (!_completed)
        {
            _cloud.DisableUploads();
        }
    }

    /// <summary>
    /// 선택한 저장을 게임에 전달하고 게임 씬 진입을 요청한다.
    /// </summary>
    private void Finish(Action ready)
    {
        _completed = true;
        ready();
    }
}
