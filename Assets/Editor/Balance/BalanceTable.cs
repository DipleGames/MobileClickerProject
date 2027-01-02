using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

public sealed partial class BalanceEditorWindow
{
    /// <summary>탭별 표와 변경 검토 중 하나를 표시한다.</summary>
    private void DrawTable(Rect area)
    {
        GUI.BeginGroup(area);
        float w = area.width;
        if (_review)
        {
            DrawReview(w, area.height);
            GUI.EndGroup();
            return;
        }

        Text(new Rect(0, 0, w - 280, 35), Titles[(int)_page], Ink, 21, true);
        if (_page is BalancePage.Artifacts or BalancePage.Skills or BalancePage.Buffs)
        {
            string search = EditorGUI.TextField(new Rect(w - 263, 6, 158, 23), _search, EditorStyles.toolbarSearchField);
            if (search != _search)
            {
                _search = search;
                _tableScroll = Vector2.zero;
            }
        }
        if (GUI.Button(new Rect(w - 96, 2, 96, 30), "이 탭 복원"))
        {
            RestoreFields(_book.Rows.Where(r => r.Page == _page).SelectMany(r => r.Fields));
        }
        Text(new Rect(0, 37, w, 26), Hints[(int)_page], Muted);

        var rows = _book.Rows.Where(r => r.Page == _page && (r.Name.Contains(_search) || (r.Note?.Contains(_search) ?? false)));
        var groups = rows.GroupBy(r => r.Group).ToArray();
        float height = groups.Sum(g => 80f + g.Count() * 53f) + 175;
        float content = Mathf.Max(w - 17, _page == BalancePage.Quick ? 535 : 585);
        _tableScroll = GUI.BeginScrollView(new Rect(0, 72, w, area.height - 72), _tableScroll, new Rect(0, 0, content, height));
        float y = 0;
        foreach (var group in groups)
        {
            if (group.Key != "")
            {
                Text(new Rect(1, y, content, 38), group.Key, Ink, 14, true);
                y += 38;
            }
            DrawHeader(group.First(), y, content);
            y += 36;
            foreach (var row in group)
            {
                DrawRow(row, y, content);
                y += 53;
            }
            y += 6;
        }
        if (groups.Length == 0)
        {
            Text(new Rect(0, 12, content, 30), "검색 결과가 없습니다.", Muted);
        }
        else
        {
            DrawFormula(_selected.Fields[0].Row, y + 14, content);
        }
        GUI.EndScrollView();
        GUI.EndGroup();
    }

    /// <summary>핵심 배율에는 현재값 열을, 상세 표에는 해당 그룹의 단위를 표시한다.</summary>
    private void DrawHeader(BalanceRow row, float y, float w)
    {
        EditorGUI.DrawRect(new Rect(0, y, w, 36), new Color32(40, 46, 55, 255));
        Text(new Rect(14, y, 132, 36), "조정 항목", Muted);
        if (row.Page == BalancePage.Quick)
        {
            Text(new Rect(w * 0.29f, y, 108, 36), "적용 기준", Muted);
            Text(new Rect(w - 282, y, 83, 36), "현재", Muted, right: true);
            Text(new Rect(w - 174, y, 93, 36), "변경안", Muted, right: true);
            return;
        }
        float cell = (w - 154) / row.Fields.Count;
        for (int i = 0; i < row.Fields.Count; i++)
        {
            string label = row.Page == BalancePage.Artifacts && i > 0 ? "보유 효과" : row.Fields[i].Label;
            Text(new Rect(144 + cell * i, y, cell - 8, 36), label, Muted, right: true);
        }
    }

    /// <summary>행을 누르거나 값을 편집하면 오른쪽 비교 대상을 바꾼다.</summary>
    private void DrawRow(BalanceRow row, float y, float w)
    {
        var rect = new Rect(0, y, w, 52);
        if (Event.current.type == EventType.MouseDown && rect.Contains(Event.current.mousePosition) && _selected != row)
        {
            SelectRow(row);
            Repaint();
        }
        bool selected = row == _selected;
        EditorGUI.DrawRect(rect, selected ? Selected : Panel);
        if (selected)
        {
            EditorGUI.DrawRect(new Rect(0, y, 3, 52), Mint);
        }
        float nameX = row.Icon ? 46 : 14;
        bool artifact = row.Page == BalancePage.Artifacts;
        DrawIcon(new Rect(13, y + 14, 24, 24), row.Icon);
        float labelWidth = row.Page == BalancePage.Quick ? w * 0.29f - nameX : 145 - nameX;
        Text(new Rect(nameX, y, labelWidth, artifact ? 31 : 52), row.Name, selected ? Mint : Ink, 13, true);
        if (artifact)
        {
            Text(new Rect(nameX, y + 26, labelWidth, 20), row.Note, Muted, 11);
        }

        if (row.Page == BalancePage.Quick)
        {
            var field = row.Fields[0];
            Text(new Rect(w * 0.29f, y, w * 0.71f - 270, 52), row.Note, Muted);
            Text(new Rect(w - 279, y, 80, 52), FormatField(field, field.Original), Muted, right: true);
            DrawInput(new Rect(w - 185, y + 10, 112, 32), field);
            if (GUI.Button(new Rect(w - 61, y + 11, 49, 30), "상세"))
            {
                SelectPage(field.Row.Page, field.Row);
                GUIUtility.ExitGUI();
            }
            return;
        }

        float cell = (w - 154) / row.Fields.Count;
        for (int i = 0; i < row.Fields.Count; i++)
        {
            DrawInput(new Rect(147 + i * cell, y + 10, cell - 7, 32), row.Fields[i]);
        }
    }

