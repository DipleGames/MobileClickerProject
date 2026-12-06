using System;
using System.IO;
using UnityEngine;

/// <summary>계정별 로컬 저장과 복구, 동기화 기준을 관리한다.</summary>
public class LocalSaveService
{
    private readonly string _savePath; // 계정별 저장 파일 경로다.
    private string _lastJson; // 마지막으로 읽거나 기록한 JSON이다.
    private CloudSaveCheckpoint _checkpoint; // 캐시한 동기화 기준이다.
    private bool _checkpointLoaded; // 기준 파일의 중복 읽기를 방지한다.
    public string SavePath => _savePath;
    public bool WasRecovered { get; private set; }

    /// <summary>계정별 로컬 저장과 복구, 동기화 기준을 관리한다.</summary>
    public LocalSaveService(string savePath)
    {
        _savePath = savePath;
    }

    /// <summary>파일 부재와 읽기 실패를 구분한다.</summary>
    public SaveData Load()
    {
        if (!TryLoad(out SaveData data))
        {
            throw new InvalidDataException("로컬 저장을 안전하게 읽지 못했습니다.");
        }
        return data ?? new SaveData();
    }

    /// <summary>한 번의 읽기로 검증과 복구를 수행한다.</summary>
    public bool TryLoad(out SaveData data)
    {
        data = null;
        try
        {
            if (TryReadFile(_savePath, out data, out string json))
            {
                _lastJson = json;
                return true;
            }
            string[] candidates = { _savePath + ".tmp", _savePath + ".bak" };
            foreach (string candidate in candidates)
            {
                if (TryReadFile(candidate, out data, out json))
                {
                    InvalidateCheckpoint();
                    PreserveCorruptFile();
                    File.Copy(candidate, _savePath, true);
                    WasRecovered = true;
                    _lastJson = json;
                    SaveDiagnostics.Warn("로컬 저장을 복구했습니다. 자동 업로드는 제한됩니다.");
                    return true;
                }
            }
            if (File.Exists(_savePath))
            {
                InvalidateCheckpoint();
                PreserveCorruptFile();
                File.Delete(_savePath);
                WasRecovered = true;
            }
            data = null;
            return true;
        }
        catch (Exception exception)
        {
            data = null;
            SaveDiagnostics.Warn($"로컬 저장 읽기 실패: {exception.Message}");
            return false;
        }
    }

    /// <summary>기존 호출부의 데이터를 직렬화해 저장한다.</summary>
    public void Save(SaveData data)
    {
        SaveJson(SaveDataComparison.Serialize(data));
    }

    /// <summary>JSON을 공유하고 완전히 같은 파일 기록은 생략한다.</summary>
    public void SaveJson(string json)
    {
        SaveDiagnostics.Count(SaveDiagnostics.Metric.LocalRequest);
        if (_lastJson == json && File.Exists(_savePath))
        {
            SaveDiagnostics.Count(SaveDiagnostics.Metric.Merged);
            return;
        }
        SaveFileStorage.Write(_savePath, json);
        _lastJson = json;
        SaveDiagnostics.Count(SaveDiagnostics.Metric.LocalWrite);
    }

    /// <summary>교체 전 파일을 별도 이력에 보존한다.</summary>
    public void Archive()
    {
        if (File.Exists(_savePath))
        {
            string historyPath = _savePath + ".history/" + DateTime.UtcNow.ToString("yyyyMMddHHmmssfff") + "_" + Guid.NewGuid().ToString("N") + ".json";
            SaveFileStorage.Write(historyPath, File.ReadAllText(_savePath));
        }
    }

    /// <summary>클라우드 교체 전 조회 원문을 계정별 이력에 보존한다.</summary>
    public void ArchiveCloudSnapshot(string json)
    {
        if (json != null)
        {
            string historyPath = _savePath + ".history/cloud_" + DateTime.UtcNow.ToString("yyyyMMddHHmmssfff") + "_" + Guid.NewGuid().ToString("N") + ".json";
            SaveFileStorage.Write(historyPath, json);
        }
    }

    /// <summary>조회나 사용자 선택으로 채택한 비교 기준을 기록한다.</summary>
    public void RecordCloudSnapshot(SaveData data)
    {
        RecordCloudSnapshot(SaveDataComparison.GetContentHash(data));
    }

    /// <summary>조회나 사용자 선택으로 채택한 비교 기준을 기록한다.</summary>
    public void RecordCloudSnapshot(string contentHash)
    {
        WriteCheckpoint(new CloudSaveCheckpoint { contentHash = contentHash, hashFormat = SaveDataComparison.HashFormat });
        WasRecovered = false;
    }

