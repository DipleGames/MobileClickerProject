using System;
using System.Linq;
using BreakInfinity;
using UnityEditor;
using UnityEngine;

public sealed partial class BalanceEditorWindow
{
    private int _limit = 100; // 비교할 마지막 레벨 또는 층이다.
    private bool _alternate; // 비용이나 특수 전투 등 두 번째 곡선을 선택한 상태다.
    private static readonly Color OriginalLine = new Color32(147, 168, 246, 255); // 현재 설정의 그래프 색이다.

    /// <summary>선택한 상세 행의 성장 그래프와 변경 수치를 함께 표시한다.</summary>
    private void DrawPreview(Rect area)
    {
        var row = _selected.Fields[0].Row;
        EditorGUI.DrawRect(area, new Color32(27, 31, 38, 255));
        float w = area.width - 38;
        bool simple = row.Page is BalancePage.Artifacts or BalancePage.Buffs;
        int top = simple ? 112 : row.Page == BalancePage.Rebirth ? 501 : 595;
        float height = top + 66 + row.Fields.Count * 36;
        _sideScroll = GUI.BeginScrollView(area, _sideScroll, new Rect(0, 0, w, height));
        GUI.BeginGroup(new Rect(14, 0, w, height));
        Text(new Rect(0, 10, w - 94, 39), row.Page == BalancePage.Rebirth ? "첫 환생 미리보기" : "성장 미리보기", Ink, 15, true);
        EditorGUI.DrawRect(new Rect(0, 56, w, 50), Panel);
        DrawIcon(new Rect(10, 64, 32, 32), row.Icon ? row.Icon : _book.Icons[(int)row.Page]);
        Text(new Rect(53, 57, w - 56, 26), row.Name, Ink, 14, true);
        Text(new Rect(53, 81, w - 56, 22), row.Source.name + ".asset", Muted, 11);

        if (!simple)
        {
            int max = row.Page switch
            {
                BalancePage.Awakening => 10,
                BalancePage.Refinement => RefinementConfig.MaxLevel,
                BalancePage.Gold or BalancePage.Monsters or BalancePage.Rebirth => 1250,
                _ => 1000
            };
            bool stage = max == 1250;
            Text(new Rect(w - 105, 10, 41, 39), stage ? "층" : "Lv.", Muted, right: true);
            _limit = Mathf.Clamp(EditorGUI.DelayedIntField(new Rect(w - 57, 18, 57, 23), _limit), 1, max);
            if (row.Source is RebirthConfig)
            {
                DrawRebirth(row, w);
            }
            else
            {
                DrawGrowth(row, w, stage);
            }
        }
        DrawComparison(row, w, top);
        GUI.EndGroup();
        GUI.EndScrollView();
    }

    /// <summary>첫 환생 가능 여부와 성장 결과를 같은 층에서 비교한다.</summary>
    private void DrawRebirth(BalanceRow row, float w)
    {
        int layer = StageProgression.GetClearedLayerCount(_limit) + 1;
        EditorGUI.DrawRect(new Rect(0, 106, w, 193), Selected);
        Text(new Rect(12, 112, w - 24, 28), $"제{layer}계층", Ink, 13, true);
        string[] labels = { "영혼석", "영혼의 각인", "남은 영혼석", "최종 데미지", "분배 포인트" };
        for (int i = 0; i < labels.Length; i++)
        {
            Text(new Rect(12, 150 + 28 * i, 85, 25), labels[i], Muted);
        }
        float column = (w - 94) / 2;
        Text(new Rect(86, 112, column, 28), "현재", OriginalLine, right: true);
        Text(new Rect(86 + column, 112, column, 28), "변경안", Mint, right: true);
        DrawOutcome((RebirthConfig)row.Source, 86, column, OriginalLine);
        var draft = (RebirthConfig)row.Draft;
        DrawOutcome(draft, 86 + column, column, Mint);
        EditorGUI.DrawRect(new Rect(0, 312, w, 174), Panel);
        Text(new Rect(12, 317, w - 24, 32), "개별 각인 투자 비용  ·  변경안", Ink, 13, true);
        long step = draft.levelsPerStep;
        for (int i = 0; i < 4; i++)
        {
            Text(new Rect(12, 353 + 31 * i, w - 24, 28), $"Lv.{step * i + 1} ~ {step * (i + 1)}", Muted);
            Text(new Rect(12, 353 + 31 * i, w - 24, 28), $"{i + 1}점 / 레벨", Mint, right: true);
        }
    }

