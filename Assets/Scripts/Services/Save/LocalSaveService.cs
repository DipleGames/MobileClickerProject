using System;
using System.IO;
using UnityEngine;

/// <summary>
/// 로컬 JSON 저장 파일의 기록, 복구, 삭제를 담당한다.
/// </summary>
public class LocalSaveService
{
    private readonly string _savePath; // 로컬 저장 파일 경로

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
        string json = JsonUtility.ToJson(saveData, true);
        string temporaryPath = _savePath + ".tmp";
        string backupPath = _savePath + ".bak";
        Directory.CreateDirectory(Path.GetDirectoryName(_savePath));

        using (FileStream stream = new FileStream(temporaryPath, FileMode.Create, FileAccess.Write, FileShare.None))
        using (StreamWriter writer = new StreamWriter(stream, new System.Text.UTF8Encoding(false)))
        {
            writer.Write(json);
            writer.Flush();
            stream.Flush(true);
        }

        if (File.Exists(_savePath))
        {
            ReplaceSaveFile(temporaryPath, backupPath);
        }
        else
        {
            File.Move(temporaryPath, _savePath);
        }

        Debug.Log($"저장완료 {_savePath}");
    }

    /// <summary>
    /// 파일 교체 기능을 지원하지 않는 환경에서 백업을 보존하며 저장 파일을 교체한다.
    /// </summary>
    private void ReplaceSaveFile(string temporaryPath, string backupPath)
    {
        try
        {
            File.Replace(temporaryPath, _savePath, backupPath);
        }
        catch (PlatformNotSupportedException)
        {
            ReplaceSaveFileWithBackup(temporaryPath, backupPath);
        }
        catch (NotSupportedException)
        {
            ReplaceSaveFileWithBackup(temporaryPath, backupPath);
        }
        catch (IOException)
        {
            ReplaceSaveFileWithBackup(temporaryPath, backupPath);
        }
    }

    /// <summary>
    /// 파일 교체를 지원하지 않는 환경에서 백업 후 저장 파일을 교체한다.
    /// </summary>
    private void ReplaceSaveFileWithBackup(string temporaryPath, string backupPath)
    {
        File.Copy(_savePath, backupPath, true);
        File.Delete(_savePath);
        File.Move(temporaryPath, _savePath);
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
