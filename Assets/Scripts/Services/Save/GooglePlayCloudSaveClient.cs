using System;
using System.Text;
#if GOOGLE_PLAY_GAMES
using GooglePlayGames;
using GooglePlayGames.BasicApi;
using GooglePlayGames.BasicApi.SavedGame;
#endif

/// <summary>수동 충돌 해결과 쓰기 직전 원문 검증을 유지하는 GPGS 클라이언트다.</summary>
public sealed class GooglePlayCloudSaveClient : ICloudSaveClient
{
    private const string _fileName = "player_progress"; // 계정별 GPGS 저장 슬롯이다.
    private const int _maximumBytes = 3 * 1024 * 1024; // 기존 바이너리 크기 상한이다.

    /// <summary>저장을 읽고 실제 내용의 충돌은 선택 흐름으로 전달한다.</summary>
    public void Read(Action<bool, string> completed, Action<string, string, Action<bool>> chooseConflict, Func<bool> isActive)
    {
        bool finished = false;
        /// <summary>조회 완료를 한 번만 전달한다.</summary>
        void Finish(bool success, string json)
        {
            if (!finished)
            {
                finished = true;
                completed(success, json);
            }
        }
        if (!isActive())
        {
            Finish(false, null);
            return;
        }
#if GOOGLE_PLAY_GAMES
        RunSafely(() =>
        {
            var client = PlayGamesPlatform.Instance.SavedGame;
            long opened = SaveDiagnostics.GetTimestamp();
            client.OpenWithManualConflictResolution(_fileName, DataSource.ReadNetworkOnly, true,
                (resolver, original, originalData, unmerged, unmergedData) => RunSafely(() =>
                {
                    if (!finished && isActive())
                    {
                        chooseConflict(Decode(originalData), Decode(unmergedData), useOriginal => RunSafely(() =>
                        {
                            if (!finished && isActive())
                            {
                                resolver.ChooseMetadata(useOriginal ? original : unmerged);
                            }
                        }, () => Finish(false, null)));
                    }
                }, () => Finish(false, null)),
                (status, metadata) => RunSafely(() =>
                {
                    SaveDiagnostics.RecordElapsed(SaveDiagnostics.Metric.Open, opened);
                    if (finished)
                    {
                        return;
                    }
                    if (!isActive() || status != SavedGameRequestStatus.Success)
                    {
                        SaveDiagnostics.Warn($"클라우드 조회 Open 중단: {status}, active={isActive()}");
                        Finish(false, null);
                        return;
                    }
                    long read = SaveDiagnostics.GetTimestamp();
                    client.ReadBinaryData(metadata, (readStatus, bytes) => RunSafely(() =>
                    {
                        if (finished)
                        {
                            return;
                        }
                        SaveDiagnostics.RecordElapsed(SaveDiagnostics.Metric.Read, read);
                        if (readStatus != SavedGameRequestStatus.Success)
                        {
                            SaveDiagnostics.Warn($"클라우드 조회 Read 실패: {readStatus}");
                        }
                        Finish(isActive() && readStatus == SavedGameRequestStatus.Success, Decode(bytes));
                    }, () => Finish(false, null)));
                }, () => Finish(false, null)));
        }, () => Finish(false, null));
#else
        Finish(false, null);
#endif
    }

    /// <summary>직전 원문과 계정 유효성을 재검사하며 SDK 접수 결과를 한 번만 전달한다.</summary>
    public void Write(string expectedJson, string json, Action<bool, bool> completed, Func<bool> isActive)
    {
        bool finished = false;
        /// <summary>계정 무효화 이후에도 네이티브 완료를 한 번 전달해 잠금을 해제한다.</summary>
        void Finish(bool success, bool conflict)
        {
            if (!finished)
            {
                finished = true;
                // 무효화된 요청도 완료를 전달해 네이티브 쓰기 잠금을 해제한다.
                completed(success, conflict);
            }
        }
        if (!isActive() || json == null || Encoding.UTF8.GetByteCount(json) > _maximumBytes)
        {
            Finish(false, false);
            return;
        }
#if GOOGLE_PLAY_GAMES
        RunSafely(() =>
        {
            var client = PlayGamesPlatform.Instance.SavedGame;
            long opened = SaveDiagnostics.GetTimestamp();
            client.OpenWithManualConflictResolution(_fileName, DataSource.ReadNetworkOnly, true,
                (resolver, original, originalData, unmerged, unmergedData) => Finish(false, true),
                (status, metadata) => RunSafely(() =>
                {
                    SaveDiagnostics.RecordElapsed(SaveDiagnostics.Metric.Open, opened);
                    if (finished)
                    {
                        return;
                    }
                    if (!isActive() || status != SavedGameRequestStatus.Success)
                    {
                        SaveDiagnostics.Warn($"클라우드 쓰기 Open 중단: {status}, active={isActive()}");
                        Finish(false, false);
                        return;
                    }
                    long read = SaveDiagnostics.GetTimestamp();
                    client.ReadBinaryData(metadata, (readStatus, bytes) => RunSafely(() =>
                    {
                        if (finished)
                        {
                            return;
                        }
                        SaveDiagnostics.RecordElapsed(SaveDiagnostics.Metric.Read, read);
                        if (!isActive() || readStatus != SavedGameRequestStatus.Success)
                        {
                            SaveDiagnostics.Warn($"클라우드 쓰기 Read 중단: {readStatus}, active={isActive()}");
                            Finish(false, false);
                            return;
                        }
                        string current = Decode(bytes);
                        if (current == json)
                        {
                            Finish(true, false);
                            return;
                        }
                        if (current != expectedJson)
                        {
                            Finish(false, true);
                            return;
                        }
                        var update = new SavedGameMetadataUpdate.Builder().WithUpdatedDescription("게임 진행 상황").Build();
                        byte[] payload = Encoding.UTF8.GetBytes(json);
                        if (!isActive())
                        {
                            Finish(false, false);
                            return;
                        }
                        long committed = SaveDiagnostics.GetTimestamp();
                        client.CommitUpdate(metadata, update, payload, (commitStatus, updated) =>
                        {
                            if (finished)
                            {
                                return;
                            }
                            SaveDiagnostics.RecordElapsed(SaveDiagnostics.Metric.Commit, committed);
                            if (commitStatus != SavedGameRequestStatus.Success)
                            {
                                SaveDiagnostics.Warn($"클라우드 Commit 실패: {commitStatus}");
                            }
                            Finish(commitStatus == SavedGameRequestStatus.Success, false);
                        });
                    }, () => Finish(false, false)));
                }, () => Finish(false, false)));
        }, () => Finish(false, false));
#else
        Finish(false, false);
#endif
    }

    /// <summary>비동기 콜백 내부 SDK 예외도 단일 완료 경로로 전달한다.</summary>
    private static void RunSafely(Action action, Action failed)
    {
        try
        {
            action();
        }
        catch (Exception exception)
        {
            SaveDiagnostics.Warn($"클라우드 API 예외: {exception}");
            failed();
        }
    }

    /// <summary>빈 저장은 null로, 나머지는 UTF-8 원문으로 반환한다.</summary>
    private static string Decode(byte[] bytes)
    {
        return bytes == null || bytes.Length == 0 ? null : Encoding.UTF8.GetString(bytes);
    }
}
