using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;

/// <summary>
/// 계정별 로컬 백업 경로와 기존 공용 저장의 최초 연결을 관리한다.
/// </summary>
public sealed class SaveProfileService
{
    private readonly string _rootPath; // 앱의 저장 루트 경로

    public LocalSaveService LegacyBackup { get; }

    /// <summary>
    /// 기존 공용 저장은 보존하고 계정별 저장 루트를 준비한다.
    /// </summary>
    public SaveProfileService(string rootPath)
    {
        _rootPath = rootPath;
        LegacyBackup = new LocalSaveService(Path.Combine(rootPath, "save.json"));
    }

    /// <summary>
    /// 계정 식별자를 파일 이름에 직접 노출하지 않는 전용 백업 서비스를 만든다.
    /// </summary>
    public LocalSaveService Open(string playerId)
    {
        string key = string.IsNullOrEmpty(playerId) ? "guest" : GetAccountKey(playerId);
        return new LocalSaveService(Path.Combine(_rootPath, "Profiles", key, "save.json"));
    }

    /// <summary>
    /// 공용 저장이 아직 연결되지 않았거나 같은 계정에 연결됐는지 확인한다.
    /// </summary>
    public bool CanRestoreLegacy(string playerId)
    {
        if (string.IsNullOrEmpty(playerId))
        {
            return false;
        }
        LegacyBackup.RecoverSaveFile();
        string claimPath = Path.Combine(_rootPath, "Profiles", "legacy-owner");
        foreach (string path in new[] { claimPath, claimPath + ".tmp", claimPath + ".bak" })
        {
            if (File.Exists(path) && File.ReadAllText(path) != GetAccountKey(playerId))
            {
                return false;
            }
        }
        return LegacyBackup.HasSaveData();
    }

    /// <summary>
    /// 사용자가 선택한 계정에만 공용 백업을 연결하고 원본은 보존한다.
    /// </summary>
    public SaveData ClaimLegacy(string playerId)
    {
        if (!CanRestoreLegacy(playerId))
        {
            throw new InvalidOperationException("기존 백업을 이 계정에 연결할 수 없습니다.");
        }
        SaveData data = LegacyBackup.Load();
        if (!SaveDataComparison.TryRead(UnityEngine.JsonUtility.ToJson(data), out _))
        {
            throw new InvalidDataException("기존 백업의 진행 데이터를 읽을 수 없습니다.");
        }
        SaveFileStorage.Write(Path.Combine(_rootPath, "Profiles", "legacy-owner"), GetAccountKey(playerId));
        return data;
    }

    /// <summary>
    /// 계정마다 충돌하지 않는 저장 폴더 이름을 만든다.
    /// </summary>
    private static string GetAccountKey(string playerId)
    {
        using (SHA256 algorithm = SHA256.Create())
        {
            return BitConverter.ToString(algorithm.ComputeHash(Encoding.UTF8.GetBytes(playerId))).Replace("-", string.Empty);
        }
    }
}
