using System.IO;
using System.Text;

/// <summary>
/// 저장 파일을 임시 파일과 백업을 거쳐 교체한다.
/// </summary>
internal static class SaveFileStorage
{
    /// <summary>
    /// 쓰기가 끝난 파일로 교체하고 이전 파일을 백업에 남긴다.
    /// </summary>
    public static void Write(string path, string contents)
    {
        long started = SaveDiagnostics.BeginSample(SaveDiagnostics.Metric.FileWrite);
        try
        {
            WriteFile(path, contents);
        }
        finally
        {
            SaveDiagnostics.EndSample(SaveDiagnostics.Metric.FileWrite, started);
        }
    }

    /// <summary>디스크 Flush와 기존 백업 교체 경로를 그대로 유지한다.</summary>
    private static void WriteFile(string path, string contents)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        string temporaryPath = path + ".tmp";
        using (FileStream stream = new FileStream(temporaryPath, FileMode.Create, FileAccess.Write, FileShare.None))
        using (StreamWriter writer = new StreamWriter(stream, new UTF8Encoding(false)))
        {
            writer.Write(contents);
            writer.Flush();
            stream.Flush(true);
        }
        if (!File.Exists(path))
        {
            File.Move(temporaryPath, path);
            return;
        }
        try
        {
            File.Replace(temporaryPath, path, path + ".bak");
        }
        catch (System.NotSupportedException)
        {
            ReplaceWithBackup(path, temporaryPath);
        }
        catch (IOException)
        {
            ReplaceWithBackup(path, temporaryPath);
        }
    }

    /// <summary>
    /// 파일 교체를 지원하지 않는 환경에서는 복사한 백업을 남긴 뒤 이동한다.
    /// </summary>
    private static void ReplaceWithBackup(string path, string temporaryPath)
    {
        File.Copy(path, path + ".bak", true);
        File.Delete(path);
        File.Move(temporaryPath, path);
    }
}
