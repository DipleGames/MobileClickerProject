using System;
using System.IO;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

internal static class Program
{
    private static int _passed; // 격리 검사에서 사용하는 상태 또는 대체 데이터다.
    private static string _root; // 격리 검사에서 사용하는 상태 또는 대체 데이터다.
    /// <summary>격리 검사에 필요한 Data 동작을 수행한다.</summary>
    private static SaveData Data(int level = 1, int gold = 100, int seconds = 0) => new()
    {
        currentStage = 2, currentScore = gold, currentAttackLevel = level,
        lastSaveTime = new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc).AddSeconds(seconds).ToString("O")
    };
    /// <summary>격리 검사에 필요한 Hash 동작을 수행한다.</summary>
    private static string Hash(SaveData data) => SaveDataComparison.GetContentHash(data);
    /// <summary>격리 검사에 필요한 Json 동작을 수행한다.</summary>
    private static string Json(SaveData data) => SaveDataComparison.Serialize(data);
    /// <summary>격리 검사에 필요한 Check 동작을 수행한다.</summary>
    private static void Check(bool condition, string name)
    {
        if (!condition)
        {
            throw new Exception("FAIL: " + name);
        }
        _passed++;
        Console.WriteLine("PASS: " + name);
    }
    /// <summary>격리 검사에 필요한 NewRoot 동작을 수행한다.</summary>
    private static string NewRoot() => Path.Combine(_root, Guid.NewGuid().ToString("N"));
    /// <summary>격리 검사에 필요한 Pump 동작을 수행한다.</summary>
    private static void Pump(IEnumerator routine, int steps = 100)
    {
        while (steps-- > 0 && routine.MoveNext())
        {
            if (routine.Current is IEnumerator nested)
            {
                Pump(nested, steps);
            }
        }
    }
    /// <summary>격리 검사에 필요한 static 동작을 수행한다.</summary>
    private static (FakeClient client, CloudSaveService cloud) Cloud()
    {
        Time.realtimeSinceStartup = 0;
        FakeClient client = new();
        CloudSaveService cloud = new(() => client.Account, client);
        cloud.PrepareUpload = (_, _) => true;
        cloud.BindAccount("A");
        cloud.RequestLoad((_, _) => { }, (_, _, _) => { });
        cloud.EnableUploads();
        return (client, cloud);
    }
    private static (LobbyView view, SaveManager manager, FakeClient client, bool ready) Flow(
        SaveData local, SaveData cloudData, SaveData baseline, bool pending = false, bool corrupt = false,
        bool legacy = false, bool? answer = null, bool readFailure = false)
    {
        Time.realtimeSinceStartup = 0;
        FakeClient client = new() { Json = cloudData == null ? null : Json(cloudData), ReadSuccess = !readFailure };
        CloudSaveService cloud = new(() => client.Account, client);
        SaveManager manager = new(NewRoot(), cloud);
        manager.SelectProfile("A");
        if (local != null)
        {
            manager.LocalSaveService.Save(local);
        }
        if (baseline != null)
        {
            manager.LocalSaveService.RecordCloudSnapshot(Hash(baseline));
        }
        if (pending)
        {
            manager.LocalSaveService.RecordUploadIntent(Hash(local));
        }
        if (legacy)
        {
            File.WriteAllText(manager.LocalSaveService.SavePath + ".sync", "{\"contentHash\":\"" + Hash(baseline) + "\"}");
        }
        if (corrupt)
        {
            File.WriteAllText(manager.LocalSaveService.SavePath, "{bad");
        }
        LobbyView view = new() { Answer = answer };
        if (readFailure && answer == false)
        {
            view.Answers.Enqueue(false);
            view.Answers.Enqueue(true);
        }
        bool ready = false;
        var flow = new LobbyCloudSaveFlow(view, manager, () => client.Account, () => true);
        Pump(flow.PrepareSaveDataRoutine(() => ready = true));
        return (view, manager, client, ready);
    }
    /// <summary>격리 검사에 필요한 Main 동작을 수행한다.</summary>
    private static void Main()
    {
        _root = Path.Combine(Path.GetTempPath(), "MobileClickerSaveTests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_root);
        try
        {
            HashAndValidation();
            DecisionsAndFiles();
            QueuesAndFailures();
            VerifySdkClient();
            Console.WriteLine($"Passed {_passed} checks. Isolated data: {_root}");
        }
        catch (Exception exception)
        {
            Console.Error.WriteLine(exception);
            Environment.ExitCode = 1;
        }
        finally
        {
            // 테스트가 만든 고유 루트만 삭제한다.
            Directory.Delete(_root, true);
        }
    }
    /// <summary>격리 검사에 필요한 HashAndValidation 동작을 수행한다.</summary>
    private static void HashAndValidation()
    {
        Check(Hash(Data()) == Hash(Data(seconds: 5)), "lastSaveTime excluded");
        Check(Hash(Data()) != Hash(Data(gold: 101)), "gold included");
        SaveData a = Data();
        a.skillDatas.Add(new SkillData { skillID = 2 });
        a.skillDatas.Add(new SkillData { skillID = 1 });
        SaveData b = JsonUtility.FromJson<SaveData>(Json(a));
        b.skillDatas.Reverse();
        Check(Hash(a) == Hash(b), "skill order normalized");
        a.artifactDatas.Add(new ArtifactData(2)); a.artifactDatas.Add(new ArtifactData(1));
        b = JsonUtility.FromJson<SaveData>(Json(a)); b.artifactDatas.Reverse();
        Check(Hash(a) == Hash(b), "artifact order normalized");
        Check(a.artifactDatas[0].artifactId == 2, "hash does not mutate snapshot list order");
        b.equippedSkillIDs[0] = 5;
        Check(Hash(a) != Hash(b), "slot contents included");
        Check(!SaveDataComparison.IsValid(b), "unknown equipped skill rejected");
        a.currentScore = double.NaN;
        Check(!SaveDataComparison.IsValid(a), "NaN rejected");
        a = Data(); a.artifactProgressData.totalTapCount = -1;
        Check(!SaveDataComparison.IsValid(a), "negative cumulative count rejected");
        a = Data(); a.skillDatas.Add(new SkillData { skillID = 1 }); a.skillDatas.Add(new SkillData { skillID = 1 });
        Check(!SaveDataComparison.IsValid(a), "duplicate IDs rejected");
        Check(!SaveDataComparison.TryRead("{}", out _), "syntactic object without required data rejected");
        Check(SaveDataComparison.TryRead(Json(Data()), out _), "existing save shape accepted");
        Check(SaveDataComparison.CanAdvance(Data(2, seconds: 1), Data()), "normal upgrade eligible");
        Check(!SaveDataComparison.CanAdvance(Data(0, seconds: 1), Data()), "reset regression rejected");
        Check(SaveDataComparison.CanAdvance(Data(2, gold: 1, seconds: 1), Data()), "purchase gold decrease allowed");
        Check(!SaveDataComparison.CanAdvance(Data(seconds: 0), Data(seconds: 1)), "older restore rejected");
        Check(!SaveDataComparison.CanAdvance(Data(gold: 1, seconds: 1), Data()), "unexplained currency loss rejected");
        var resetStage = Data(seconds: 1);
        resetStage.currentStage = 0;
        Check(!SaveDataComparison.CanAdvance(resetStage, Data()), "unexplained stage reset rejected");
    }
    /// <summary>격리 검사에 필요한 DecisionsAndFiles 동작을 수행한다.</summary>
    private static void DecisionsAndFiles()
    {
        var f = Flow(Data(), Data(), Data());
        Check(f.ready && f.view.Choices == 0, "equal progress starts silently");
        f = Flow(Data(2, seconds: 1), Data(), Data());
        Check(f.ready && f.view.Choices == 0 && f.client.Writes.Count == 1, "local-only auto upload");
        Check(f.manager.LocalSaveService.Load().currentAttackLevel == 2, "local-only state preserved");
        Check(Directory.GetFiles(f.manager.LocalSaveService.SavePath + ".history", "cloud_*.json").Length > 0, "cloud original archived before automatic overwrite");
        f = Flow(Data(), Data(2, seconds: 1), Data());
        Check(f.ready && f.view.Choices == 0 && f.manager.LocalSaveService.Load().currentAttackLevel == 2, "cloud-only restore");
        Check(Directory.GetFiles(f.manager.LocalSaveService.SavePath + ".history").Length > 0, "replaced local archived");
        f = Flow(Data(2, seconds: 1), Data(3, seconds: 2), Data());
        Check(!f.ready && f.view.Choices == 1, "two-device divergence asks");
        f = Flow(Data(2, seconds: 1), Data(), null);
        Check(!f.ready && f.view.Choices == 1, "missing checkpoint asks");
        f = Flow(Data(2, seconds: 1), Data(), Data(), legacy: true);
        Check(!f.ready && f.view.Choices == 1, "legacy checkpoint asks");
        f = Flow(Data(0, seconds: 1), Data(), Data());
        Check(!f.ready && f.view.Choices == 1, "local reset does not auto overwrite");
        f = Flow(Data(0, gold: 0, seconds: 1), Data(0), Data(0));
        Check(!f.ready && f.view.Choices == 1, "zero-level reset does not erase saved gold");
        f = Flow(Data(), Data(0, seconds: 1), Data());
        Check(!f.ready && f.view.Choices == 1, "cloud rollback does not auto restore");
        f = Flow(Data(2, seconds: 1), Data(), Data(2, seconds: 1), pending: true);
        Check(!f.ready && f.view.Choices == 1, "SDK accepted but stale query does not erase local");
        f = Flow(null, Data(2), null);
        Check(f.ready && f.manager.LocalSaveService.Load().currentAttackLevel == 2, "reinstall restores cloud");
        f = Flow(Data(), Data(2), Data(), corrupt: true);
        Check(f.ready && f.manager.LocalSaveService.Load().currentAttackLevel == 2, "unrecoverable local restores cloud");
        f = Flow(Data(2), Data(), Data(), readFailure: true);
        Check(!f.ready && f.view.Choices == 1, "read failure offers backup policy");
        f = Flow(Data(), Data(), Data(), answer: false, readFailure: true);
        Check(f.ready && f.view.Choices == 2, "explicit backup play remains available");
        f = Flow(Data(), Data(), Data(), answer: true);
        f.manager.LocalSaveService.DeleteSave();
        Check(!File.Exists(f.manager.LocalSaveService.SavePath + ".sync"), "delete invalidates checkpoint");
        string dir = NewRoot(); var local = new LocalSaveService(Path.Combine(dir, "save.json"));
        local.Save(Data()); local.Save(Data(2)); local.RecordCloudSnapshot(Hash(Data()));
        File.WriteAllText(local.SavePath, "{bad");
        Check(local.TryLoad(out var recovered) && recovered.currentAttackLevel == 1 && local.WasRecovered, "backup recovery reported");
        Check(!local.TryGetCheckpoint(out _, out _), "recovered old backup invalidates baseline");
        File.WriteAllText(local.SavePath + ".sync", "{bad");
        var reopened = new LocalSaveService(local.SavePath);
        Check(!reopened.TryGetCheckpoint(out _, out _), "corrupt checkpoint is not trusted");
        local.RecordCloudSnapshot(Hash(Data()));
        local.RecordUploadIntent(Hash(Data(2)));
        Check(local.TryGetCheckpoint(out var baseline, out bool pending) && baseline == Hash(Data()) && pending, "upload intent does not advance baseline");
        var profiles = new SaveProfileService(NewRoot());
        Check(profiles.Open("A").SavePath != profiles.Open("B").SavePath, "account files isolated");
        f = Flow(Data(seconds: 10), Data(), Data());
        Check(f.ready && f.manager.LocalSaveService.Load().lastSaveTime == Data(seconds: 10).lastSaveTime, "equal progress retains later play time");
    }
    /// <summary>격리 검사에 필요한 QueuesAndFailures 동작을 수행한다.</summary>
    private static void QueuesAndFailures()
    {
        var (client, cloud) = Cloud();
        var mutable = Data();
        cloud.RequestSave(mutable);
        mutable.currentAttackLevel = 999;
        Check(JsonUtility.FromJson<SaveData>(client.Writes[0].json).currentAttackLevel == 1, "async request owns immutable snapshot");
        for (int i = 2; i < 100; i++)
        {
            cloud.RequestSave(Data(i));
        }
        Check(client.Writes.Count == 1, "single in-flight request");
        client.Complete(0, true);
        cloud.Tick();
        Check(client.Writes.Count == 1, "minimum interval respected");
        Time.realtimeSinceStartup = 5; cloud.Tick();
        Check(client.Writes.Count == 2 && JsonUtility.FromJson<SaveData>(client.Writes[1].json).currentAttackLevel == 99, "latest snapshot replaces intermediates");
        client.Complete(0, true);
        cloud.Tick();
        Check(client.Writes.Count == 2, "duplicate old callback ignored");
        client.Complete(1, true);
        Time.realtimeSinceStartup = 10; cloud.RequestSave(Data(99));
        Check(client.Writes.Count == 2, "identical JSON avoids network");
        (client, cloud) = Cloud(); cloud.RequestSave(Data()); client.Complete(0, false);
        for (int i = 2; i < 100; i++)
        {
            cloud.RequestSave(Data(i));
        }
        Check(client.Writes.Count == 1, "Notify burst cannot reset retry delay");
        Time.realtimeSinceStartup = 5; cloud.Tick(); client.Complete(1, false);
        Time.realtimeSinceStartup = 20; cloud.Tick(); client.Complete(2, false);
        Time.realtimeSinceStartup = 200; cloud.RequestSave(Data(100)); cloud.RetryPending(); cloud.Tick();
        Check(client.Writes.Count == 3, "retry attempts capped at three");
        (client, cloud) = Cloud(); cloud.RequestSave(Data());
        Time.realtimeSinceStartup = 31; cloud.Tick(); cloud.RequestSave(Data(2)); cloud.RetryPending();
        Check(client.Writes.Count == 1, "timeout never overlaps native write");
        bool failed = false; cloud.RequestLoad((ok, _) => failed = !ok, (_, _, _) => { });
        Check(failed && client.Reads == 1, "read blocked while native write unresolved");
        client.Complete(0, true);
        cloud.RequestLoad((_, _) => { }, (_, _, _) => { }); cloud.EnableUploads(); cloud.RequestSave(Data(2));
        Check(client.Writes.Count == 2, "late completion releases native lock for recheck");
        (client, cloud) = Cloud(); cloud.RequestSave(Data()); client.Account = "B"; cloud.Tick(); client.Complete(0, true);
        Check(!cloud.IsCloudSaveEnabled, "account change invalidates old completion");
        (client, cloud) = Cloud(); cloud.RequestSave(Data()); client.Complete(0, false, true);
        Time.realtimeSinceStartup = 100; cloud.RequestSave(Data(2)); cloud.Tick();
        Check(client.Writes.Count == 1 && !cloud.IsCloudSaveEnabled, "conflict blocks automatic overwrite");
        (client, cloud) = Cloud(); cloud.PrepareUpload = (_, _) => false; cloud.RequestSave(Data());
        Check(client.Writes.Count == 0, "checkpoint protection failure prevents native write");
        (client, cloud) = Cloud(); cloud.RequestSave(Data()); client.Complete(0, true); cloud.RequestSave(Data(seconds: 5));
        Time.realtimeSinceStartup = 5; cloud.Tick();
        Check(client.Writes.Count == 2, "timestamp-only update eventually sent");
    }
    /// <summary>격리 검사에 필요한 VerifySdkClient 동작을 수행한다.</summary>
    private static void VerifySdkClient()
    {
        var sdk = new GooglePlayGames.FakeSavedGames { Current = "A" };
        GooglePlayGames.PlayGamesPlatform.Instance.SavedGame = sdk;
        var client = new GooglePlayCloudSaveClient();
        int completed = 0;
        bool success = false;
        bool conflict = false;
        client.Write("A", "B", (ok, different) => { completed++; success = ok; conflict = different; }, () => true);
        Check(sdk.Opens == 1 && sdk.Reads == 1 && sdk.Commits == 1 && completed == 0, "native write keeps Open/Read/Commit protection");
        sdk.DelayedCommit(GooglePlayGames.BasicApi.SavedGame.SavedGameRequestStatus.Success, new());
        sdk.DelayedCommit(GooglePlayGames.BasicApi.SavedGame.SavedGameRequestStatus.Success, new());
        Check(completed == 1 && success, "duplicate native completion delivered once");
        completed = 0; sdk.Current = "other"; sdk.Commits = 0;
        client.Write("A", "B", (ok, different) => { completed++; conflict = different; }, () => true);
        Check(completed == 1 && conflict && sdk.Commits == 0, "change after lobby query blocks commit");
        completed = 0; sdk.Current = "B";
        client.Write("A", "B", (ok, different) => { completed++; success = ok; }, () => true);
        Check(completed == 1 && success && sdk.Commits == 0, "already-current payload avoids CommitUpdate");
        completed = 0; sdk.Conflict = true;
        client.Write("B", "C", (ok, different) => { completed++; conflict = different; }, () => true);
        Check(completed == 1 && conflict && sdk.Commits == 0, "SDK manual conflict prevents automatic overwrite");
        sdk.Conflict = false;
        foreach (string stage in new[] { "Open", "Read", "Commit" })
        {
            sdk.Current = "A"; sdk.ThrowStage = stage; completed = 0;
            client.Write("A", "B", (ok, different) => { completed++; success = ok; }, () => true);
            Check(completed == 1 && !success, "nested SDK " + stage + " exception completes failure");
        }
        sdk.ThrowStage = null; sdk.Current = "A"; completed = 0; sdk.Commits = 0;
        bool active = true;
        sdk.BeforeRead = () => active = false;
        client.Write("A", "B", (ok, different) => { completed++; success = ok; }, () => active);
        Check(completed == 1 && !success && sdk.Commits == 0, "account invalidation before commit releases native lock");
        sdk.BeforeRead = null; active = true; completed = 0;
        client.Write("A", "B", (ok, different) => { completed++; success = ok; }, () => active);
        active = false;
        sdk.DelayedCommit(GooglePlayGames.BasicApi.SavedGame.SavedGameRequestStatus.Success, new());
        Check(completed == 1, "native completion still delivered after invalidation");
        completed = 0; sdk.ThrowStage = "Read";
        client.Read((ok, json) => { completed++; success = ok; }, (_, _, _) => { }, () => true);
        Check(completed == 1 && !success, "read callback exception completes failure");
        int constructed = 0;
        SaveDiagnostics.Log((++constructed).ToString());
#if DEVELOPMENT_BUILD || UNITY_EDITOR
        Check(constructed == 1, "development diagnostics enabled");
#else
        Check(constructed == 0, "release diagnostics skip argument construction");
#endif
    }

}
internal sealed class FakeClient : ICloudSaveClient
{
    public string Account = "A"; // 격리 검사에서 사용하는 상태 또는 대체 데이터다.
    public string Json; // 격리 검사에서 사용하는 상태 또는 대체 데이터다.
    public bool ReadSuccess = true; // 격리 검사에서 사용하는 상태 또는 대체 데이터다.
    public int Reads; // 격리 검사에서 사용하는 상태 또는 대체 데이터다.
    public readonly List<(string expected, string json, Action<bool, bool> completed)> Writes = new();
    /// <summary>격리 검사에 필요한 Read 동작을 수행한다.</summary>
    public void Read(Action<bool, string> done, Action<string, string, Action<bool>> conflict, Func<bool> active)
    {
        Reads++;
        done(ReadSuccess, Json);
    }
    /// <summary>격리 검사에 필요한 Write 동작을 수행한다.</summary>
    public void Write(string expected, string json, Action<bool, bool> done, Func<bool> active) => Writes.Add((expected, json, done));
    /// <summary>격리 검사에 필요한 Complete 동작을 수행한다.</summary>
    public void Complete(int index, bool success, bool conflict = false)
    {
        if (success)
        {
            Json = Writes[index].json;
        }
        Writes[index].completed(success, conflict);
    }
}
