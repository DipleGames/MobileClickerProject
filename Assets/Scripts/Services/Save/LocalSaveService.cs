using System;
using System.IO;
using UnityEngine;

/// <summary>
/// 로컬 JSON 저장 파일의 기록, 복구, 삭제를 담당한다.
/// </summary>
public class LocalSaveService
{
    private readonly string _savePath; // 로컬 저장 파일 경로

    public string SavePath => _savePath;

    /// <summary>
    /// 로컬 저장 파일 경로를 지정해 저장 서비스를 만든다.
    /// </summary>
    public LocalSaveService(string savePath)
    {
        _savePath = savePath;
    }

    /// <summary>
    /// 복구 검사를 마친 로컬 파일을 저장 데이터로 읽는다.
    /// </summary>
    public SaveData Load()
    {
        RecoverSaveFile();
        if (!File.Exists(_savePath))
        {
            return new SaveData();
        }

        try
        {
            return JsonUtility.FromJson<SaveData>(File.ReadAllText(_savePath)) ?? new SaveData();
        }
        catch (Exception exception)
        {
            Debug.LogError($"저장 데이터를 불러오지 못했습니다: {_savePath} ({exception.Message})");
            return new SaveData();
        }
    }

    /// <summary>
    /// 저장 데이터를 임시 파일에 기록한 뒤 본 파일로 교체한다.
    /// </summary>
    public void Save(SaveData saveData)
    {
        SaveFileStorage.Write(_savePath, JsonUtility.ToJson(saveData, true));
        //Debug.Log($"로컬 백업 저장 완료: {_savePath}");
    }

    /// <summary>
    /// 교체할 진행을 별도 파일로 보존해 복구할 수 있게 한다.
    /// </summary>
    public void Archive()
    {
        RecoverSaveFile();
        if (HasSaveData())
        {
            string historyPath = _savePath + ".history/" + DateTime.UtcNow.ToString("yyyyMMddHHmmssfff") + "_" + Guid.NewGuid().ToString("N") + ".json";
            SaveFileStorage.Write(historyPath, File.ReadAllText(_savePath));
        }
    }

    /// <summary>
    /// 마지막으로 확인하거나 저장한 클라우드 진행의 비교 기준을 기록한다.
    /// </summary>
    public void RecordCloudSnapshot(SaveData data)
    {
        CloudSaveCheckpoint checkpoint = new CloudSaveCheckpoint
        {
            contentHash = SaveDataComparison.GetContentHash(data)
        };
        SaveFileStorage.Write(_savePath + ".sync", JsonUtility.ToJson(checkpoint));
    }

    /// <summary>
    /// 로컬 진행이 마지막 클라우드 확인 이후 변경되었는지 검사한다.
    /// </summary>
    public bool HasPendingChanges(SaveData data)
    {
        if (data == null)
        {
            return false;
        }
        string checkpointPath = _savePath + ".sync";
        try
        {
            if (File.Exists(checkpointPath))
            {
                CloudSaveCheckpoint checkpoint = JsonUtility.FromJson<CloudSaveCheckpoint>(File.ReadAllText(checkpointPath));
                if (checkpoint != null && checkpoint.contentHash != null)
                {
                    return checkpoint.contentHash != SaveDataComparison.GetContentHash(data);
                }
            }
        }
        catch (Exception exception)
        {
            Debug.LogWarning($"클라우드 동기화 기준을 읽지 못했습니다: {exception.Message}");
        }
        return true;
    }

    /// <summary>
    /// 본 저장 파일이 손상된 경우 유효한 임시 파일 또는 백업에서 복구한다.
    /// </summary>
    public void RecoverSaveFile()
    {
        string temporaryPath = _savePath + ".tmp";
        string backupPath = _savePath + ".bak";
        string corruptPath = _savePath + ".corrupt";

        if (IsValidSaveFile(_savePath))
        {
            return;
        }

        if (IsValidSaveFile(temporaryPath))
        {
            File.Copy(temporaryPath, _savePath, true);
            Debug.LogWarning($"저장 파일이 없어 임시 저장 파일에서 복구했습니다: {_savePath}");
            return;
        }

        if (IsValidSaveFile(backupPath))
        {
            File.Copy(backupPath, _savePath, true);
            Debug.LogWarning($"저장 파일이 손상되어 백업에서 복구했습니다: {_savePath}");
            return;
        }

        if (File.Exists(_savePath))
        {
            File.Copy(_savePath, corruptPath, true);
            File.Delete(_savePath);
            Debug.LogError($"복구할 수 없는 저장 파일을 보존했습니다: {corruptPath}");
        }
    }

    /// <summary>
    /// 파일을 읽고 저장 데이터로 역직렬화할 수 있는지 확인한다.
    /// </summary>
    private bool IsValidSaveFile(string path)
    {
        if (!File.Exists(path))
        {
            return false;
        }

        try
        {
            string json = File.ReadAllText(path);
            string trimmedJson = json.Trim();
            if (trimmedJson.Length < 2 || trimmedJson[0] != '{' || trimmedJson[trimmedJson.Length - 1] != '}')
            {
                return false;
            }

            return JsonUtility.FromJson<SaveData>(trimmedJson) != null;
        }
        catch (Exception exception)
        {
            Debug.LogWarning($"저장 파일을 읽을 수 없습니다: {path} ({exception.Message})");
            return false;
        }
    }

    /// <summary>
    /// 본 저장 파일과 복구용 임시 파일 및 백업을 삭제한다.
    /// </summary>
    public void DeleteSave()
    {
        string[] savePaths = { _savePath, _savePath + ".tmp", _savePath + ".bak" };
        foreach (string path in savePaths)
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }

        Debug.Log("저장 데이터를 삭제했습니다.");
    }

    /// <summary>
    /// 본 저장 파일이 존재하는지 반환한다.
    /// </summary>
    public bool HasSaveData()
    {
        return File.Exists(_savePath);
    }
}