    /// <summary>지원하는 기준과 미확인 업로드 여부를 반환한다.</summary>
    public bool TryGetCheckpoint(out string contentHash, out bool hasUnobservedUpload)
    {
        ReadCheckpoint();
        contentHash = _checkpoint?.contentHash;
        hasUnobservedUpload = !string.IsNullOrEmpty(_checkpoint?.pendingContentHash);
        return _checkpoint != null && _checkpoint.hashFormat == SaveDataComparison.HashFormat &&
            (contentHash == string.Empty || SaveDataComparison.IsValidHash(contentHash)) &&
            (!hasUnobservedUpload || SaveDataComparison.IsValidHash(_checkpoint.pendingContentHash));
    }

    /// <summary>네이티브 호출 전에 요청 의도를 기록한다.</summary>
    public void RecordUploadIntent(string contentHash)
    {
        ReadCheckpoint();
        WriteCheckpoint(new CloudSaveCheckpoint
        {
            contentHash = _checkpoint?.contentHash,
            hashFormat = _checkpoint?.hashFormat ?? 0,
            pendingContentHash = contentHash
        });
    }

    /// <summary>기준 미상과 미확인 업로드를 보수적으로 처리한다.</summary>
    public bool HasPendingChanges(SaveData data)
    {
        return data != null && (!TryGetCheckpoint(out string hash, out bool pending) || pending || hash != SaveDataComparison.GetContentHash(data));
    }

    /// <summary>파일을 검사하고 복구 실패를 호출자에게 알린다.</summary>
    public void RecoverSaveFile()
    {
        if (!TryLoad(out _))
        {
            throw new IOException("저장 복구 검사 실패");
        }
    }

    /// <summary>저장과 비교 기준을 함께 삭제한다.</summary>
    public void DeleteSave()
    {
        string[] paths = { _savePath, _savePath + ".tmp", _savePath + ".bak", _savePath + ".sync", _savePath + ".sync.tmp", _savePath + ".sync.bak" };
        foreach (string path in paths)
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
        _lastJson = null;
        _checkpoint = null;
        _checkpointLoaded = true;
        WasRecovered = true;
    }

    /// <summary>본 파일의 존재를 확인한다.</summary>
    public bool HasSaveData()
    {
        return File.Exists(_savePath);
    }

    /// <summary>교체 전 손상 파일을 보존한다.</summary>
    private void PreserveCorruptFile()
    {
        if (File.Exists(_savePath))
        {
            File.Copy(_savePath, _savePath + ".corrupt", true);
        }
    }

    /// <summary>한 번 읽은 JSON의 구문과 진행 데이터를 검증한다.</summary>
    private static bool TryReadFile(string path, out SaveData data, out string json)
    {
        data = null;
        json = null;
        if (!File.Exists(path))
        {
            return false;
        }
        json = File.ReadAllText(path);
        return SaveDataComparison.TryRead(json, out data);
    }

    /// <summary>기준 파일의 중복 읽기를 방지한다.</summary>
    private void ReadCheckpoint()
    {
        if (_checkpointLoaded)
        {
            return;
        }
        try
        {
            string path = _savePath + ".sync";
            _checkpoint = File.Exists(path) ? JsonUtility.FromJson<CloudSaveCheckpoint>(File.ReadAllText(path)) : null;
        }
        catch (Exception exception)
        {
            SaveDiagnostics.Warn($"동기화 기준 읽기 실패: {exception.Message}");
            _checkpoint = null;
        }
        _checkpointLoaded = true;
    }

    /// <summary>변경된 기준만 원자적 기록 경로로 저장한다.</summary>
    private void WriteCheckpoint(CloudSaveCheckpoint checkpoint)
    {
        ReadCheckpoint();
        if (_checkpoint != null && _checkpoint.contentHash == checkpoint.contentHash &&
            _checkpoint.hashFormat == checkpoint.hashFormat && _checkpoint.pendingContentHash == checkpoint.pendingContentHash)
        {
            return;
        }
        SaveFileStorage.Write(_savePath + ".sync", JsonUtility.ToJson(checkpoint));
        _checkpoint = checkpoint;
    }

    /// <summary>복구 전에 과거 비교 기준을 무효화한다.</summary>
    private void InvalidateCheckpoint()
    {
        WriteCheckpoint(new CloudSaveCheckpoint());
    }
}
