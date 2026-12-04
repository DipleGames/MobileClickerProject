using System;
using System.Text;
using UnityEngine;
#if GOOGLE_PLAY_GAMES
using GooglePlayGames;
using GooglePlayGames.BasicApi;
using GooglePlayGames.BasicApi.SavedGame;
#endif

/// <summary>
/// Google Play Games Saved Games API 호출과 결과 변환을 담당한다.
/// </summary>
public sealed class GooglePlayCloudSaveClient : ICloudSaveClient
{
    private const string _fileName = "player_progress"; // Google 계정별 저장 슬롯
    private const int _maximumBytes = 3 * 1024 * 1024; // 업로드할 데이터 크기 상한

    /// <summary>
    /// Google Play Games 저장을 읽고 API 단계별 실패 상태를 기록한다.
    /// </summary>
    public void Read(Action<bool, string> completed, Action<string, string, Action<bool>> chooseConflict, Func<bool> isActive)
    {
        if (!isActive())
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
                    if (isActive())
                    {
                        chooseConflict(Decode(originalData), Decode(unmergedData), useOriginal =>
                        {
                            if (isActive())
                            {
                                resolver.ChooseMetadata(useOriginal ? original : unmerged);
                            }
                        });
                    }
                },
                (status, metadata) =>
                {
                    if (!isActive())
                    {
                        return;
                    }
                    if (status != SavedGameRequestStatus.Success)
                    {
                        Debug.LogWarning($"클라우드 열기 실패: {status}");
                        completed(false, null);
                        return;
                    }
                    client.ReadBinaryData(metadata, (readStatus, bytes) =>
                    {
                        if (isActive())
                        {
                            if (readStatus != SavedGameRequestStatus.Success)
                            {
                                Debug.LogWarning($"클라우드 읽기 실패: {readStatus}");
                            }
                            completed(readStatus == SavedGameRequestStatus.Success, Decode(bytes));
                        }
                    });
                });
        }
        catch (Exception exception)
        {
            Debug.LogWarning($"클라우드 읽기 예외: {exception}");
            completed(false, null);
        }
#else
        completed(false, null);
#endif
    }

    /// <summary>
    /// 읽었던 서버 값과 현재 값이 일치할 때만 변경을 커밋한다.
    /// </summary>
    public void Write(string expectedJson, string json, Action<bool, bool> completed, Func<bool> isActive)
    {
        if (!isActive())
        {
            completed(false, false);
            return;
        }
        if (json == null || Encoding.UTF8.GetByteCount(json) > _maximumBytes)
        {
            Debug.LogWarning("클라우드 저장 데이터가 비어 있거나 크기 제한을 초과했습니다.");
            completed(false, false);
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
                        completed(false, true);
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
                        Debug.LogWarning($"클라우드 쓰기 준비 실패: {status}");
                        completed(false, false);
                        return;
                    }
                    client.ReadBinaryData(metadata, (readStatus, bytes) =>
                    {
                        if (!isActive())
                        {
                            return;
                        }
                        if (readStatus != SavedGameRequestStatus.Success)
                        {
                            Debug.LogWarning($"클라우드 쓰기 전 읽기 실패: {readStatus}");
                            completed(false, false);
                            return;
                        }
                        if (Decode(bytes) != expectedJson)
                        {
                            completed(false, true);
                            return;
                        }
                        var update = new SavedGameMetadataUpdate.Builder().WithUpdatedDescription("게임 진행 상황").Build();
                        client.CommitUpdate(metadata, update, Encoding.UTF8.GetBytes(json), (commitStatus, updated) =>
                        {
                            if (isActive())
                            {
                                if (commitStatus != SavedGameRequestStatus.Success)
                                {
                                    Debug.LogWarning($"클라우드 커밋 실패: {commitStatus}");
                                }
                                completed(commitStatus == SavedGameRequestStatus.Success, false);
                            }
                        });
                    });
                });
        }
        catch (Exception exception)
        {
            Debug.LogWarning($"클라우드 쓰기 예외: {exception}");
            completed(false, false);
        }
#else
        completed(false, false);
#endif
    }

    /// <summary>
    /// 비어 있는 저장은 null로, 나머지는 UTF-8 문자열로 반환한다.
    /// </summary>
    private static string Decode(byte[] bytes)
    {
        return bytes == null || bytes.Length == 0 ? null : Encoding.UTF8.GetString(bytes);
    }
}
