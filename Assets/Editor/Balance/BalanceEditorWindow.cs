using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>실제 게임 설정을 검토한 뒤 적용하는 편집기다. 시뮬레이터 작업값과는 독립적이다.</summary>
public sealed partial class BalanceEditorWindow : EditorWindow
{
    private static readonly string[] Titles =
    {
        "핵심 배율", "용사 강화", "정령 강화", "스킬", "몬스터", "골드", "환생 · 각인", "재련", "정령 각성", "유물", "축복"
    }; // 왼쪽 탭 순서다.
    private static readonly string[] Hints =
    {
        "자주 쓰는 배율을 모았습니다. 상세 탭과 같은 값을 편집합니다.",
        "각인과 장비 보정을 제외한 기본 성장입니다. 증가율은 강화할 때마다 복리로 적용합니다.",
        "공격 간격은 초 단위입니다. 간격이 짧아질수록 더 자주 공격합니다.",
        "계수는 주문력 대비 1회 타격 기준입니다. 최대 Lv 0은 제한 없음입니다.",
        "지역 보스와 계층 보스는 별도 전투입니다. 그래프는 방어 적용 전 체력입니다.",
        "이번 회차 정산 최고층 기준입니다. 진입 배율은 마지막 값부터 반복합니다.",
        "비용 변경 시 누적 영혼석으로 레벨을 다시 계산합니다. 투자한 각인은 유지합니다.",
        "무기 교체 단계에는 일반 증가율 대신 교체 증가율을 적용합니다.",
        "각 단계의 공격력 보너스는 이전 단계와 합산하지 않습니다.",
        "보유 효과와 획득 기준을 조정합니다. 치명타 확률은 퍼센트 포인트입니다.",
        "스킬 쿨타임은 0.7배일 때 30% 단축됩니다. 지속 시간은 초 단위입니다."
    }; // 단위와 적용 범위에 대한 설명이다.
    private static readonly Color Canvas = new Color32(22, 25, 31, 255); // 창 바탕이다.
    private static readonly Color Panel = new Color32(32, 37, 45, 255); // 표와 미리보기 배경이다.
    private static readonly Color Border = new Color32(52, 60, 72, 255); // 구분선이다.
    private static readonly Color Ink = new Color32(237, 241, 250, 255); // 주요 글자색이다.
    private static readonly Color Muted = new Color32(167, 183, 202, 255); // 보조 설명색이다.
    private static readonly Color Mint = new Color32(91, 227, 195, 255); // 선택 및 변경안 색이다.
    private static readonly Color Amber = new Color32(255, 197, 106, 255); // 변경한 필드 표시색이다.
    private static readonly Color Selected = new Color32(33, 58, 58, 255); // 선택한 행 배경이다.
    private static readonly Color Warning = new Color32(255, 126, 116, 255); // 입력 오류 표시색이다.
    private BalanceBook _book; // 원본과 변경안을 보유한 현재 세션이다.
    private BalancePreview _preview; // 원본과 변경안의 비교 계산기다.
    private BalancePage _page; // 선택한 탭이다.
    private BalanceRow _selected; // 상세 화면과 미리보기가 공유하는 선택 행이다.
    private Vector2 _tableScroll; // 가운데 표의 스크롤 위치다.
    private Vector2 _sideScroll; // 오른쪽 미리보기의 스크롤 위치다.
    private Vector2 _navScroll; // 작은 창에서 탭을 이동할 때 사용한다.
    private string _search = ""; // 현재 탭의 검색어다.
    private string _loadError; // 필수 에셋이 없을 때 표시할 안내다.
    private bool _review; // 변경 목록을 검토하는 중인지 나타낸다.
    private GUIStyle _label; // 표 제목과 수치의 공용 글꼴이다.
    private GUIStyle _number; // 숫자 편집 칸의 공용 스타일이다.

    /// <summary>시뮬레이터와 구분된 별도 도구로 연다.</summary>
    [MenuItem("Tools/Balance Editor")]
    public static void OpenWindow()
    {
        var window = GetWindow<BalanceEditorWindow>("성장 밸런스");
        window.minSize = new Vector2(1010, 570);
        window.Show();
    }

    /// <summary>게임 설정과 실행 취소 이벤트를 연결한다.</summary>
    private void OnEnable()
    {
        saveChangesMessage = "적용하지 않은 밸런스 변경을 게임 설정에 저장할까요?";
        Undo.undoRedoPerformed += HandleUndo;
        ReloadBook();
    }

