using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>게임 매니저와 재련 매니저가 공유하는 개발자용 재료 수량 입력란이다.</summary>
internal sealed class DeveloperItemFields
{
    private readonly Dictionary<int, int> _pendingCounts = new(); // 적용 전 입력값을 아이템 ID별로 보관한다.
    private readonly List<ItemConfig> _stones = new(); // 재련 화면에 연결된 종류만 슬롯 순서대로 표시한다.
    private GameManager _game; // 현재 입력값이 속한 전투 프로필이다.
    private SpiritAwakeningView _awakening; // 연속 먹이와 진화 연출 중에는 정수 적용을 막는다.
    private RefinementView _refinement; // 자동 재련 중에는 재련석 적용을 막는다.
    private int _stoneCount = 100; // 전 종류에 같은 수량을 입력하기 위한 임시 값이다.
    private bool _saveFailed; // 저장하지 못한 입력값을 유지하고 재시도를 안내한다.

    /// <summary>선택한 전투의 재료를 표시하고 현재 소모 중인 종류는 적용을 잠근다.</summary>
    internal void Draw(GameManager game, bool includeEssence)
    {
        if (_game != game)
        {
            _game = game;
            _pendingCounts.Clear();
            _saveFailed = false;
        }
        if (_refinement == null)
        {
            _refinement = Object.FindFirstObjectByType<RefinementView>(FindObjectsInactive.Include);
        }
        if (includeEssence && _awakening == null)
        {
            _awakening = Object.FindFirstObjectByType<SpiritAwakeningView>(FindObjectsInactive.Include);
        }

        EditorGUILayout.HelpBox("입력한 값이 현재 프로필의 최종 보유량으로 저장됩니다. 0을 적용하면 해당 재료를 모두 제거합니다.", MessageType.Info);
        bool blocked = false;
        if (includeEssence)
        {
            blocked = DrawEssence();
        }
        blocked |= DrawStones();
        DrawActions(blocked);
    }

    /// <summary>정수 보유량과 3천 개 입력 버튼을 표시하고 먹이 진행 중인 변경이 있는지 반환한다.</summary>
    private bool DrawEssence()
    {
        ItemConfig essence = _game.Awakening.Essence;
        if (essence == null)
        {
            EditorGUILayout.HelpBox("정령 성장 설정의 정수 아이템을 확인하세요.", MessageType.Warning);
            return false;
        }

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("정령 각성", EditorStyles.boldLabel);
        bool busy = _awakening != null && _awakening.IsFeedingOrEvolving;
        if (busy)
        {
            EditorGUILayout.HelpBox("먹이를 중단하고 진화 연출이 끝난 뒤 적용하세요.", MessageType.Info);
        }
        if (GUILayout.Button("3,000 입력"))
        {
            SetPendingCount(essence, 3000);
            GUI.FocusControl(null);
        }
        DrawItem(essence, busy);
        return busy && _pendingCounts.ContainsKey(essence.ItemId);
    }

    /// <summary>재련 화면에서 유효한 종류를 모아 공통 입력란과 종류별 보유량을 표시한다.</summary>
    private bool DrawStones()
    {
        EditorGUILayout.Space();
        EditorGUILayout.LabelField("재련석", EditorStyles.boldLabel);
        _stones.Clear();
        if (_refinement != null && _refinement.StoneSlots != null)
        {
            foreach (RefinementStoneSlot slot in _refinement.StoneSlots)
            {
                if (slot != null && RefinementManager.IsRefinementStone(slot.Item) && !_stones.Contains(slot.Item))
                {
                    _stones.Add(slot.Item);
                }
            }
        }
        if (_stones.Count == 0)
        {
            EditorGUILayout.HelpBox("재련 화면의 재련석 설정을 확인하세요.", MessageType.Warning);
            return false;
        }

        bool running = _refinement.IsAutoRefining;
        if (running)
        {
            EditorGUILayout.HelpBox("자동 재련을 중지한 뒤 적용하세요.", MessageType.Info);
        }
        using (new EditorGUILayout.HorizontalScope())
        {
            _stoneCount = EditorGUILayout.IntField("종류별 공통 수량", _stoneCount);
            using (new EditorGUI.DisabledScope(_stoneCount < 0))
            {
                if (GUILayout.Button("일괄 입력", GUILayout.Width(80f)))
                {
                    foreach (ItemConfig stone in _stones)
                    {
                        SetPendingCount(stone, _stoneCount);
                    }
                    GUI.FocusControl(null);
                }
            }
        }

        bool blocked = false;
        foreach (ItemConfig stone in _stones)
        {
            DrawItem(stone, running);
            blocked |= running && _pendingCounts.ContainsKey(stone.ItemId);
        }
        return blocked;
    }