    /// <summary>누적 경험치가 없는 상태의 첫 환생 보상과 레벨별 총 분배 포인트를 한 열에 그린다.</summary>
    private void DrawOutcome(RebirthConfig config, float x, float width, Color color)
    {
        if (_limit < config.firstStage)
        {
            Text(new Rect(x, 150, width, 25), $"{config.firstStage}층 필요", color, right: true);
            return;
        }
        long reward = RebirthConfig.CalculateReward(_limit, config.stoneMultiplier);
        int level = config.CalculateLevel(reward);
        long stones = reward - (long)config.GetTotalCost(level);
        double damage = 1 + config.CalculateBonus(_limit, level) / 100;
        string[] values =
        {
            $"+{reward:N0}", $"Lv.{level}", $"{stones}/{config.GetRequiredStones(level)}",
            $"×{damage:#,0.####}", $"{config.GetTotalPoints(level)}점"
        };
        for (int i = 0; i < values.Length; i++)
        {
            Text(new Rect(x, 150 + 28 * i, width, 25), values[i], color, right: true);
        }
    }

    /// <summary>선택한 계산 기준에 맞게 축과 비교 구간을 설정한다.</summary>
    private void DrawGrowth(BalanceRow row, float w, bool stage)
    {
        string[] choices = row.Page switch
        {
            BalancePage.Monsters => new[] { "층별 체력", "계층 보스" },
            BalancePage.Gold => new[] { "일반 드롭", "훈련 드롭" },
            BalancePage.Skills => new[] { "타격 계수", "강화 비용" },
            BalancePage.Refinement => new[] { "공격력 배율", "최대 분노" },
            BalancePage.Awakening => null,
            _ => new[] { "능력치", "강화 비용" }
        };
        if (choices != null)
        {
            _alternate = GUI.Toolbar(new Rect(11, 114, w - 22, 26), _alternate ? 1 : 0, choices) == 1;
        }
        int step = row.Page == BalancePage.Monsters && _alternate ? StageProgression.StagesPerLayer : 1;
        int end = Math.Max(1, _limit / step) * step;
        var current = _preview.Calculate(row, end, false, _alternate);
        var proposal = _preview.Calculate(row, end, true, _alternate);
        string unit = stage ? $"{end}층" : $"Lv.{end}";
        Text(new Rect(10, 149, w - 18, 23), $"{unit}    현재  {FormatAmount(current)}", Muted);
        Text(new Rect(10, 172, w - 20, 34), FormatAmount(proposal), Mint, 20, true);
        if (current.HasValue && proposal.HasValue && current.Value > 0)
        {
            var diff = (proposal.Value / current.Value - 1) * 100;
            Text(new Rect(w - 123, 172, 111, 34), (diff > 0 ? "+" : "") + FormatAmount(diff) + "%", Mint, 13, true, true);
        }
        Text(new Rect(10, 211, 94, 24), "━  현재", OriginalLine);
        Text(new Rect(93, 211, 95, 24), "━  변경안", Mint);
        if (Event.current.type == EventType.Repaint)
        {
            DrawChart(new Rect(12, 246, w - 24, 118), row, end, step);
        }
        EditorGUI.DrawRect(new Rect(0, 390, w, 190), Panel);
        Text(new Rect(12, 397, 95, 27), "구간별 비교", Ink, 13, true);
        Text(new Rect(w * 0.24f, 397, w * 0.34f, 27), "현재", OriginalLine, right: true);
        Text(new Rect(w * 0.6f, 397, w * 0.36f, 27), "변경안", Mint, right: true);
        int y = 429;
        foreach (int level in new[] { step, end / 4 / step * step, end / 2 / step * step, end }.Where(l => l > 0).Distinct())
        {
            Text(new Rect(12, y, 76, 30), stage ? $"{level}층" : $"Lv.{level}", Ink);
            Text(new Rect(w * 0.24f, y, w * 0.34f, 30), FormatAmount(_preview.Calculate(row, level, false, _alternate)), Muted, right: true);
            Text(new Rect(w * 0.6f, y, w * 0.36f, 30), FormatAmount(_preview.Calculate(row, level, true, _alternate)), Mint, right: true);
            y += 36;
        }
    }

