using System;
using System.IO;
using UnityEngine;

/// <summary>계정별 로컬 저장과 복구, 동기화 기준을 관리한다.</summary>
public class LocalSaveService
{
    private readonly string _savePath; // 계정별 저장 파일 경로다.
    private string _lastJson; // 마지막으로 읽거나 기록한 JSON이다.
    public string SavePath => _savePath;
    internal string LastJson => _lastJson;
    public bool WasRecovered { get; private set; }

    /// <summary>계정별 로컬 저장과 복구, 동기화 기준을 관리한다.</summary>
    public LocalSaveService(string savePath)
    {
        _savePath = savePath;
    }

    /// <summary>백업을 복구하거나 저장 상태를 갱신하지 않고 현재 파일의 최고 스테이지만 읽는다.</summary>
    public int? ReadHighestStage()
    {
        try
        {
            return TryReadFile(_savePath, out SaveData data, out _) ? data.GetHighestReachedStage() : null;
        }
        catch (Exception exception) when (exception is IOException || exception is InvalidDataException || exception is UnauthorizedAccessException)
        {
            SaveDiagnostics.Warn("최고 스테이지를 읽을 수 없습니다. " + exception.Message);
            return null;
        }
    }

    /// <summary>파일 부재와 읽기 실패를 구분하며 공용 백업 원문은 변경하지 않는다.</summary>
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
                    PreserveCorruptFile();
                    File.Copy(candidate, _savePath, true);
                    WasRecovered = true;
                    _lastJson = json;
                    SaveDiagnostics.Warn("로컬 저장을 복구했습니다. 자동 업로드는 제한됩니다.");
                    return true;
                }
            }
            data = null;
            // 복구할 수 없는 저장본을 신규 게임으로 간주하지 않는다.
            return !File.Exists(_savePath) && !File.Exists(candidates[0]) && !File.Exists(candidates[1]);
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

    /// <summary>파일을 검사하고 복구 실패를 호출자에게 알린다.</summary>
    public void RecoverSaveFile()
    {
        if (!TryLoad(out _))
        {
            throw new IOException("저장 복구 검사 실패");
        }
    }

    /// <summary>현재 계정의 저장 파일과 복구 후보, 클라우드 확인 기록을 함께 삭제한다.</summary>
    public void DeleteSave()
    {
        string[] paths =
        {
            _savePath, _savePath + ".tmp", _savePath + ".bak",
            _savePath + ".sync", _savePath + ".sync.tmp", _savePath + ".sync.bak",
            _savePath + ".cloud", _savePath + ".cloud.tmp", _savePath + ".cloud.bak"
        };
        foreach (string path in paths)
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
        _lastJson = null;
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
        bool valid = SaveDataMigration.TryRead(json, out data, out bool protectOriginal);
        if (protectOriginal)
        {
            throw new InvalidDataException("지원하지 않는 버전이거나 변환에 실패한 저장본을 보존합니다.");
        }
        return valid;
    }

}
