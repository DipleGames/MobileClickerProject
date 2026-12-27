using System;
using System.Linq;
using System.Net;
using System.Net.Http;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>상점과 광고의 입력값을 한곳에서 검토하고 로컬 파일에만 적용한다.</summary>
public sealed class MonetizationWindow : EditorWindow
{
    private static readonly string[] _tabs = { "다이아 충전", "아이템 교환", "광고", "서버", "설정 검증" }; // 화면 순서다.
    private readonly MonetizationFiles _files = new(); // 프로젝트에서 실제로 사용하는 설정 파일 모음이다.
    private MonetizationSettings _original; // 변경 여부와 외부 편집을 대조할 마지막 원본이다.
    private MonetizationSettings _draft; // 저장을 누르기 전까지 유지할 편집 사본이다.
    private GUIContent[] _items; // 기존 아이템 에셋에서 읽은 이름과 그림이다.
    [SerializeField] private int _tab; // 다시 열 때 표시할 페이지다.
    private Vector2 _scroll; // 현재 탭의 스크롤 위치다.
    private string _notice; // 불러오기, 저장과 복사 결과다.
    private string _connection; // 사용자가 요청한 주소의 마지막 연결 결과다.
    private string _lastDeploymentStatus; // 배포 상태가 바뀐 경우에만 창을 다시 그린다.
    private HttpClient _request; // 창이 닫힐 때 취소할 연결 확인이다.
    private const string _local = "http://127.0.0.1:5184"; // EditorShopServer의 루프백 주소다.

    /// <summary>Unity 도구 메뉴에서 수익화 관리창을 연다.</summary>
    [MenuItem("Tools/수익화 관리")]
    public static void Open()
    {
        GetWindow<MonetizationWindow>("수익화 관리").Show();
    }

    /// <summary>너비가 좁아도 표와 검증 결과를 확인할 공간을 확보하고 원본을 불러온다.</summary>
    private void OnEnable()
    {
        minSize = new Vector2(650, 450);
        saveChangesMessage = "수정한 수익화 설정을 로컬 파일에 저장할까요?";
        Reload();
    }

    /// <summary>창이 닫힌 이후 연결 확인 요청이 남지 않게 한다.</summary>
    private void OnDisable()
    {
        _request?.Dispose();
        _request = null;
    }

    /// <summary>현재 상품표와 아이템 정의를 다시 읽고 입력 중인 사본을 초기화한다.</summary>
    private void Reload()
    {
        try
        {
            _items = Enumerable.Range(1, 3).Select(i => ItemCatalog.TryGetItem(i, out ItemConfig item)
                ? new GUIContent(item.DisplayName, item.Icon.texture) : new GUIContent($"ID {i} · 누락")).ToArray();
            _original = _files.Read();
            _draft = _original.Copy();
            _connection = null;
            _notice = null;
            hasUnsavedChanges = false;
        }
        catch (Exception error)
        {
            _notice = error.Message;
        }
    }

    /// <summary>상단 요약과 탭, 스크롤 영역, 항상 보이는 저장 도구를 그린다.</summary>
    private void OnGUI()
    {
        if (_draft == null)
        {
            EditorGUILayout.HelpBox(_notice, MessageType.Error);
            if (GUILayout.Button("다시 불러오기"))
            {
                Reload();
            }
            return;
        }

        DrawHeader();
        using (new EditorGUILayout.HorizontalScope())
        {
            GUILayout.Space(14);
            int selected = GUILayout.Toolbar(_tab, _tabs, GUILayout.Height(28));
            if (selected != _tab)
            {
                SelectTab(selected);
            }
            GUILayout.Space(14);
        }

        _scroll = EditorGUILayout.BeginScrollView(_scroll);
        using (new EditorGUI.DisabledScope(ShopDeployment.Shared.Busy))
        using (new EditorGUILayout.VerticalScope(new GUIStyle { padding = new RectOffset(18, 18, 14, 14) }))
        {
            EditorGUI.BeginChangeCheck();
            switch (_tab)
            {
                case 0: DrawProducts(); break;
                case 1: DrawOffers(); break;
                case 2: DrawAds(); break;
                case 3: DrawServer(); break;
                case 4: DrawValidation(); break;
            }
            if (EditorGUI.EndChangeCheck())
            {
                _notice = null;
                hasUnsavedChanges = !_original.Matches(_draft);
            }
        }
        EditorGUILayout.EndScrollView();
        DrawFooter();
    }