    /// <summary>두 곡선을 같은 축에 그리며 성장 폭이 크면 로그 축을 사용한다.</summary>
    private void DrawChart(Rect area, BalanceRow row, int end, int step)
    {
        int count = Math.Min(101, end / step);
        var samples = new BigDouble?[2, count];
        BigDouble high = 0;
        BigDouble low = BigDouble.PositiveInfinity;
        for (int i = 0; i < count; i++)
        {
            int level = count == 1 ? end : step * (1 + (end / step - 1) * i / (count - 1));
            for (int k = 0; k < 2; k++)
            {
                var value = _preview.Calculate(row, level, k == 1, _alternate);
                samples[k, i] = value;
                if (value.HasValue && value.Value > high)
                {
                    high = value.Value;
                }
                if (value.HasValue && value.Value > 0 && value.Value < low)
                {
                    low = value.Value;
                }
            }
        }
        if (high <= 0)
        {
            return;
        }
        bool log = high.Exponent - low.Exponent > 6;
        Text(new Rect(area.xMax - 90, area.y - 35, 90, 24), log ? "로그 축" : "선형 축", Muted, 11, right: true);
        for (int i = 0; i <= 3; i++)
        {
            EditorGUI.DrawRect(new Rect(area.x, area.y + i * area.height / 3, area.width, 1), Border);
        }
        var points = new Vector3[count];
        for (int k = 0; k < 2; k++)
        {
            int length = 0;
            for (int i = 0; i < count; i++)
            {
                var sample = samples[k, i];
                if (!sample.HasValue)
                {
                    continue;
                }
                double ratio = log && sample.Value > 0
                    ? BigDouble.Log10(sample.Value / low) / BigDouble.Log10(high / low)
                    : (sample.Value / high).ToDouble();
                points[length++] = new Vector3(area.x + i * area.width / Math.Max(1, count - 1), area.yMax - (float)ratio * area.height);
            }
            if (length > 1)
            {
                Color saved = Handles.color;
                Handles.color = k == 0 ? OriginalLine : Mint;
                Handles.DrawAAPolyLine(k == 0 ? 4f : 2f, length, points);
                Handles.color = saved;
            }
        }
        Text(new Rect(area.x, area.yMax + 1, 60, 20), step.ToString(), Muted, 10);
        Text(new Rect(area.xMax - 60, area.yMax + 1, 60, 20), end.ToString(), Muted, 10, right: true);
    }

    /// <summary>선택 행에 속한 원본과 변경안의 차이를 표시한다.</summary>
    private void DrawComparison(BalanceRow row, float w, int y)
    {
        EditorGUI.DrawRect(new Rect(0, y, w, 53 + row.Fields.Count * 36), Panel);
        Text(new Rect(12, y + 6, w - 90, 29), "현재   →   변경안", Ink, 13, true);
        if (GUI.Button(new Rect(w - 65, y + 7, 54, 26), "복원"))
        {
            RestoreFields(row.Fields);
        }
        y += 42;
        foreach (var field in row.Fields)
        {
            Text(new Rect(12, y, 92, 32), field.Label, Muted);
            string text = $"{FormatField(field, field.Original)}   →   {FormatField(field, field.Value)}";
            Text(new Rect(99, y, w - 111, 32), text, field.Changed ? Amber : Ink, right: true);
            y += 36;
        }
    }

    /// <summary>큰 수는 지수로 표시하고 강화할 수 없는 단계의 비용은 비워 둔다.</summary>
    private static string FormatAmount(BigDouble? amount)
    {
        if (!amount.HasValue)
        {
            return "—";
        }
        var value = amount.Value;
        return value.Exponent >= 8 || value.Exponent < -4
            ? $"{value.Mantissa:0.###}e{value.Exponent}" : value.ToDouble().ToString("#,0.####");
    }
}
