using System.Text;
using UnityEditor;
using UnityEngine;

/// <summary>공지사항이나 우편함을 선택하면 대시보드용 공지와 우편 초안을 게임과 같은 기준으로 검사할 수 있다.</summary>
[CustomEditor(typeof(MessagePopup), true)]
public sealed class InboxPopupEditor : Editor
{
    private readonly string[] _drafts = // 씬에 저장하지 않는 탭별 예시와 편집 중인 JSON이다.
    {
        "{\n  \"notices\": [\n    {\n      \"title\": \"업데이트 안내\",\n      \"body\": \"새로운 소식을 확인해 주세요.\"\n    }\n  ]\n}",
        "{\n  \"mails\": [\n    {\n      \"id\": 1001,\n      \"title\": \"점검 보상\",\n      \"body\": \"기다려 주셔서 감사합니다.\",\n      \"reward\": {\"itemId\": 2, \"amount\": 10}\n    }\n  ]\n}"
    };

    private int _tab; // 공지와 우편 중 편집하는 목록이다.
    private string _feedback; // 복사할 내용 또는 입력 오류 안내다.
    private MessageType _feedbackType; // 성공과 오류를 구분한다.

    /// <summary>선택한 팝업에 맞는 편집 탭부터 연다.</summary>
    private void OnEnable()
    {
        _tab = target is InboxPopup ? 1 : 0;
    }

    /// <summary>에디터의 초안을 검사한 뒤 클립보드에만 복사하며 운영 설정은 변경하지 않는다.</summary>
    public override void OnInspectorGUI()
    {
        EditorGUILayout.LabelField("Unity Remote Config", EditorStyles.boldLabel);
        int tab = GUILayout.Toolbar(_tab, new[] { "공지사항", "우편함" });
        if (tab != _tab)
        {
            _tab = tab;
            GUI.FocusControl(null);
            _feedback = null;
        }

        bool isMail = _tab == 1;
        string key = isMail ? InboxConfig.MailKey : InboxConfig.NoticesKey;
        EditorGUILayout.SelectableLabel(key, EditorStyles.textField, GUILayout.Height(EditorGUIUtility.singleLineHeight));
        EditorGUILayout.HelpBox("로컬 예시입니다. 대시보드의 현재 목록을 붙여 넣어 수정하세요. 제목은 한 줄 30자, 본문은 1,000자까지입니다." +
            (isMail ? " 새 우편은 이전에 사용하지 않은 양의 정수 ID를 지정하세요." : ""), MessageType.Info);

        EditorGUI.BeginChangeCheck();
        _drafts[_tab] = EditorGUILayout.TextArea(_drafts[_tab], GUILayout.MinHeight(155f));
        if (EditorGUI.EndChangeCheck())
        {
            _feedback = null;
        }
        if (GUILayout.Button("목록 검사 후 JSON 복사"))
        {
            CopyValidatedDraft(isMail, key);
        }
        if (!string.IsNullOrEmpty(_feedback))
        {
            EditorGUILayout.HelpBox(_feedback, _feedbackType);
        }

        EditorGUILayout.Space();
        DrawDefaultInspector();
    }

    /// <summary>제목, 본문, 우편 ID와 보상을 확인해 게시할 목록을 요약한다.</summary>
    private void CopyValidatedDraft(bool isMail, string key)
    {
        string draft = _drafts[_tab];
        if (!InboxConfig.TryReadList(draft, isMail, out InboxMessage[] messages))
        {
            _feedbackType = MessageType.Error;
            _feedback = isMail ? "mails 형식과 제목, 본문, 중복 ID, 보상 종류 및 수량을 확인하세요."
                : "notices 형식과 제목, 본문을 확인하세요.";
            return;
        }

        var summary = new StringBuilder($"{key}  {messages.Length}건 복사 완료");
        foreach (InboxMessage message in messages)
        {
            summary.AppendLine().Append(isMail ? $"{message.Id}  {message.Title}  {message.Reward.GetLabel()}" : message.Title);
        }
        GUIUtility.systemCopyBuffer = draft;
        _feedbackType = MessageType.Info;
        _feedback = summary.ToString();
    }
}
