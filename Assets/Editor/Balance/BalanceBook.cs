using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

internal enum BalancePage
{
    Quick, Hero, Spirit, Skills, Monsters, Gold, Rebirth, Refinement, Awakening, Artifacts, Buffs
}

internal enum BalanceUnit
{
    Number, Growth, Ratio, Percent, Multiplier, Seconds, Stage, Level, Points
}

/// <summary>인스펙터의 직렬화 단위와 편집기에 표시할 수치를 연결한다.</summary>
internal sealed class BalanceField
{
    public readonly BalanceRow Row; // 상세 화면에서 이 값을 소유하는 행이다.
    public readonly string Path; // 원본과 복사본에서 동일하게 사용하는 직렬화 경로다.
    public readonly string Label; // 열 제목이다.
    public readonly BalanceUnit Unit; // 표시 단위와 배율 변환 방식이다.
    public readonly double Original; // 창을 열었을 때의 표시 수치다.
    public readonly bool Integer; // 소수 입력을 허용하지 않는 설정이다.
    private readonly double _minimum; // 표시 단위 기준 최솟값이다.
    private readonly double _maximum; // 표시 단위 기준 최댓값이다.

    public double Value { get; private set; }
    public bool Changed => Value != Original;
    public bool Valid => Value >= _minimum && Value <= _maximum && (!Integer || Value == Math.Truncate(Value));
    public string Range => $"{_minimum:G6} ~ {_maximum:G6}";
    public string Suffix => Unit switch
    {
        BalanceUnit.Growth or BalanceUnit.Ratio or BalanceUnit.Percent => "%",
        BalanceUnit.Multiplier => "배",
        BalanceUnit.Seconds => "초",
        BalanceUnit.Stage => "층",
        BalanceUnit.Level => " Lv",
        BalanceUnit.Points => "%p",
        _ => ""
    };

    /// <summary>일반 배율은 증가율로, 소수 비율은 백분율로 바꿔 첫 입력값을 준비한다.</summary>
    public BalanceField(BalanceRow row, string path, string label, BalanceUnit unit, double min, double max)
    {
        Row = row;
        Path = path;
        Label = label;
        Unit = unit;
        using var serialized = new SerializedObject(row.Source);
        var property = serialized.FindProperty(path) ?? throw new InvalidOperationException($"{row.Source.name} / {path}");
        Integer = property.propertyType == SerializedPropertyType.Integer;
        _minimum = min;
        _maximum = Integer ? Math.Min(max, int.MaxValue) : max;
        double raw = Integer ? property.intValue : property.doubleValue;
        double display = unit switch
        {
            BalanceUnit.Growth => (raw - 1d) * 100d,
            BalanceUnit.Ratio or BalanceUnit.Points => raw * 100d,
            _ => raw
        };
        Original = Value = Math.Round(display, property.type == "float" ? 6 : 12);
    }

    /// <summary>잘못 입력한 값은 칸에만 표시하고 정상 수치만 미리보기 복사본에 쓴다.</summary>
    public void SetValue(double value)
    {
        Value = value;
        if (!Valid)
        {
            return;
        }

        using var serialized = new SerializedObject(Row.Draft);
        if (Changed)
        {
            WriteValue(serialized);
        }
        else
        {
            using var source = new SerializedObject(Row.Source);
            serialized.CopyFromSerializedProperty(source.FindProperty(Path));
        }
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    /// <summary>편집한 항목 하나만 게임의 저장 단위로 되돌린다.</summary>
    public void WriteValue(SerializedObject serialized)
    {
        var property = serialized.FindProperty(Path);
        if (Integer)
        {
            property.intValue = (int)Value;
            return;
        }
        property.doubleValue = Unit switch
        {
            BalanceUnit.Growth => 1d + Value / 100d,
            BalanceUnit.Ratio or BalanceUnit.Points => Value / 100d,
            _ => Value
        };
    }
}

/// <summary>한 표의 한 행에 함께 표시하고 복원할 항목들이다.</summary>
internal sealed class BalanceRow
{
    public readonly BalancePage Page; // 상세 탭이다.
    public readonly string Group; // 같은 열을 공유하는 표의 제목이다.
    public readonly string Name; // 대상 능력치나 콘텐츠 이름이다.
    public readonly Texture Icon; // 게임의 아이콘이다.
    public readonly ScriptableObject Source; // 적용 대상 원본이다.
    public readonly ScriptableObject Draft; // 게임 공식을 호출할 임시 설정이다.
    public readonly List<BalanceField> Fields = new(); // 표시할 열 순서다.
    public string Note; // 핵심 배율의 적용 기준이나 유물 효과다.

    /// <summary>원본과 편집용 복사본을 한 쌍으로 연결한다.</summary>
    public BalanceRow(BalancePage page, string group, string name, Texture icon, ScriptableObject source, ScriptableObject draft)
    {
        Page = page;
        Group = group;
        Name = name;
        Icon = icon;
        Source = source;
        Draft = draft;
    }

