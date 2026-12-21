using System;
using System.IO;

/// <summary>계정별로 마지막에 조회하거나 SDK가 접수한 저장본을 기록한다. 미전송 원문은 save.json에 있다.</summary>
internal sealed class CloudSaveReceipt
{
    private readonly string _path; // 공용 백업과 구분하는 계정별 확인 기록 경로
    private bool _dirty; // 마지막 파일 기록 이후 SDK가 더 최근 진행을 접수했는지 여부
    private string _savedAt; // 같은 진행 번호에서 갱신된 복귀 보상 기준 시각

    public string HistoryKey { get; private set; }

    /// <summary>이전 실행에서 확인한 기준을 읽는다. 기준을 읽지 못해도 실제 저장본은 그대로 비교한다.</summary>
    public CloudSaveReceipt(string savePath)
    {
        _path = savePath + ".cloud";
        try
        {
            if (!File.Exists(_path))
            {
                return;
            }

            string[] lines = File.ReadAllLines(_path);
            if (lines.Length == 2 && SaveDataComparison.TryReadHistoryKey(lines[0], out _) &&
                DateTimeOffset.TryParse(lines[1], out _))
            {
                HistoryKey = lines[0];
                _savedAt = lines[1];
            }
        }
        catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException)
        {
            SaveDiagnostics.Warn($"클라우드 확인 기록 읽기 실패: {exception.Message}");
        }
    }

    /// <summary>로컬 진행과 저장 시각이 모두 마지막 확인 기록과 일치하는지 반환한다.</summary>
    public bool Matches(string historyKey, string savedAt)
    {
        return HistoryKey == historyKey && _savedAt == savedAt;
    }

    /// <summary>확인한 저장본만 기록한다. 전송 중 새로 저장된 로컬 진행은 다음 비교 대상으로 남는다.</summary>
    public void Record(string historyKey, string savedAt)
    {
        if (Matches(historyKey, savedAt))
        {
            return;
        }

        HistoryKey = historyKey;
        _savedAt = savedAt;
        _dirty = true;
    }

    /// <summary>연속된 접수 결과는 최신 기록 하나로 모아 디스크에 남긴다.</summary>
    public void Flush()
    {
        if (!_dirty)
        {
            return;
        }
        try
        {
            SaveFileStorage.Write(_path, HistoryKey + "\n" + _savedAt);
            _dirty = false;
        }
        catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException)
        {
            SaveDiagnostics.Warn($"클라우드 확인 기록 쓰기 실패: {exception.Message}");
        }
    }
}
