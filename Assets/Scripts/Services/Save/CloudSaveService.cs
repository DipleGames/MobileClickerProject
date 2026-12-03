using System;
using System.Text;
using UnityEngine;
#if GOOGLE_PLAY_GAMES
using GooglePlayGames;
using GooglePlayGames.BasicApi;
using GooglePlayGames.BasicApi.SavedGame;
#endif

/// <summary>
/// Google Play Games 저장의 읽기, 쓰기와 업로드 동기화를 담당한다.
/// </summary>
public sealed class CloudSaveService
{
    private const string _fileName = "player_progress"; // 계정별 저장 슬롯 이름
    private const int _maximumBytes = 3 * 1024 * 1024; // 저장 데이터 크기 상한
    private readonly Func<bool> _isAuthenticated; // 인증 상태 확인 함수
    private const float _uploadTimeout = 30f; // 업로드 응답 제한 시간
    private string _cloudSnapshot; // 마지막으로 확인한 클라우드 원문
    private string _pendingJson; // 업로드 대기 중인 최신 로컬 저장
    private bool _isWriting; // 업로드 진행 여부
    private bool _canUpload; // 저장 비교 및 선택 완료 여부
    private int _version; // 오래된 요청을 무효화하는 번호
    private float _uploadStartedAt; // 업로드 시작 시각

    /// <summary>
    /// 인증 상태 확인 함수를 전달받는다.
    /// </summary>
    public CloudSaveService(Func<bool> isAuthenticated)
    {
        _isAuthenticated = isAuthenticated;
    }

    /// <summary>
    /// 기존 요청을 취소하고 비교에 사용할 클라우드 저장을 읽는다.
    /// </summary>
    public void Read(Action<bool, string> completed, Action<string, string, Action<bool>> chooseConflict)
    {
        DisableUploads();
        int version = _version;
        ReadRemote((success, json) =>
        {
            if (version != _version)
            {
                return;
            }
            if (success)
            {
                _cloudSnapshot = json;
            }
            completed(success, json);
        }, chooseConflict, () => version == _version);
    }

    /// <summary>
    /// 저장 선택이 끝난 뒤 업로드를 허용한다.
    /// </summary>
    public void EnableUploads()
    {
        _canUpload = true;
    }

    /// <summary>
    /// 대기 요청을 무효화하고 업로드를 중단한다.
    /// </summary>
    public void DisableUploads()
    {
        _version++;
        _canUpload = false;
        _isWriting = false;
        _pendingJson = null;
    }

    /// <summary>
    /// 로컬에 기록한 진행 데이터를 클라우드 저장 대기열에 넣는다.
    /// </summary>
    public void Save(SaveData saveData)
    {
        if (!_canUpload)
        {
            return;
        }
        _pendingJson = JsonUtility.ToJson(saveData, true);
        UploadNext();
    }

    /// <summary>
    /// 저장을 새로 수행하지 않고 진행 중인 업로드의 응답 제한 시간만 확인한다.
    /// </summary>
    public void Tick()
    {
        if (_isWriting && Time.realtimeSinceStartup - _uploadStartedAt >= _uploadTimeout)
        {
            DisableUploads();
            Debug.LogWarning("클라우드 저장 응답이 없어 로컬 저장을 유지합니다.");
        }
    }

    /// <summary>
    /// 이전 업로드가 끝난 뒤 최신 대기 데이터를 기록한다.
    /// </summary>
    private void UploadNext()
    {
        if (_isWriting || _pendingJson == null || !_canUpload)
        {
            return;
        }
        string json = _pendingJson;
        _pendingJson = null;
        if (json == _cloudSnapshot)
        {
            return;
        }
        int version = _version;
        _isWriting = true;
        _uploadStartedAt = Time.realtimeSinceStartup;
        WriteRemote(_cloudSnapshot, json, success =>
        {
            if (version != _version)
            {
                return;
            }
            _isWriting = false;
            if (!success)
            {
                DisableUploads();
                Debug.LogWarning("클라우드 저장 실패 또는 다른 기기의 변경이 발견되었습니다. 다음 로비 접속에서 다시 비교합니다.");
                return;
            }
            _cloudSnapshot = json;
            UploadNext();
        }, () => version == _version);
    }