    /// <summary>이벤트 구독과 임시 복사본을 정리한다.</summary>
    private void OnDisable()
    {
        Undo.undoRedoPerformed -= HandleUndo;
        _book?.Dispose();
    }

    /// <summary>편집 중인 값이 없으면 실행 취소 결과를 즉시 다시 읽는다.</summary>
    private void HandleUndo()
    {
        if (!hasUnsavedChanges)
        {
            ReloadBook();
        }
        Repaint();
    }

    /// <summary>설정 파일에서 새 편집 세션을 열고 이전 선택 위치를 복구한다.</summary>
    private void ReloadBook()
    {
        int index = _book?.Rows.IndexOf(_selected) ?? -1;
        _book?.Dispose();
        _book = new BalanceBook();
        _loadError = null;
        hasUnsavedChanges = false;
        _review = false;
        try
        {
            _book.Load();
            _preview = new BalancePreview(_book);
            _selected = index >= 0 && index < _book.Rows.Count && _book.Rows[index].Page == _page
                ? _book.Rows[index] : _book.Rows.First(r => r.Page == _page);
        }
        catch (Exception exception)
        {
            _loadError = exception.Message;
            Debug.LogException(exception);
        }
    }

    /// <summary>명시적으로 저장을 선택한 경우에만 실제 에셋을 갱신한다.</summary>
    public override void SaveChanges()
    {
        try
        {
            _book.Apply();
            base.SaveChanges();
            ReloadBook();
            ShowNotification(new GUIContent("게임 설정에 적용했습니다. Ctrl+Z로 취소할 수 있습니다."));
        }
        catch (Exception exception)
        {
            EditorUtility.DisplayDialog("밸런스 적용 실패", exception.Message, "확인");
        }
    }

    /// <summary>탭을 이동하거나 핵심 배율의 상세 항목으로 이동한다.</summary>
    private void SelectPage(BalancePage page, BalanceRow target = null)
    {
        GUI.FocusControl(null);
        _page = page;
        _review = false;
        _search = "";
        _tableScroll = Vector2.zero;
        SelectRow(target ?? _book.Rows.First(r => r.Page == page));
    }

    /// <summary>해당 행의 기본 미리보기 종류와 구간을 설정한다.</summary>
    private void SelectRow(BalanceRow row)
    {
        _selected = row;
        _sideScroll = Vector2.zero;
        var detail = row.Fields[0].Row;
        _alternate = detail.Source is LayerBossCatalog || detail.Fields[0].Path.StartsWith("_maxRage");
        _limit = detail.Source switch
        {
            LayerBossCatalog => 1250,
            SkillConfig skill => skill.upgradeSettings.maxLevel > 0 ? Math.Min(1000, skill.upgradeSettings.maxLevel) : 100,
            RefinementConfig => RefinementConfig.MaxLevel,
            SpiritAwakeningEffectConfig or SpiritGrowthConfig => 10,
            _ => 100
        };
    }

    /// <summary>창 크기에 맞춰 탐색, 편집, 미리보기 영역을 배치한다.</summary>
    private void OnGUI()
    {
        if (_label == null)
        {
            _label = new GUIStyle(EditorStyles.label)
            {
                font = AssetDatabase.LoadAssetAtPath<Font>("Assets/Fonts/Pretendard/Pretendard-SemiBold.otf"),
                clipping = TextClipping.Clip,
                padding = new RectOffset()
            };
            _number = new GUIStyle(EditorStyles.numberField) { alignment = TextAnchor.MiddleRight, fontSize = 13 };
        }

        float width = position.width;
        float height = position.height;
        EditorGUI.DrawRect(new Rect(0, 0, width, height), Canvas);
        if (_loadError != null)
        {
            EditorGUI.HelpBox(new Rect(16, 16, width - 32, 58), _loadError, MessageType.Error);
            if (GUI.Button(new Rect(16, 82, 100, 28), "다시 읽기"))
            {
                ReloadBook();
            }
            return;
        }

        int count = _book.Fields.Count(f => f.Changed);
        hasUnsavedChanges = count > 0;
        string error = _book.GetError();
        DrawToolbar(width, count, error);
        float left = Mathf.Clamp(width * 0.135f, 144, 198);
        float right = Mathf.Clamp(width * 0.30f, 310, 440);
        DrawNavigation(new Rect(0, 58, left, height - 58));
        DrawTable(new Rect(left + 20, 74, width - left - right - 40, height - 88));
        DrawPreview(new Rect(width - right, 58, right, height - 58));
        hasUnsavedChanges = _book.Fields.Any(f => f.Changed);
    }

