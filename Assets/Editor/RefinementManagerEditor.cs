using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>전투 플레이 중 현재 프로필의 재련석 수량을 조정하는 개발자 도구다.</summary>
[CustomEditor(typeof(RefinementManager))]
[CanEditMultipleObjects]
public sealed class RefinementManagerEditor : Editor
{
    private RefinementView _view; // 자동 재련이 실행 중인지 확인할 재련 화면이다.
    private readonly Dictionary<int, int> _pendingCounts = new(); // 적용 전 입력값을 재련석 ID별로 보관한다.

    /// <summary>수동 및 자동 재련으로 바뀌는 보유량을 플레이 중인 인스펙터에 반영한다.</summary>
    public override bool RequiresConstantRepaint()
    {
        return EditorApplication.isPlaying;
    }

    /// <summary>재련 화면에 연결된 종류별 수량을 표시하고 게임 복원 후 자동 재련이 멈춰 있을 때만 변경을 허용한다.</summary>
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();
        EditorGUILayout.Space();
        EditorGUILayout.LabelField("개발자 설정", EditorStyles.boldLabel);

        var manager = (RefinementManager)target;
        if (serializedObject.isEditingMultipleObjects || !Application.IsPlaying(manager.gameObject) ||
            manager != RefinementManager.Instance || GameManager.Instance == null || !GameManager.Instance.IsGameInitialized)
        {
            _pendingCounts.Clear();
            EditorGUILayout.HelpBox("플레이 모드에서 전투에 진입한 뒤 재련석 수량을 변경할 수 있습니다.", MessageType.Info);
            return;
        }

        if (_view == null)
        {
            _view = Object.FindFirstObjectByType<RefinementView>(FindObjectsInactive.Include);
        }

        if (_view == null || _view.StoneSlots == null)
        {
            EditorGUILayout.HelpBox("재련 화면의 재련석 설정을 확인하세요.", MessageType.Warning);
            return;
        }

        bool running = _view.IsAutoRefining;
        EditorGUILayout.HelpBox(running
            ? "자동 재련을 중지한 뒤 적용하세요."
            : "변경한 수량은 현재 프로필에 저장됩니다. 0개로 설정하면 해당 종류의 적용이 해제됩니다.", MessageType.Info);

        foreach (RefinementStoneSlot slot in _view.StoneSlots)
        {
            if (RefinementManager.IsRefinementStone(slot.Item))
            {
                DrawStoneCount(manager, slot.Item, running);
            }
        }
    }

    /// <summary>한 종류의 보유량과 변경할 수량을 표시하고 적용한 항목의 입력값만 비운다.</summary>
    private void DrawStoneCount(RefinementManager manager, ItemConfig stone, bool running)
    {
        int current = manager.GetStoneCount(stone);
        EditorGUILayout.Space();
        EditorGUILayout.LabelField($"{stone.DisplayName} 보유량", current.ToString("N0"));
        EditorGUI.BeginChangeCheck();
        int count = EditorGUILayout.IntField("변경할 수량", _pendingCounts.TryGetValue(stone.ItemId, out int pending) ? pending : current);
        if (EditorGUI.EndChangeCheck())
        {
            count = Mathf.Max(0, count);
            _pendingCounts[stone.ItemId] = count;
        }

        using (new EditorGUI.DisabledScope(running || count == current))
        {
            if (GUILayout.Button($"{stone.DisplayName} 수량 적용"))
            {
                manager.SetStoneCountForEditor(stone, count);
                _pendingCounts.Remove(stone.ItemId);
                GUI.FocusControl(null);
            }
        }
    }
}