    /// <summary>전환할 때 입력 포커스와 스크롤만 초기화한다.</summary>
    private void SelectTab(int index)
    {
        GUI.FocusControl(null);
        _scroll = Vector2.zero;
        _tab = index;
    }

    /// <summary>현재 광고 모드와 서버 주소 등록 여부를 탭 위에 요약한다.</summary>
    private void DrawHeader()
    {
        Rect bar = GUILayoutUtility.GetRect(0, 68, GUILayout.ExpandWidth(true));
        EditorGUI.DrawRect(bar, new Color(0.10f, 0.15f, 0.23f));
        EditorGUI.DrawRect(new Rect(0, 0, 4, 68), new Color(0.30f, 0.82f, 0.74f));
        var title = new GUIStyle(EditorStyles.boldLabel) { fontSize = 17 };
        title.normal.textColor = Color.white;
        GUI.Label(new Rect(18, 10, 300, 25), "슬래시 몬스터   /   수익화 관리", title);
        var caption = new GUIStyle(EditorStyles.label) { fontSize = 12 };
        caption.normal.textColor = new Color(0.76f, 0.83f, 0.93f);
        GUI.Label(new Rect(18, 36, 450, 20), "Android     •     충전 3종     •     교환 3종     •     로컬 설정", caption);
        caption.alignment = TextAnchor.MiddleRight;
        caption.normal.textColor = _draft.Production ? new Color(1, 0.78f, 0.42f) : new Color(0.43f, 0.91f, 0.80f);
        string server = string.IsNullOrEmpty(_draft.Address) ? "기기 주소 미설정" : "기기 주소 입력됨";
        GUI.Label(new Rect(bar.width - 270, 20, 248, 28), (_draft.Production ? "운영 광고" : "테스트 광고") + "    ·    " + server, caption);
        GUILayout.Space(12);
    }

    /// <summary>제목과 사용자에게 필요한 반영 범위를 이웃해서 표시한다.</summary>
    private static void DrawSection(string title, string detail)
    {
        GUILayout.Label(title, new GUIStyle(EditorStyles.boldLabel) { fontSize = 14 }, GUILayout.Height(23));
        GUILayout.Label(detail, EditorStyles.wordWrappedLabel);
        GUILayout.Space(10);
    }