    /// <summary>상단 안내와 새로고침·전체 복원·변경 검토 동작을 표시한다.</summary>
    private void DrawToolbar(float width, int count, string error)
    {
        EditorGUI.DrawRect(new Rect(0, 0, width, 57), Panel);
        Text(new Rect(20, 0, 165, 56), "성장 밸런스", Mint, 19, true);
        string hint = count == 0 ? "슬래시 몬스터" : "변경안은 적용 전까지 게임에 반영되지 않습니다.";
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            hint = "플레이 모드에서는 적용할 수 없습니다.";
        }
        Text(new Rect(180, 0, width - 565, 56), error ?? hint, error == null ? Muted : Warning);
        if (GUI.Button(new Rect(width - 358, 12, 94, 32), "새로고침") &&
            (count == 0 || EditorUtility.DisplayDialog("다시 읽기", "변경안을 버리고 원본을 다시 읽을까요?", "다시 읽기", "취소")))
        {
            GUI.FocusControl(null);
            ReloadBook();
            GUIUtility.ExitGUI();
        }
        using (new EditorGUI.DisabledScope(count == 0))
        {
            if (GUI.Button(new Rect(width - 255, 12, 96, 32), "전체 복원") &&
                EditorUtility.DisplayDialog("전체 복원", $"변경한 {count}개 수치를 원래대로 돌릴까요?", "복원", "취소"))
            {
                SelectPage(_page);
                ReloadBook();
                GUIUtility.ExitGUI();
            }
        }
        GUI.backgroundColor = Mint;
        if (GUI.Button(new Rect(width - 150, 12, 132, 32), _review ? "편집으로 돌아가기" : $"변경 내역   {count}"))
        {
            GUI.FocusControl(null);
            _review = !_review;
            _tableScroll = Vector2.zero;
        }
        GUI.backgroundColor = Color.white;
    }

    /// <summary>탭별 아이콘과 아직 적용하지 않은 변경 표시를 그린다.</summary>
    private void DrawNavigation(Rect area)
    {
        EditorGUI.DrawRect(area, new Color32(27, 31, 38, 255));
        float w = area.width - 21;
        _navScroll = GUI.BeginScrollView(area, _navScroll, new Rect(0, 0, w, 645));
        float y = 13;
        for (int i = 0; i < Titles.Length; i++)
        {
            var page = (BalancePage)i;
            string group = i switch { 1 => "전투 성장", 4 => "스테이지", 6 => "추가 성장", _ => null };
            if (group != null)
            {
                Text(new Rect(19, y + 4, w, 28), group, Muted, 11);
                y += 33;
            }
            var rect = new Rect(8, y, w, 40);
            bool selected = page == _page && !_review;
            if (selected || rect.Contains(Event.current.mousePosition))
            {
                EditorGUI.DrawRect(rect, selected ? Selected : Border);
            }
            DrawIcon(new Rect(17, y + 9, 22, 22), _book.Icons[i]);
            Text(new Rect(46, y, w - 42, 40), Titles[i], selected ? Mint : Ink, 13, selected);
            if (_book.Fields.Any(f => f.Row.Page == page && f.Changed))
            {
                EditorGUI.DrawRect(new Rect(w - 5, y + 18, 5, 5), Amber);
            }
            if (GUI.Button(rect, GUIContent.none, GUIStyle.none))
            {
                SelectPage(page);
                GUIUtility.ExitGUI();
            }
            y += 43;
        }
        Text(new Rect(18, y + 8, w, 22), "●  선택한 항목", Mint, 11);
        Text(new Rect(18, y + 29, w, 22), "●  변경한 수치", Amber, 11);
        GUI.EndScrollView();
    }

    /// <summary>표와 미리보기의 글꼴, 색상, 정렬을 맞춘다.</summary>
    private void Text(Rect rect, string text, Color color, int size = 12, bool bold = false, bool right = false)
    {
        _label.normal.textColor = color;
        _label.fontSize = size;
        _label.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
        _label.alignment = right ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft;
        GUI.Label(rect, new GUIContent(text, text), _label);
    }

    /// <summary>원본 비율을 유지해 아이콘을 그린다.</summary>
    private static void DrawIcon(Rect rect, Texture texture)
    {
        if (texture)
        {
            GUI.DrawTexture(rect, texture, ScaleMode.ScaleToFit);
        }
    }
}