    /// <summary>한 종류의 보유량과 입력값을 표시하고 개별 적용 시 해당 항목만 저장한다.</summary>
    private void DrawItem(ItemConfig item, bool busy)
    {
        int id = item.ItemId;
        int current = _game.Inventory.GetCount(id);
        EditorGUILayout.LabelField($"{item.DisplayName} 보유량", current.ToString("N0"));
        using (new EditorGUILayout.HorizontalScope())
        {
            EditorGUI.BeginChangeCheck();
            int count = EditorGUILayout.IntField("변경할 수량", _pendingCounts.TryGetValue(id, out int pending) ? pending : current);
            if (EditorGUI.EndChangeCheck() || (count == current && _pendingCounts.ContainsKey(id)))
            {
                SetPendingCount(item, count);
            }
            using (new EditorGUI.DisabledScope(busy || count < 0 || count == current))
            {
                if (GUILayout.Button("적용", GUILayout.Width(80f)))
                {
                    _saveFailed = !EditorItemCounts.TrySave(_game, new Dictionary<int, int> { [id] = count });
                    if (!_saveFailed)
                    {
                        _pendingCounts.Remove(id);
                        GUI.FocusControl(null);
                    }
                }
            }
        }
    }

    /// <summary>실제 수량과 다른 입력값만 보관해 편집하지 않은 재료가 덮어써지지 않게 한다.</summary>
    private void SetPendingCount(ItemConfig item, int count)
    {
        _saveFailed = false;
        if (count == _game.Inventory.GetCount(item.ItemId))
        {
            _pendingCounts.Remove(item.ItemId);
            return;
        }
        _pendingCounts[item.ItemId] = count;
    }

    /// <summary>편집한 수량 전체를 한 번에 저장하거나 입력만 취소한다.</summary>
    private void DrawActions(bool blocked)
    {
        bool invalid = false;
        foreach (int count in _pendingCounts.Values)
        {
            invalid |= count < 0;
        }
        EditorGUILayout.Space();
        using (new EditorGUILayout.HorizontalScope())
        using (new EditorGUI.DisabledScope(_pendingCounts.Count == 0))
        {
            using (new EditorGUI.DisabledScope(blocked || invalid))
            {
                if (GUILayout.Button("변경한 수량 모두 적용"))
                {
                    _saveFailed = !EditorItemCounts.TrySave(_game, _pendingCounts);
                    if (!_saveFailed)
                    {
                        _pendingCounts.Clear();
                        GUI.FocusControl(null);
                    }
                }
            }
            if (GUILayout.Button("입력 취소", GUILayout.Width(80f)))
            {
                _pendingCounts.Clear();
                _saveFailed = false;
                GUI.FocusControl(null);
            }
        }
        if (invalid)
        {
            EditorGUILayout.HelpBox("0 이상의 수량을 입력하세요.", MessageType.Warning);
        }
        else if (_saveFailed)
        {
            EditorGUILayout.HelpBox("수량을 저장하지 못했습니다. 현재 프로필의 저장 상태를 확인하세요.", MessageType.Error);
        }
    }
}