    /// <summary>
    /// Google Play Games에서 데이터를 읽고 서버 충돌은 사용자의 선택으로 해결한다.
    /// </summary>
    private void ReadRemote(Action<bool, string> completed, Action<string, string, Action<bool>> chooseConflict, Func<bool> isActive)
    {
        if (!_isAuthenticated() || !isActive())
        {
            completed(false, null);
            return;
        }
#if GOOGLE_PLAY_GAMES
        try
        {
            var client = PlayGamesPlatform.Instance.SavedGame;
            client.OpenWithManualConflictResolution(_fileName, DataSource.ReadNetworkOnly, true,
                (resolver, original, originalData, unmerged, unmergedData) =>
                {
                    if (!isActive())
                    {
                        return;
                    }
                    chooseConflict(Decode(originalData), Decode(unmergedData), useOriginal =>
                    {
                        if (isActive())
                        {
                            resolver.ChooseMetadata(useOriginal ? original : unmerged);
                        }
                    });
                },
                (status, metadata) =>
                {
                    if (!isActive())
                    {
                        return;
                    }
                    if (status != SavedGameRequestStatus.Success)
                    {
                        completed(false, null);
                        return;
                    }
                    client.ReadBinaryData(metadata, (readStatus, bytes) =>
                    {
                        if (isActive())
                        {
                            completed(readStatus == SavedGameRequestStatus.Success, Decode(bytes));
                        }
                    });
                });
        }
        catch (Exception)
        {
            completed(false, null);
        }
#else
        completed(false, null);
#endif
    }

    /// <summary>
    /// 이전에 읽은 클라우드 값이 유지된 경우에만 데이터를 기록한다.
    /// </summary>
    private void WriteRemote(string expectedJson, string json, Action<bool> completed, Func<bool> isActive)
    {
        if (!_isAuthenticated() || !isActive() || json == null || Encoding.UTF8.GetByteCount(json) > _maximumBytes)
        {
            completed(false);
            return;
        }
#if GOOGLE_PLAY_GAMES
        try
        {
            var client = PlayGamesPlatform.Instance.SavedGame;
            bool conflict = false;
            client.OpenWithManualConflictResolution(_fileName, DataSource.ReadNetworkOnly, true,
                (resolver, original, originalData, unmerged, unmergedData) =>
                {
                    if (isActive() && !conflict)
                    {
                        conflict = true;
                        completed(false);
                    }
                },
                (status, metadata) =>
                {
                    if (!isActive() || conflict)
                    {
                        return;
                    }
                    if (status != SavedGameRequestStatus.Success)
                    {
                        completed(false);
                        return;
                    }
                    client.ReadBinaryData(metadata, (readStatus, bytes) =>
                    {
                        if (!isActive())
                        {
                            return;
                        }
                        if (readStatus != SavedGameRequestStatus.Success || Decode(bytes) != expectedJson)
                        {
                            completed(false);
                            return;
                        }
                        var update = new SavedGameMetadataUpdate.Builder().WithUpdatedDescription("게임 진행 상황").Build();
                        client.CommitUpdate(metadata, update, Encoding.UTF8.GetBytes(json), (commitStatus, updated) =>
                        {
                            if (isActive())
                            {
                                completed(commitStatus == SavedGameRequestStatus.Success);
                            }
                        });
                    });
                });
        }
        catch (Exception)
        {
            completed(false);
        }
#else
        completed(false);
#endif
    }

    /// <summary>
    /// 빈 저장은 null로, 나머지는 UTF-8 문자열로 변환한다.
    /// </summary>
    private static string Decode(byte[] bytes)
    {
        return bytes == null || bytes.Length == 0 ? null : Encoding.UTF8.GetString(bytes);
    }
}
