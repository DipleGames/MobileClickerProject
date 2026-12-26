using UnityEditor;
using UnityEngine;

/// <summary>전투 플레이 중 현재 프로필의 정령 정수와 재련석 수량을 변경하는 개발자 설정이다.</summary>
[CustomEditor(typeof(GameManager))]
[CanEditMultipleObjects]
public sealed class GameManagerEditor : Editor
{
    private DeveloperItemFields _fields; // 플레이 중 선택한 프로필의 입력값과 재료 화면 참조를 보관한다.

    /// <summary>채굴, 먹이와 재련으로 변하는 보유량을 플레이 중인 인스펙터에 반영한다.</summary>
    public override bool RequiresConstantRepaint()
    {
        return EditorApplication.isPlaying;
    }

    /// <summary>전투 초기화가 완료되면 기존 각성 설정 아래에 정수와 재련석을 함께 표시한다.</summary>
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();
        EditorGUILayout.Space();
        EditorGUILayout.LabelField("개발자 설정", EditorStyles.boldLabel);

        var manager = (GameManager)target;
        if (serializedObject.isEditingMultipleObjects || !Application.IsPlaying(manager.gameObject) ||
            manager != GameManager.Instance || !manager.IsGameInitialized)
        {
            _fields = null;
            EditorGUILayout.HelpBox("플레이 모드에서 전투에 진입한 뒤 정수와 재련석 수량을 변경할 수 있습니다.", MessageType.Info);
            return;
        }

        _fields ??= new DeveloperItemFields();
        _fields.Draw(manager, includeEssence: true);
    }
}