    /// <summary>숫자 입력과 단위를 구분하고 변경값과 오류를 색으로 표시한다.</summary>
    private void DrawInput(Rect rect, BalanceField field)
    {
        Color color = !field.Valid ? Warning : field.Changed ? Amber : Ink;
        EditorGUI.DrawRect(rect, field.Changed ? color : Border);
        EditorGUI.DrawRect(new Rect(rect.x + 1, rect.y + 1, rect.width - 2, rect.height - 2), Canvas);
        float suffix = field.Suffix == "" ? 0 : 22;
        var input = new Rect(rect.x + 3, rect.y + 4, rect.width - suffix - 6, rect.height - 8);
        _number.normal.textColor = color;
        EditorGUI.BeginChangeCheck();
        double value = field.Integer
            ? EditorGUI.IntField(input, (int)field.Value, _number)
            : EditorGUI.DoubleField(input, field.Value, _number);
        if (EditorGUI.EndChangeCheck())
        {
            field.SetValue(value);
            if (_selected.Fields[0].Row != field.Row)
            {
                SelectRow(field.Row);
            }
            Repaint();
        }
        Text(new Rect(rect.xMax - suffix, rect.y, suffix, rect.height), field.Suffix, color, 11);
    }

    /// <summary>강화 배율과 환생 시 영혼석, 최종 피해 및 총 분배 포인트 공식을 표시한다.</summary>
    private void DrawFormula(BalanceRow row, float y, float w)
    {
        if (row.Draft is RebirthConfig config)
        {
            EditorGUI.DrawRect(new Rect(0, y, w, 159), Panel);
            Text(new Rect(15, y + 4, w - 30, 35), "계산 방식", Ink, 14, true);
            Text(new Rect(15, y + 40, w - 30, 25), $"획득 영혼석     이번 생 최고층 × 계층 × {config.stoneMultiplier:G6}    (소수점 버림, 최소 1개)", Mint);
            Text(new Rect(15, y + 67, w - 30, 25), $"다음 레벨         {config.baseStones} + 현재 각인 레벨 × {config.stonesPerLevel}", Mint);
            Text(new Rect(15, y + 94, w - 30, 25), $"최종뎀 증가     이번 생 최고층 × 각인 레벨 × {config.damageCoefficient:G6}%", Mint);
            Text(new Rect(15, y + 121, w - 30, 25), $"총 분배 포인트    첫 환생 후 각인 레벨 × {config.pointsPerLevel}", Mint);
        }
        else if (row.Group == "복리 성장")
        {
            double growth = row.Fields[1].Value;
            double cost = row.Fields[3].Value;
            EditorGUI.DrawRect(new Rect(0, y, w, 112), Panel);
            Text(new Rect(15, y + 3, w - 30, 33), row.Name + "  ·  강화 1회", Ink, 14, true);
            Text(new Rect(15, y + 37, w - 30, 30),
                $"기본값  {row.Fields[0].Value:G6}               강화 배율  × {1 + growth / 100:G6}               비용 배율  × {1 + cost / 100:G6}", Mint, 13);
            Text(new Rect(15, y + 72, w - 30, 27), $"비용 증가율과 능력치 증가율의 차이   {cost - growth:+0.###;-0.###;0}%p", cost > growth ? Muted : Amber);
        }
    }

    /// <summary>확정 전에 전체 차이를 확인하고 개별 항목을 제거하거나 적용한다.</summary>
    private void DrawReview(float w, float h)
    {
        var changes = _book.Fields.Where(f => f.Changed).ToArray();
        Text(new Rect(0, 0, w - 162, 35), $"변경 내역   {changes.Length}", Ink, 19, true);
        Text(new Rect(0, 36, w, 28), "변경된 에셋만 저장합니다. 적용 후 Unity 실행 취소로 되돌릴 수 있습니다.", Muted);
        using (new EditorGUI.DisabledScope(changes.Length == 0 || _book.GetError() != null || EditorApplication.isPlayingOrWillChangePlaymode))
        {
            GUI.backgroundColor = Mint;
            if (GUI.Button(new Rect(w - 150, 0, 149, 34), "게임 설정에 적용"))
            {
                SaveChanges();
                GUIUtility.ExitGUI();
            }
            GUI.backgroundColor = Color.white;
        }
        float content = w - 17;
        _tableScroll = GUI.BeginScrollView(new Rect(0, 76, w, h - 76), _tableScroll, new Rect(0, 0, content, changes.Length * 63));
        float y = 0;
        foreach (var field in changes)
        {
            EditorGUI.DrawRect(new Rect(0, y, content, 62), Panel);
            Text(new Rect(13, y + 4, content - 94, 25), $"{Titles[(int)field.Row.Page]}   /   {field.Row.Name}   /   {field.Label}", Ink, 13, true);
            Text(new Rect(13, y + 29, content - 94, 25), $"{FormatField(field, field.Original)}     →     {FormatField(field, field.Value)}", field.Valid ? Amber : Warning);
            if (GUI.Button(new Rect(content - 64, y + 17, 52, 27), "복원"))
            {
                field.SetValue(field.Original);
            }
            y += 63;
        }
        GUI.EndScrollView();
    }

    /// <summary>선택한 범위의 복사본만 초기값으로 되돌린다.</summary>
    private static void RestoreFields(IEnumerable<BalanceField> fields)
    {
        GUI.FocusControl(null);
        foreach (var field in fields)
        {
            if (field.Changed)
            {
                field.SetValue(field.Original);
            }
        }
    }

    /// <summary>원본과 변경값의 단위를 일치시킨다.</summary>
    private static string FormatField(BalanceField field, double value)
    {
        return value.ToString("G10") + field.Suffix;
    }
}
