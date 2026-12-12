using System.Globalization;
using System.IO;
using UnityEditor.AssetImporters;
using UnityEngine;

[ScriptedImporter(2, "tsv")]
public sealed class RefinementTableImporter : ScriptedImporter
{
    private const string Header = "Level\tSuccessRate\tMaintainRate\tFailureRate"; // 재련 테이블의 열 순서다.

    /// <summary>재련 TSV를 확률 전용 설정으로 변환하고 다른 TSV는 일반 텍스트로 가져온다.</summary>
    public override void OnImportAsset(AssetImportContext context)
    {
        if (Path.GetFileName(context.assetPath) != "RefinementTable.tsv")
        {
            var text = new TextAsset(File.ReadAllText(context.assetPath));
            context.AddObjectToAsset("text", text);
            context.SetMainObject(text);
            return;
        }

        var config = ScriptableObject.CreateInstance<RefinementRateConfig>();
        context.AddObjectToAsset("refinement", config);
        context.SetMainObject(config);

        try
        {
            config.SetRates(ReadRates(context.assetPath));
        }
        catch (InvalidDataException exception)
        {
            context.LogImportError($"{context.assetPath} {exception.Message}");
        }
    }

    /// <summary>빈 행을 건너뛰고 최종 단계까지의 중복, 누락과 확률 합계를 확인한다.</summary>
    private static RefinementRates[] ReadRates(string path)
    {
        using var reader = new StreamReader(path);
        if (reader.ReadLine() != Header)
        {
            throw new InvalidDataException($"1행의 열 이름과 순서를 확인하세요. 필수 헤더는 {Header}입니다.");
        }

        var rates = new RefinementRates[RefinementRateConfig.MaxLevel + 1];
        var seen = new bool[rates.Length];
        int lineNumber = 1;
        string line;
        while ((line = reader.ReadLine()) != null)
        {
            lineNumber++;
            if (string.IsNullOrWhiteSpace(line))
            {
                continue;
            }

            string[] columns = line.Split('\t');
            if (columns.Length != 4 || !int.TryParse(columns[0], out int level) ||
                level < 0 || level > RefinementRateConfig.MaxLevel)
            {
                throw new InvalidDataException($"{lineNumber}행의 열 개수 또는 Level이 잘못되었습니다.");
            }
            if (seen[level])
            {
                throw new InvalidDataException($"{lineNumber}행의 +{level} 단계가 중복되었습니다.");
            }

            decimal success = ParseRate(columns[1], lineNumber, "SuccessRate");
            decimal maintain = ParseRate(columns[2], lineNumber, "MaintainRate");
            decimal failure = ParseRate(columns[3], lineNumber, "FailureRate");
            int expected = level == RefinementRateConfig.MaxLevel ? 0 : 100;
            if (success + maintain + failure != expected)
            {
                throw new InvalidDataException($"{lineNumber}행의 +{level} 확률 합계는 {expected}%여야 합니다.");
            }

            rates[level] = new RefinementRates((float)success, (float)maintain, (float)failure);
            seen[level] = true;
        }

        for (int level = 0; level < seen.Length; level++)
        {
            if (!seen[level])
            {
                throw new InvalidDataException($"+{level} 단계가 누락되었습니다.");
            }
        }
        return rates;
    }

    /// <summary>소수점 표기가 고정된 백분율을 읽고 허용 범위를 확인한다.</summary>
    private static decimal ParseRate(string value, int lineNumber, string column)
    {
        if (!decimal.TryParse(value.Trim(), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out decimal rate) ||
            rate < 0 || rate > 100)
        {
            throw new InvalidDataException($"{lineNumber}행 {column}에 0~100 사이의 숫자를 입력하세요.");
        }
        return rate;
    }
}