    /// <summary>세 충전 상품의 ID, 기본 수량, 보너스와 에디터용 가격을 관리한다.</summary>
    private void DrawProducts()
    {
        DrawSection("Google Play 충전 상품", "Play Console에 등록할 일회성 상품 ID를 입력하세요. 실제 판매 가격은 Play Console에서 관리합니다.");
        using (new EditorGUILayout.HorizontalScope())
        {
            GUILayout.Label("Play 상품 ID", EditorStyles.miniBoldLabel, GUILayout.MinWidth(145));
            Column("기본 수량", 76);
            Column("보너스", 70);
            Column("총 지급량", 85);
            Column("모의 가격", 102);
        }
        foreach (JToken row in _draft.Products)
        {
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    int extra = (int)row["Bonus"];
                    row["PlayId"] = EditorGUILayout.TextField((string)row["PlayId"], GUILayout.MinWidth(145));
                    int basic = EditorGUILayout.IntField((int)((long)row["Amount"] - extra), GUILayout.Width(76));
                    int bonus = EditorGUILayout.IntField(extra, GUILayout.Width(70));
                    row["Amount"] = (long)basic + bonus;
                    row["Bonus"] = bonus;
                    GUILayout.Label($"{basic + (long)bonus:N0}개", EditorStyles.boldLabel, GUILayout.Width(85));
                    row["PreviewPrice"] = EditorGUILayout.TextField((string)row["PreviewPrice"], GUILayout.Width(102));
                }
                GUILayout.Label($"로컬 모의 ID    {row["Id"]}", EditorStyles.miniLabel);
            }
            GUILayout.Space(3);
        }
        EditorGUILayout.HelpBox("총 지급량에는 보너스가 포함됩니다. 이미 등록한 상품 ID를 바꾸면 이전 주문을 확인하기 어려울 수 있어요.", MessageType.Info);
    }

    /// <summary>표의 숫자 입력란과 같은 너비로 제목을 맞춘다.</summary>
    private static void Column(string label, int width)
    {
        GUILayout.Label(label, EditorStyles.miniBoldLabel, GUILayout.Width(width));
    }

    /// <summary>기존 아이템 정의에서 지급할 종류와 한 묶음의 수량 및 가격을 설정한다.</summary>
    private void DrawOffers()
    {
        DrawSection("다이아로 구매할 아이템", "한 묶음 기준으로 입력하세요. 구매창에서 선택한 묶음 수에 따라 총액과 지급 수량이 계산됩니다.");
        using (new EditorGUILayout.HorizontalScope())
        {
            GUILayout.Label("교환 ID", EditorStyles.miniBoldLabel, GUILayout.MinWidth(110));
            Column("지급 아이템", 190);
            Column("한 묶음 수량", 105);
            Column("가격 (다이아)", 110);
        }
        foreach (JToken row in _draft.Offers)
        {
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    row["PlayId"] = EditorGUILayout.TextField((string)row["PlayId"], GUILayout.MinWidth(110));
                    row["ItemId"] = EditorGUILayout.Popup((int)row["ItemId"] - 1, _items, GUILayout.Width(190)) + 1;
                    row["Count"] = EditorGUILayout.IntField((int)row["Count"], GUILayout.Width(105));
                    row["Cost"] = EditorGUILayout.IntField((int)row["Cost"], GUILayout.Width(110));
                }
                GUILayout.Label($"3묶음 예시     다이아 {3L * (int)row["Cost"]:N0}개 사용   →   아이템 {3L * (int)row["Count"]:N0}개 지급", EditorStyles.miniLabel);
            }
            GUILayout.Space(3);
        }
        EditorGUILayout.HelpBox("교환 ID는 서버에서만 사용합니다. 아이템은 게임에 등록된 재료 중에서 선택할 수 있어요.", MessageType.Info);
    }

    /// <summary>광고 앱과 전투 및 복귀 보상의 광고 단위를 구분해 편집한다.</summary>
    private void DrawAds()
    {
        DrawSection("Android 보상형 광고", "AdMob의 앱 설정에서 앱 ID를, 광고 단위 목록에서 위치별 단위 ID를 복사하세요.");
        using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
        {
            _draft.Ads["useProduction"] = EditorGUILayout.Toggle("출시 빌드에 운영 광고 사용", _draft.Production);
            GUILayout.Space(6);
            _draft.AppId = EditorGUILayout.TextField("앱 ID  (~)", _draft.AppId);
            _draft.Ads["androidBlessing"] = EditorGUILayout.TextField("전투 축복  (/)", (string)_draft.Ads["androidBlessing"]);
            _draft.Ads["androidOfflineReward"] = EditorGUILayout.TextField("복귀 보상  (/)", (string)_draft.Ads["androidOfflineReward"]);
            GUILayout.Space(6);
            if (GUILayout.Button("테스트 앱 ID로 전환", GUILayout.Width(165)))
            {
                _draft.AppId = MonetizationSettings.TestAppId;
                _draft.Ads["useProduction"] = false;
                GUI.changed = true;
            }
        }
        EditorGUILayout.HelpBox("에디터에서는 모의 광고, Android 개발 빌드에서는 테스트 단위를 사용합니다. 앱 ID는 모든 Android 빌드에 적용됩니다. 변경 후 다시 빌드하세요.", MessageType.Info);
    }

    /// <summary>기기 서버 주소와 테스트 배포 옵션을 편집하고 연결 검사와 배포는 각각 직접 요청한다.</summary>
    private void DrawServer()
    {
        DrawSection("상점 서버", "에디터는 로컬 서버만 사용합니다. Android에는 배포 후 받은 HTTPS 기본 주소를 입력하세요.");
        using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
        {
            EditorGUILayout.LabelField("에디터", _local);
            string address = EditorGUILayout.TextField("Android 서버 주소", _draft.Address);
            if (address != _draft.Address)
            {
                _draft.Address = address;
                _connection = null;
            }
            using (new EditorGUILayout.HorizontalScope())
            using (new EditorGUI.DisabledScope(_request != null))
            {
                if (GUILayout.Button("로컬 연결 확인"))
                {
                    CheckConnection(true);
                }
                using (new EditorGUI.DisabledScope(!MonetizationSettings.IsValidAddress(_draft.Address)))
                {
                    if (GUILayout.Button("기기 주소 연결 확인"))
                    {
                        CheckConnection(false);
                    }
                }
            }
            if (!string.IsNullOrEmpty(_connection))
            {
                GUILayout.Label(_connection, EditorStyles.wordWrappedLabel);
            }
        }
        GUILayout.Space(10);
        DrawSection("테스트 서버 배포", "slash-monster-shop-test   /   서울   /   테스트 구매 전용     •     실제 Cloud Run 리소스를 사용합니다.");
        _draft.Preview["SecretVersion"] = EditorGUILayout.IntField("보안 비밀 버전 번호", (int)_draft.Preview["SecretVersion"]);
        _draft.Preview["WithRefundSchedule"] = EditorGUILayout.Toggle("매시간 환불 확인 예약", (bool)_draft.Preview["WithRefundSchedule"]);
        GUILayout.Label("체크를 해제해도 이미 등록된 예약은 유지됩니다.", EditorStyles.miniLabel);
        DrawDeployment();
    }

    /// <summary>저장한 설정으로 로컬 검사를 통과해야 실제 배포 확인창을 열 수 있다.</summary>
    private void DrawDeployment()
    {
        ShopDeployment operation = ShopDeployment.Shared;
        bool saved = !hasUnsavedChanges && _draft.Matches(_original) && _draft.GetErrors().Count == 0;
        bool ready = operation.CanDeploy(_draft);
        using (new EditorGUI.DisabledScope(!saved || EditorApplication.isPlayingOrWillChangePlaymode ||
            EditorApplication.isCompiling || operation.Busy))
        using (new EditorGUILayout.HorizontalScope())
        {
            if (GUILayout.Button("배포 전 검사", GUILayout.Height(28)))
            {
                _notice = null;
                _ = operation.RunAsync(_draft, _files);
            }
            using (new EditorGUI.DisabledScope(!ready))
            {
                if (GUILayout.Button("서버 배포 / 업데이트…", GUILayout.Height(28)))
                {
                    _notice = null;
                    _ = operation.RunAsync(_draft, _files, message =>
                        EditorUtility.DisplayDialog("테스트 서버 배포 확인", message, "배포 실행", "취소"));
                }
            }
            if (GUILayout.Button("미리보기 명령 복사", GUILayout.Height(28)))
            {
                EditorGUIUtility.systemCopyBuffer = _draft.GetPreviewCommand();
                _notice = "프로젝트 폴더에서 실행하면 배포 계획만 표시됩니다.";
            }
        }
        if (operation.Busy || operation.Failed || ready || !string.IsNullOrEmpty(operation.Url))
        {
            EditorGUILayout.HelpBox(operation.Status, operation.Failed ? MessageType.Error : MessageType.Info);
        }
        if (!operation.Busy && !string.IsNullOrEmpty(operation.Url))
        {
            EditorGUILayout.SelectableLabel(operation.Url, EditorStyles.textField, GUILayout.Height(20));
            if (_draft.Address != operation.Url && GUILayout.Button("이 주소를 Android 서버 주소에 입력"))
            {
                _draft.Address = operation.Url;
                _connection = null;
                GUI.changed = true;
            }
        }
        if (!operation.Busy && (!saved || !ready))
        {
            GUILayout.Label(saved ? "배포 전 검사는 로컬에서만 실행됩니다. 실제 배포 시 비용이 발생할 수 있습니다." :
                "설정 검증 오류를 해결하고 로컬에 저장한 뒤 검사하세요.", EditorStyles.wordWrappedLabel);
        }
    }

    /// <summary>작업 도중 단계와 경과 시간을, 종료 후에는 결과를 갱신한다.</summary>
    private void OnInspectorUpdate()
    {
        string status = ShopDeployment.Shared.Status;
        if (_lastDeploymentStatus != status)
        {
            _lastDeploymentStatus = status;
            Repaint();
        }
    }

    /// <summary>토큰과 계정 정보 없이 서버 응답만 확인하고 리디렉션은 따라가지 않는다.</summary>
    private async void CheckConnection(bool local)
    {
        string address = local ? _local : _draft.Address.TrimEnd('/');
        string label = local ? "로컬" : "기기 주소";
        _connection = label + " 확인 중…";
        using var client = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false }) { Timeout = TimeSpan.FromSeconds(5) };
        _request = client;
        string result;
        try
        {
            using var reply = await client.GetAsync(address + (local ? "/shop/editor" : "/shop/catalog"));
            if (local && reply.IsSuccessStatusCode && (await reply.Content.ReadAsStringAsync()).StartsWith("slash-monster-editor/"))
            {
                result = "모의 상점 서버 응답 확인";
            }
            else if (!local && reply.StatusCode == HttpStatusCode.Unauthorized)
            {
                result = "서버 응답 확인 (401) · 로그인과 결제는 확인하지 않았습니다.";
            }
            else
            {
                result = $"HTTP {(int)reply.StatusCode} · 예상한 상점 응답을 받지 못했습니다.";
            }
        }
        catch (Exception)
        {
            result = local ? "연결되지 않았어요. 로비 재생 중에 다시 확인하세요." : "주소, 서버 상태와 네트워크를 확인하세요.";
        }
        if (_request == client)
        {
            _request = null;
            if (local || address == _draft.Address.TrimEnd('/'))
            {
                _connection = label + "  ·  " + result;
            }
            Repaint();
        }
    }

    /// <summary>저장을 막는 오류와 출시 전 직접 확인할 항목을 분리한다.</summary>
    private void DrawValidation()
    {
        DrawSection("설정 검증", "현재 입력된 값만 검사합니다. Play Console 등록 여부와 실제 결제는 별도로 확인하세요.");
        var errors = _draft.GetErrors();
        if (errors.Count == 0)
        {
            EditorGUILayout.HelpBox("상품 ID, 수량, 교환 가격, 광고 형식과 배포 설정 검사 통과", MessageType.Info);
        }
        foreach (string error in errors)
        {
            EditorGUILayout.HelpBox(error, MessageType.Error);
        }
        GUILayout.Space(12);
        GUILayout.Label("출시 전 확인", EditorStyles.boldLabel);
        if (string.IsNullOrEmpty(_draft.Address))
        {
            EditorGUILayout.HelpBox("기기 서버 주소가 비어 있어 Android 상점이 비활성화됩니다.", MessageType.Warning);
        }
        if (!_draft.Production)
        {
            EditorGUILayout.HelpBox("현재 테스트 광고입니다. 출시 전 앱 ID와 두 단위 ID를 대조하세요.", MessageType.Info);
        }
        GUILayout.Label("•  상품표는 로컬 서버 재시작 후 반영됩니다. 배포된 서버는 별도로 갱신하세요.\n•  광고와 Android 서버 주소는 다음 앱 빌드에 포함됩니다.", EditorStyles.wordWrappedLabel);
    }

    /// <summary>검증 결과와 현재 편집 상태에 맞춰 다시 불러오기와 저장 동작을 제공한다.</summary>
    private void DrawFooter()
    {
        int count = _draft.GetErrors().Count;
        using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
        {
            bool locked = EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || ShopDeployment.Shared.Busy;
            string state = ShopDeployment.Shared.Busy ? ShopDeployment.Shared.Status :
                locked ? "재생 또는 컴파일 종료 후 저장 가능" : hasUnsavedChanges ? "저장하지 않은 변경 사항" : "저장된 설정";
            GUILayout.Label(_notice ?? (count > 0 ? $"입력 오류 {count}건 · 설정 검증 탭을 확인하세요." : state), EditorStyles.wordWrappedLabel);
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("다시 불러오기", GUILayout.Width(122), GUILayout.Height(27)) &&
                    (!hasUnsavedChanges || EditorUtility.DisplayDialog("수익화 관리", "수정 중인 값을 버리고 다시 불러올까요?", "불러오기", "취소")))
                {
                    GUI.FocusControl(null);
                    Reload();
                }
                GUILayout.FlexibleSpace();
                if (GUILayout.Button("설정 검증", GUILayout.Width(106), GUILayout.Height(27)))
                {
                    SelectTab(4);
                }
                using (new EditorGUI.DisabledScope(locked || !hasUnsavedChanges || count != 0))
                {
                    Color old = GUI.backgroundColor;
                    GUI.backgroundColor = new Color(0.34f, 0.84f, 0.82f);
                    if (GUILayout.Button("로컬에 저장", GUILayout.Width(135), GUILayout.Height(27)))
                    {
                        SaveChanges();
                    }
                    GUI.backgroundColor = old;
                }
            }
        }
    }

    /// <summary>창을 닫을 때도 같은 검증과 저장 절차를 적용하며 서버 배포는 수행하지 않는다.</summary>
    public override void SaveChanges()
    {
        try
        {
            _files.Save(_original, _draft);
            _original = _draft.Copy();
            base.SaveChanges();
            _notice = "저장 완료 · 상품표는 서버 재시작, 광고와 기기 주소는 다음 빌드에 반영됩니다.";
        }
        catch (Exception error)
        {
            _notice = "저장 실패 · " + error.Message;
            EditorUtility.DisplayDialog("수익화 관리", _notice, "확인");
        }
    }
}
