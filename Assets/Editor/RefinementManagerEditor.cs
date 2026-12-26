using UnityEditor;
using UnityEngine;

/// <summary>전투 플레이 중 현재 프로필의 재련석 수량을 조정하는 개발자 도구다.</summary>
[CustomEditor(typeof(RefinementManager))]
[CanEditMultipleObjects]
public sealed class RefinementManagerEditor : Editor
{
    private DeveloperItemFields _fields; // 플레이 중 선택한 프로필의 입력값과 재료 화면 참조를 보관한다.

    /// <summary>수동 및 자동 재련으로 바뀌는 보유량을 플레이 중인 인스펙터에 반영한다.</summary>
    public override bool RequiresConstantRepaint()
    {
        return EditorApplication.isPlaying;
    }

    /// <summary>재련 화면에 연결된 종류별 수량과 일괄 입력을 게임 매니저와 같은 방식으로 제공한다.</summary>
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();
        EditorGUILayout.Space();
        EditorGUILayout.LabelField("개발자 설정", EditorStyles.boldLabel);

        var manager = (RefinementManager)target;
        if (serializedObject.isEditingMultipleObjects || !Application.IsPlaying(manager.gameObject) ||
            manager != RefinementManager.Instance || GameManager.Instance == null || !GameManager.Instance.IsGameInitialized)
        {
            _fields = null;
            EditorGUILayout.HelpBox("플레이 모드에서 전투에 진입한 뒤 재련석 수량을 변경할 수 있습니다.", MessageType.Info);
            return;
        }

        _fields ??= new DeveloperItemFields();
        _fields.Draw(GameManager.Instance, includeEssence: false);
    }
}