    /// <summary>표시 단위와 허용 범위를 지정해 편집할 열을 추가한다.</summary>
    public BalanceField Add(string path, string label, BalanceUnit unit = BalanceUnit.Number, double min = 0, double max = 1e30)
    {
        var field = new BalanceField(this, path, label, unit, min, max);
        Fields.Add(field);
        return field;
    }
}

/// <summary>창이 열린 동안 설정별 복사본을 공유하고 검토를 마친 변경만 한 번에 기록한다.</summary>
internal sealed partial class BalanceBook : IDisposable
{
    public readonly List<BalanceRow> Rows = new(); // 탭과 그룹 순서대로 구성한 표다.
    public readonly List<BalanceField> Fields = new(); // 핵심 배율을 중복 집계하지 않는 전체 항목이다.
    private readonly Dictionary<ScriptableObject, ScriptableObject> _drafts = new(); // 에셋마다 한 번만 복사한다.
    private readonly Dictionary<ScriptableObject, string> _snapshots = new(); // 외부 편집과의 충돌을 검사할 원본이다.

    /// <summary>같은 설정을 여러 탭에서 편집해도 하나의 미리보기에 반영한다.</summary>
    private BalanceRow AddRow(BalancePage page, string group, string name, ScriptableObject source, Texture icon = null)
    {
        if (!_drafts.TryGetValue(source, out var draft))
        {
            draft = Object.Instantiate(source);
            draft.hideFlags = HideFlags.HideAndDontSave;
            _drafts.Add(source, draft);
            _snapshots.Add(source, EditorJsonUtility.ToJson(source));
        }
        var row = new BalanceRow(page, group, name, icon, source, draft);
        Rows.Add(row);
        return row;
    }

    /// <summary>숫자 범위와 서로 의존하는 시작값·종료값을 확인한다.</summary>
    public string GetError()
    {
        foreach (var field in Fields)
        {
            if (!field.Valid)
            {
                return $"{field.Row.Name} · {field.Label}  허용 범위 {field.Range}";
            }
        }
        foreach (var row in Rows)
        {
            if (row.Fields[0].Path is "baseChance" or "baseProb" && row.Fields[0].Value > row.Fields[1].Value)
            {
                return $"{row.Name} 시작 확률이 최대 확률을 넘습니다.";
            }
            if (row.Draft is SpiritAttackIntervalConfig interval && interval.baseInterval < interval.minimumInterval)
            {
                return "최소 공격 간격이 시작 간격보다 깁니다.";
            }
        }
        return null;
    }

    /// <summary>변경된 원본을 모두 확인한 후 해당 필드만 쓰고 Unity 실행 취소 한 단계로 묶는다.</summary>
    public void Apply()
    {
        string error = GetError();
        if (error != null || EditorApplication.isPlayingOrWillChangePlaymode)
        {
            throw new InvalidOperationException(error ?? "플레이 모드를 종료한 다음 적용해 주세요.");
        }

        var changes = Fields.Where(f => f.Changed).GroupBy(f => f.Row.Source).ToArray();
        foreach (var group in changes)
        {
            var asset = group.Key;
            if (!asset || !AssetDatabase.IsOpenForEdit(asset) || EditorJsonUtility.ToJson(asset) != _snapshots[asset])
            {
                throw new InvalidOperationException($"{group.First().Row.Name} 원본이 바뀌었거나 쓰기 잠금 상태입니다. 새로고침 후 다시 편집해 주세요.");
            }
        }

        Undo.IncrementCurrentGroup();
        int undoGroup = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("성장 밸런스 변경");
        foreach (var group in changes)
        {
            using var serialized = new SerializedObject(group.Key);
            foreach (var field in group)
            {
                field.WriteValue(serialized);
            }
            if (group.Key is BuffConfig buff && group.Any(f => f.Path == nameof(BuffConfig.multiplier)))
            {
                UpdateBuffDescription(serialized, buff.buffType);
            }
            serialized.ApplyModifiedProperties();
        }
        Undo.FlushUndoRecordObjects();
        Undo.CollapseUndoOperations(undoGroup);
        Undo.IncrementCurrentGroup();
        foreach (var group in changes)
        {
            AssetDatabase.SaveAssetIfDirty(group.Key);
        }
    }

    /// <summary>축복 카드의 기존 효과명은 유지하고 끝에 붙은 배율 또는 쿨타임 증감률만 갱신한다.</summary>
    private static void UpdateBuffDescription(SerializedObject serialized, BuffType type)
    {
        var description = serialized.FindProperty(nameof(BuffConfig.description));
        double multiplier = serialized.FindProperty(nameof(BuffConfig.multiplier)).floatValue;
        string suffix = type == BuffType.SkillCooldown
            ? $"{(multiplier - 1) * 100:+0.##;-0.##;0}%"
            : $"×{multiplier:G7}";
        description.stringValue = Regex.Replace(description.stringValue, @"(?:×[\d.,Ee+\-]+|[+\-]?[\d.,]+%)$", suffix);
    }

    /// <summary>창을 닫거나 다시 불러올 때 미리보기 전용 객체를 해제한다.</summary>
    public void Dispose()
    {
        foreach (var draft in _drafts.Values)
        {
            Object.DestroyImmediate(draft);
        }
        _drafts.Clear();
    }
}
