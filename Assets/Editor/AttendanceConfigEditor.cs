using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>기본 보상표를 유지하면서 대시보드에 넣을 원격 설정 초안을 작성하고 확인한다.</summary>
[CustomEditor(typeof(AttendanceConfig))]
public sealed class AttendanceConfigEditor : Editor
{
    private string _draft; // 에셋에 기록하지 않는 원격 설정 편집본이다.
    private string _feedback; // 복사한 보상 목록 또는 입력 오류다.
    private MessageType _feedbackType; // 복사와 오류 메시지를 구분한다.

    /// <summary>월요일부터 일요일까지의 기본 설정 아래에 원격 키와 로컬 초안 편집기를 제공한다. 직접 게시하지 않는다.</summary>
    public override void OnInspectorGUI()
    {
        serializedObject.Update();
        SerializedProperty rewards = serializedObject.FindProperty("_rewards");
        for (int i = 0; i < rewards.arraySize; i++)
        {
            EditorGUILayout.PropertyField(rewards.GetArrayElementAtIndex(i), new GUIContent(DailyAttendance.GetWeekdayName(i + 1)), true);
        }
        serializedObject.ApplyModifiedProperties();
        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Unity Remote Config", EditorStyles.boldLabel);
        EditorGUILayout.HelpBox("월·화·수·목·금·토·일 순서입니다. 초안은 기본 보상표에 저장되지 않습니다. 복사한 JSON을 Unity 대시보드에 게시하세요.", MessageType.Info);
        EditorGUILayout.SelectableLabel(AttendanceRewardTable.RemoteKey, EditorStyles.textField,
            GUILayout.Height(EditorGUIUtility.singleLineHeight));
        if (GUILayout.Button("기본 보상표로 초안 만들기"))
        {
            _draft = CreateDraft((AttendanceConfig)target);
            _feedback = null;
            GUI.FocusControl(null);
        }

        EditorGUI.BeginChangeCheck();
        _draft = EditorGUILayout.TextArea(_draft ?? string.Empty, GUILayout.MinHeight(150f));
        if (EditorGUI.EndChangeCheck())
        {
            _feedback = null;
        }
        if (GUILayout.Button("보상표 검사 후 JSON 복사"))
        {
            CopyValidatedDraft();
        }
        if (!string.IsNullOrEmpty(_feedback))
        {
            EditorGUILayout.HelpBox(_feedback, _feedbackType);
        }
    }

    /// <summary>현재 보상표를 하루 한 줄의 아이템 ID와 수량 또는 골드로 변환한다.</summary>
    private static string CreateDraft(AttendanceConfig config)
    {
        var days = new string[DailyAttendance.CycleLength];
        for (int i = 0; i < days.Length; i++)
        {
            PlayerReward reward = config.GetReward(i + 1);
            JObject entry = reward.Type == PlayerRewardType.Gold
                ? new JObject { ["gold"] = reward.Amount }
                : new JObject { ["itemId"] = reward.Item != null ? reward.Item.ItemId : 0, ["amount"] = reward.Amount };
            days[i] = entry.ToString(Formatting.None);
        }
        return "{\n  \"days\": [\n    " + string.Join(",\n    ", days) + "\n  ]\n}";
    }

    /// <summary>전체 초안을 검사하고 성공한 경우에만 JSON을 복사하고 각 요일의 보상 이름을 보여준다.</summary>
    private void CopyValidatedDraft()
    {
        var table = new AttendanceRewardTable((AttendanceConfig)target);
        if (!table.TryApplyJson(_draft, out string error))
        {
            _feedback = error;
            _feedbackType = MessageType.Error;
            return;
        }

        GUIUtility.systemCopyBuffer = JObject.Parse(_draft).ToString(Formatting.None);
        var summary = new StringBuilder("JSON 복사 완료");
        for (int day = 1; day <= DailyAttendance.CycleLength; day++)
        {
            PlayerReward reward = table.GetReward(day);
            summary.AppendLine().Append($"{DailyAttendance.GetWeekdayName(day)}  {reward.GetLabel()}");
        }
        _feedback = summary.ToString();
        _feedbackType = MessageType.Info;
    }
}
