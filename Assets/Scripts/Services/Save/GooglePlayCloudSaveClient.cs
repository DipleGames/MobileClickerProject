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

    /// <summary>서버 저장본을 읽고 충돌이 있으면 선택된 원문으로 조회를 이어간다.</summary>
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
        Action fail = () => Finish(false, null);
        RunSafely(OpenSave, fail);

        /// <summary>서버 원문을 요청하고 충돌 선택과 열기 완료를 각각 연결한다.</summary>
        void OpenSave()
        {
            var client = PlayGamesPlatform.Instance.SavedGame;
            long opened = SaveDiagnostics.GetTimestamp();
            client.OpenWithManualConflictResolution(_fileName, DataSource.ReadNetworkOnly, true, HandleConflict,
                (status, metadata) => RunSafely(() => HandleOpened(client, opened, status, metadata), fail));
        }

        /// <summary>현재 요청의 두 저장본과 선택 콜백을 호출자의 충돌 처리 함수에 전달한다.</summary>
        void HandleConflict(IConflictResolver resolver, ISavedGameMetadata original, byte[] originalData,
            ISavedGameMetadata unmerged, byte[] unmergedData)
        {
            RunSafely(() =>
            {
                if (!finished && isActive())
                {
                    chooseConflict(Decode(originalData), Decode(unmergedData), HandleChoice);
                }
            }, fail);

            /// <summary>선택을 기다리는 동안 요청이 끝났거나 계정이 바뀌면 결과를 적용하지 않는다.</summary>
            void HandleChoice(bool useOriginal)
            {
                RunSafely(() =>
                {
                    if (!finished && isActive())
                    {
                        resolver.ChooseMetadata(useOriginal ? original : unmerged);
                    }
                }, fail);
            }
        }

        /// <summary>현재 계정에서 슬롯 열기에 성공하면 선택된 저장본을 읽는다.</summary>
        void HandleOpened(ISavedGameClient client, long opened, SavedGameRequestStatus status, ISavedGameMetadata metadata)
        {
            SaveDiagnostics.RecordElapsed(SaveDiagnostics.Metric.Open, opened);
            if (finished)
            {
                return;
            }
            if (!isActive() || status != SavedGameRequestStatus.Success)
            {
                SaveDiagnostics.Warn($"클라우드 조회 Open 중단: {status}, active={isActive()}");
                fail();
                return;
            }

            long read = SaveDiagnostics.GetTimestamp();
            client.ReadBinaryData(metadata, (readStatus, bytes) =>
                RunSafely(() => HandleRead(read, readStatus, bytes), fail));
        }

        /// <summary>조회 결과와 원문을 전달하고 응답 시점에도 계정이 유효한 경우만 성공으로 처리한다.</summary>
        void HandleRead(long read, SavedGameRequestStatus status, byte[] bytes)
        {
            if (finished)
            {
                return;
            }
            SaveDiagnostics.RecordElapsed(SaveDiagnostics.Metric.Read, read);
            if (status != SavedGameRequestStatus.Success)
            {
                SaveDiagnostics.Warn($"클라우드 조회 Read 실패: {status}");
            }
            Finish(isActive() && status == SavedGameRequestStatus.Success, Decode(bytes));
        }
#else
        Finish(false, null);
#endif
    }

    /// <summary>쓰기 직전 서버 원문과 계정을 다시 확인하고 충돌 여부와 SDK 접수 결과를 한 번만 전달한다.</summary>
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
        Action fail = () => Finish(false, false);
        RunSafely(OpenSave, fail);

        /// <summary>쓰기 전 슬롯을 열고 SDK 충돌은 두 원문을 다시 조회하도록 쓰기를 중단한다.</summary>
        void OpenSave()
        {
            var client = PlayGamesPlatform.Instance.SavedGame;
            long opened = SaveDiagnostics.GetTimestamp();
            client.OpenWithManualConflictResolution(_fileName, DataSource.ReadNetworkOnly, true,
                (resolver, original, originalData, unmerged, unmergedData) =>
                {
                    SaveDiagnostics.Log("클라우드 쓰기 보류 · Google Play 저장본 충돌");
                    Finish(false, true);
                },
                (status, metadata) => RunSafely(() => HandleOpened(client, opened, status, metadata), fail));
        }

        /// <summary>현재 계정에서 슬롯 열기에 성공하면 쓰기 직전의 서버 원문을 요청한다.</summary>
        void HandleOpened(ISavedGameClient client, long opened, SavedGameRequestStatus status, ISavedGameMetadata metadata)
        {
            SaveDiagnostics.RecordElapsed(SaveDiagnostics.Metric.Open, opened);
            if (finished)
            {
                return;
            }
            if (!isActive() || status != SavedGameRequestStatus.Success)
            {
                SaveDiagnostics.Warn($"클라우드 쓰기 Open 중단: {status}, active={isActive()}");
                fail();
                return;
            }

            long read = SaveDiagnostics.GetTimestamp();
            client.ReadBinaryData(metadata, (readStatus, bytes) =>
                RunSafely(() => HandleRead(client, metadata, read, readStatus, bytes), fail));
        }

        /// <summary>이미 같은 원문이면 성공으로 끝내고 예상 원문이 바뀌었으면 재비교 사유를 남기고 쓰기를 보류한다.</summary>
        void HandleRead(ISavedGameClient client, ISavedGameMetadata metadata, long read,
            SavedGameRequestStatus status, byte[] bytes)
        {
            if (finished)
            {
                return;
            }
            SaveDiagnostics.RecordElapsed(SaveDiagnostics.Metric.Read, read);
            if (!isActive() || status != SavedGameRequestStatus.Success)
            {
                SaveDiagnostics.Warn($"클라우드 쓰기 Read 중단: {status}, active={isActive()}");
                fail();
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
                SaveDiagnostics.Log("클라우드 쓰기 보류 · 예상 저장 원문 불일치");
                Finish(false, true);
                return;
            }

            var update = new SavedGameMetadataUpdate.Builder().WithUpdatedDescription("게임 진행 상황").Build();
            byte[] payload = Encoding.UTF8.GetBytes(json);
            if (!isActive())
            {
                fail();
                return;
            }

            long committed = SaveDiagnostics.GetTimestamp();
            client.CommitUpdate(metadata, update, payload,
                (commitStatus, updated) => HandleCommitted(committed, commitStatus));
        }

        /// <summary>계정이 바뀌었더라도 SDK 접수 결과를 전달해 진행 중인 쓰기 잠금을 해제한다.</summary>
        void HandleCommitted(long committed, SavedGameRequestStatus status)
        {
            if (finished)
            {
                return;
            }
            SaveDiagnostics.RecordElapsed(SaveDiagnostics.Metric.Commit, committed);
            if (status != SavedGameRequestStatus.Success)
            {
                SaveDiagnostics.Warn($"클라우드 Commit 실패: {status}");
            }
            Finish(status == SavedGameRequestStatus.Success, false);
        }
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
