using System;
using System.Collections.Generic;
using System.Text.Json;

// 격리 실행용 대체물이다. Unity 직렬화 및 네이티브 SDK 동작을 검증하지 않는다.
namespace UnityEngine
{
    public static class Time { public static float realtimeSinceStartup; }
    public static class Debug
    {
        public static readonly List<string> Messages = new(); // 격리 검사에서 사용하는 상태 또는 대체 데이터다.
        /// <summary>격리 검사에 필요한 Log 동작을 수행한다.</summary>
        public static void Log(object value) => Messages.Add(value?.ToString());
        /// <summary>격리 검사에 필요한 LogWarning 동작을 수행한다.</summary>
        public static void LogWarning(object value) => Messages.Add(value?.ToString());
    }
    public static class JsonUtility
    {
        private static readonly JsonSerializerOptions Options = new() { IncludeFields = true }; // 격리 검사에서 사용하는 상태 또는 대체 데이터다.
        /// <summary>격리 검사에 필요한 ToJson 동작을 수행한다.</summary>
        public static string ToJson(object value, bool pretty = false) => JsonSerializer.Serialize(value, Options);
        /// <summary>격리 검사에 필요한 T 동작을 수행한다.</summary>
        public static T FromJson<T>(string json) => JsonSerializer.Deserialize<T>(json, Options);
    }
}
namespace UnityEngine.Profiling
{
    public static class Profiler
    {
        /// <summary>격리 검사에 필요한 BeginSample 동작을 수행한다.</summary>
        public static void BeginSample(string name) { }
        /// <summary>격리 검사에 필요한 EndSample 동작을 수행한다.</summary>
        public static void EndSample() { }
    }
}
public sealed class SaveManager
{
    public string PlayerId { get; private set; }
    public LocalSaveService LocalSaveService { get; private set; }
    public CloudSaveService CloudSaveService { get; }
    public SaveProfileService Profiles { get; }
    /// <summary>격리 검사에 필요한 SaveManager 동작을 수행한다.</summary>
    public SaveManager(string root, CloudSaveService cloud)
    {
        Profiles = new SaveProfileService(root);
        CloudSaveService = cloud;
        cloud.PrepareUpload = (account, hash) =>
        {
            if (account != PlayerId)
            {
                return false;
            }
            LocalSaveService.RecordUploadIntent(hash);
            return true;
        };
    }
    /// <summary>격리 검사에 필요한 SelectProfile 동작을 수행한다.</summary>
    public void SelectProfile(string account)
    {
        CloudSaveService.BindAccount(account);
        PlayerId = account;
        LocalSaveService = Profiles.Open(account);
    }
}
public sealed class LobbyView
{
    public int Choices; // 격리 검사에서 사용하는 상태 또는 대체 데이터다.
    public string LastMessage; // 격리 검사에서 사용하는 상태 또는 대체 데이터다.
    public bool? Answer;
    public readonly Queue<bool> Answers = new(); // 격리 검사에서 사용하는 상태 또는 대체 데이터다.
    /// <summary>격리 검사에 필요한 ShowFeedbackMessage 동작을 수행한다.</summary>
    public void ShowFeedbackMessage(string text) => LastMessage = text;
    /// <summary>격리 검사에 필요한 ShowSaveChoice 동작을 수행한다.</summary>
    public void ShowSaveChoice(string text, string first, string second, Action<bool> completed)
    {
        Choices++;
        LastMessage = text;
        if (Answers.Count > 0)
        {
            completed(Answers.Dequeue());
        }
        else if (Answer.HasValue)
        {
            completed(Answer.Value);
        }
    }
    /// <summary>격리 검사에 필요한 HideSaveChoice 동작을 수행한다.</summary>
    public void HideSaveChoice() { }
}

namespace GooglePlayGames.BasicApi
{
    public enum DataSource { ReadNetworkOnly }
}
namespace GooglePlayGames.BasicApi.SavedGame
{
    public enum SavedGameRequestStatus { Success, InternalError }
    public sealed class Metadata { }
    public sealed class SavedGameMetadataUpdate
    {
        public sealed class Builder
        {
            /// <summary>격리 검사에 필요한 WithUpdatedDescription 동작을 수행한다.</summary>
            public Builder WithUpdatedDescription(string description) => this;
            /// <summary>격리 검사에 필요한 Build 동작을 수행한다.</summary>
            public SavedGameMetadataUpdate Build() => new();
        }
    }
}
namespace GooglePlayGames
{
    using System.Text;
    using GooglePlayGames.BasicApi;
    using GooglePlayGames.BasicApi.SavedGame;
    public sealed class PlayGamesPlatform
    {
        public static readonly PlayGamesPlatform Instance = new(); // 격리 검사에서 사용하는 상태 또는 대체 데이터다.
        public FakeSavedGames SavedGame = new(); // 격리 검사에서 사용하는 상태 또는 대체 데이터다.
    }
    public sealed class FakeResolver
    {
        public Action Resolved; // 격리 검사에서 사용하는 상태 또는 대체 데이터다.
        /// <summary>격리 검사에 필요한 ChooseMetadata 동작을 수행한다.</summary>
        public void ChooseMetadata(Metadata metadata) => Resolved();
    }
    public sealed class FakeSavedGames
    {
        public string Current; // 격리 검사에서 사용하는 상태 또는 대체 데이터다.
        public bool Conflict; // 격리 검사에서 사용하는 상태 또는 대체 데이터다.
        public string ThrowStage; // 격리 검사에서 사용하는 상태 또는 대체 데이터다.
        public int Opens; // 격리 검사에서 사용하는 상태 또는 대체 데이터다.
        public int Reads; // 격리 검사에서 사용하는 상태 또는 대체 데이터다.
        public int Commits; // 격리 검사에서 사용하는 상태 또는 대체 데이터다.
        public Action BeforeRead; // 격리 검사에서 사용하는 상태 또는 대체 데이터다.
        public Action<SavedGameRequestStatus, Metadata> DelayedCommit; // 격리 검사에서 사용하는 상태 또는 대체 데이터다.
        public void OpenWithManualConflictResolution(string name, DataSource source, bool prefetch,
            Action<FakeResolver, Metadata, byte[], Metadata, byte[]> conflict,
            Action<SavedGameRequestStatus, Metadata> done)
        {
            Opens++;
            if (ThrowStage == "Open")
            {
                throw new InvalidOperationException("Open");
            }
            if (Conflict)
            {
                conflict(new FakeResolver { Resolved = () => done(SavedGameRequestStatus.Success, new()) },
                    new(), Encoding.UTF8.GetBytes(Current), new(), Encoding.UTF8.GetBytes(Current));
                return;
            }
            done(SavedGameRequestStatus.Success, new());
        }
        /// <summary>격리 검사에 필요한 ReadBinaryData 동작을 수행한다.</summary>
        public void ReadBinaryData(Metadata metadata, Action<SavedGameRequestStatus, byte[]> done)
        {
            Reads++;
            if (ThrowStage == "Read")
            {
                throw new InvalidOperationException("Read");
            }
            BeforeRead?.Invoke();
            done(SavedGameRequestStatus.Success, Current == null ? null : Encoding.UTF8.GetBytes(Current));
        }
        public void CommitUpdate(Metadata metadata, SavedGameMetadataUpdate update, byte[] bytes,
            Action<SavedGameRequestStatus, Metadata> done)
        {
            Commits++;
            if (ThrowStage == "Commit")
            {
                throw new InvalidOperationException("Commit");
            }
            Current = Encoding.UTF8.GetString(bytes);
            DelayedCommit = done;
        }
    }
}
