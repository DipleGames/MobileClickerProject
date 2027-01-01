using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditorInternal;
using UnityEngine;

/// <summary>도감 순서와 설정 연결을 편집하고 현재 검색 결과의 효과를 합산한다.</summary>
[CustomEditor(typeof(ArtifactCatalog))]
public sealed class ArtifactCatalogEditor : Editor
{
    private static readonly ArtifactConditionType[] Conditions = (ArtifactConditionType[])Enum.GetValues(typeof(ArtifactConditionType)); // 조건 값은 연속적이지 않다.
    private static readonly ArtifactEffectType[] Effects = (ArtifactEffectType[])Enum.GetValues(typeof(ArtifactEffectType)); // 필터에 표시할 효과 순서다.
    private static readonly string[] ConditionLabels = new[] { "모든 조건" }.Concat(Conditions.Select(GetConditionName)).ToArray(); // 검색용 조건 이름이다.
    private static readonly string[] EffectLabels = new[] { "모든 효과" }.Concat(Effects.Select(ArtifactText.GetEffectName)).ToArray(); // 검색용 효과 이름이다.
    private SerializedProperty _entries; // 도감에서 실제로 쓰는 순서다.
    private ReorderableList _list; // 필터가 없을 때만 순서를 바꿀 수 있다.
    private ArtifactConfig[] _configs; // 프로젝트가 변경될 때만 설정을 다시 검색한다.
    private string _query = string.Empty; // 이름 또는 ID 검색어다.
    private int _conditionIndex; // 선택한 조건의 표시 인덱스다.
    private int _effectIndex; // 선택한 효과의 표시 인덱스다.
    private bool _showCreate; // 신규 유물 입력란의 펼침 상태다.
    private string _title = string.Empty; // 게임에 표시할 유물명이다.
    private string _key = string.Empty; // 영문 파일 이름이다.
    private ArtifactConditionType _type = ArtifactConditionType.TapCount; // 새 유물의 최초 획득 조건이다.

    /// <summary>카탈로그를 연결하고 도감 전체의 드래그 편집을 준비한다.</summary>
    private void OnEnable()
    {
        _entries = serializedObject.FindProperty("_artifacts");
        _list = new ReorderableList(serializedObject, _entries, true, true, false, true)
        {
            elementHeight = EditorGUIUtility.singleLineHeight * 2 + 8,
            drawHeaderCallback = rect => EditorGUI.LabelField(rect, "도감 순서  ·  드래그로 변경"),
            drawElementCallback = (rect, index, active, focused) => DrawEntry(rect, index)
        };
        RefreshConfigs();
        EditorApplication.projectChanged += RefreshConfigs;
    }

    /// <summary>닫힌 인스펙터가 프로젝트 변경 알림을 받지 않도록 한다.</summary>
    private void OnDisable()
    {
        EditorApplication.projectChanged -= RefreshConfigs;
    }

    /// <summary>새로 추가하거나 지운 설정을 반영한다.</summary>
    private void RefreshConfigs()
    {
        _configs = ArtifactCatalogAssets.FindConfigs();
        Repaint();
    }

    /// <summary>검색 결과와 효과 합계, 프로젝트 전체의 연결 오류를 구분해서 표시한다.</summary>
    public override void OnInspectorGUI()
    {
        serializedObject.Update();
        using (new EditorGUI.DisabledScope(EditorApplication.isPlayingOrWillChangePlaymode))
        {
            DrawCreateForm();
            _query = EditorGUILayout.TextField("ID 또는 이름", _query);
            using (new EditorGUILayout.HorizontalScope())
            {
                _conditionIndex = EditorGUILayout.Popup(_conditionIndex, ConditionLabels);
                _effectIndex = EditorGUILayout.Popup(_effectIndex, EffectLabels);
                if (GUILayout.Button("초기화", GUILayout.Width(54)))
                {
                    ClearFilters();
                }
            }

            List<int> matches = new();
            HashSet<ArtifactConfig> registered = new();
            HashSet<int> ids = new();
            Dictionary<ArtifactEffectType, double> totals = new();
            List<string> warnings = new();
            for (int i = 0; i < _entries.arraySize; i++)
            {
                ArtifactConfig config = GetEntry(i);
                if (config == null)
                {
                    warnings.Add($"{i + 1}번 설정 누락");
                    continue;
                }
                registered.Add(config);
                bool first = ids.Add(config.artifactId);
                if (!first)
                {
                    warnings.Add($"{i + 1}번 ID {config.artifactId} 중복");
                }
                if (!MatchesFilters(config))
                {
                    continue;
                }
                matches.Add(i);
                if (first && config.effects != null)
                {
                    foreach (ArtifactEffect effect in config.effects)
                    {
                        if (effect != null && (_effectIndex == 0 || effect.effectType == Effects[_effectIndex - 1]))
                        {
                            totals.TryGetValue(effect.effectType, out double sum);
                            totals[effect.effectType] = sum + effect.value;
                        }
                    }
                }
            }

            EditorGUILayout.Space();
            EditorGUILayout.LabelField($"검색 결과 {matches.Count} / {_entries.arraySize}종", EditorStyles.boldLabel);
            EditorGUILayout.LabelField(string.Join("   ·   ", totals.Select(pair => FormatEffect(pair.Key, pair.Value))), EditorStyles.wordWrappedLabel);
            DrawWarnings(registered, warnings);
            if (_query.Length == 0 && _conditionIndex == 0 && _effectIndex == 0)
            {
                _list.DoLayoutList();
            }
            else
            {
                foreach (int index in matches)
                {
                    DrawEntry(EditorGUILayout.GetControlRect(false, _list.elementHeight), index);
                }
            }
        }
        serializedObject.ApplyModifiedProperties();
    }

    /// <summary>이름과 기믹으로 새 설정을 만들고 도감 끝에 등록한다.</summary>
    private void DrawCreateForm()
    {
        var catalog = (ArtifactCatalog)target;
        _showCreate = EditorGUILayout.Foldout(_showCreate, $"신규 유물  ·  다음 ID {ArtifactCatalogAssets.GetNextId(catalog, _configs)}", true);
        if (!_showCreate)
        {
            return;
        }
        _title = EditorGUILayout.TextField("유물 이름", _title);
        _key = EditorGUILayout.TextField("영문명 (예: EchoBell)", _key);
        _type = (ArtifactConditionType)EditorGUILayout.EnumPopup("해금 조건", _type);
        using (new EditorGUI.DisabledScope(!ArtifactCatalogAssets.IsValidKey(_key) || string.IsNullOrWhiteSpace(_title)))
        {
            if (GUILayout.Button("새 설정 만들고 도감에 추가"))
            {
                ArtifactConfig config = ArtifactCatalogAssets.CreateConfig(catalog, _title, _key, _type);
                serializedObject.Update();
                AppendConfig(config);
                RefreshConfigs();
                _title = _key = string.Empty;
                _showCreate = false;
                Selection.activeObject = config;
                GUIUtility.ExitGUI();
            }
        }
    }

    /// <summary>등록 순서를 보존하고 직렬화된 참조만 추가한다.</summary>
    private void AppendConfig(ArtifactConfig config)
    {
        int index = _entries.arraySize;
        _entries.arraySize++;
        _entries.GetArrayElementAtIndex(index).objectReferenceValue = config;
        serializedObject.ApplyModifiedProperties();
        AssetDatabase.SaveAssetIfDirty(target);
        ClearFilters();
    }

    /// <summary>모든 조건의 도감 순서 편집으로 되돌린다.</summary>
    private void ClearFilters()
    {
        _query = string.Empty;
        _conditionIndex = _effectIndex = 0;
    }

    /// <summary>원래 도감 인덱스에서 연결된 설정을 읽는다.</summary>
    private ArtifactConfig GetEntry(int index)
    {
        return _entries.GetArrayElementAtIndex(index).objectReferenceValue as ArtifactConfig;
    }

    /// <summary>이름·고정 ID 검색과 두 필터를 동시에 적용한다.</summary>
    private bool MatchesFilters(ArtifactConfig config)
    {
        string text = $"{config.artifactId} {config.artifactName} {config.name}";
        return text.IndexOf(_query.Trim(), StringComparison.OrdinalIgnoreCase) >= 0 &&
            (_conditionIndex == 0 || config.condition?.conditionType == Conditions[_conditionIndex - 1]) &&
            (_effectIndex == 0 || config.effects?.Exists(e => e != null && e.effectType == Effects[_effectIndex - 1]) == true);
    }

    /// <summary>도감 번호와 설정 선택 버튼, 등급, 연결 필드, 조건 및 효과를 표시한다.</summary>
    private void DrawEntry(Rect rect, int index)
    {
        ArtifactConfig config = GetEntry(index);
        rect.y += 2;
        rect.height = EditorGUIUtility.singleLineHeight;
        float width = rect.width * 0.57f;
        string title = config == null ? "설정 누락" : $"{config.artifactId}  {config.artifactName}";
        if (GUI.Button(new Rect(rect.x, rect.y, width, rect.height), $"{index + 1:00}   {title}", EditorStyles.linkLabel) && config != null)
        {
            Selection.activeObject = config;
        }
        EditorGUI.PropertyField(new Rect(rect.x + width, rect.y, rect.width - width, rect.height),
            _entries.GetArrayElementAtIndex(index), GUIContent.none);
        if (config != null && config.condition != null)
        {
            rect.y += rect.height + 2;
            string values = config.effects == null ? "" : string.Join("  ", config.effects.Where(e => e != null).Select(e => FormatEffect(e.effectType, e.value)));
            EditorGUI.LabelField(rect, $"{config.rarity}  ·  {GetConditionName(config.condition.conditionType)}  ·  {values}", EditorStyles.miniLabel);
        }
    }

    /// <summary>전체 설정의 누락·중복과 등급별 권장 범위, 목표가 높아져도 보상이 늘지 않는 경우를 알리고 미등록 설정을 추가한다.</summary>
    private void DrawWarnings(HashSet<ArtifactConfig> registered, List<string> warnings)
    {
        HashSet<int> found = new();
        foreach (ArtifactConfig config in _configs)
        {
            if (config == null)
            {
                continue;
            }
            int id = config.artifactId;
            if (id < 10001 || !found.Add(id))
            {
                warnings.Add($"{config.name} ID 범위 오류 또는 중복");
            }
            if (config.icon == null || config.effects == null || config.effects.Count == 0 || config.condition == null ||
                (config.condition.conditionType == ArtifactConditionType.SkillCast && config.condition.skill == null))
            {
                warnings.Add($"{config.name} 아이콘·효과·조건 연결 확인");
            }
            if (config.effects != null)
            {
                foreach (ArtifactEffect effect in config.effects)
                {
                    ArtifactConfig earlier = ArtifactRecommendations.FindRewardConflict(_configs, config, effect);
                    if (earlier != null)
                    {
                        warnings.Add($"{earlier.artifactName} → {config.artifactName}  ·  " +
                            $"목표 {earlier.condition.requiredValue:N0} → {config.condition.requiredValue:N0}  ·  " +
                            $"{ArtifactText.GetEffectName(effect.effectType)} 보상이 증가하지 않습니다.");
                    }
                    if (effect != null && !ArtifactRecommendations.IsRecommended(config.rarity, effect, out string range))
                    {
                        warnings.Add($"{config.artifactId} {config.artifactName}  ·  {FormatEffect(effect.effectType, effect.value)}  ·  {config.rarity} 권장 {range}");
                    }
                }
            }
            if (!registered.Contains(config) && GUILayout.Button($"미등록 유물 추가  ·  {config.name}"))
            {
                AppendConfig(config);
                GUIUtility.ExitGUI();
            }
        }
        if (warnings.Count > 0)
        {
            EditorGUILayout.HelpBox(string.Join("\n", warnings), MessageType.Warning);
        }
    }

    /// <summary>세부 해금 조건을 구분해서 표시한다.</summary>
    private static string GetConditionName(ArtifactConditionType type)
    {
        return type switch
        {
            ArtifactConditionType.TapCount => "탭",
            ArtifactConditionType.RageTap => "분노 중 탭",
            ArtifactConditionType.BossKillCount => "보스 처치",
            ArtifactConditionType.AdWatchCount => "보상 광고",
            ArtifactConditionType.HighestStage => "최고 스테이지",
            ArtifactConditionType.SkillUseCount => "스킬 사용",
            ArtifactConditionType.SkillCast => "특정 스킬 시전",
            ArtifactConditionType.AttackHit => "공격 적중",
            ArtifactConditionType.CurseCombination => "저주 조합",
            ArtifactConditionType.MarkTriggered => "낙인 발동",
            ArtifactConditionType.RefinementLevel => "재련",
            ArtifactConditionType.AwakeningGrade => "정령 각성",
            ArtifactConditionType.EssenceReceived => "정수 획득",
            ArtifactConditionType.GoldDropped => "골드 드롭",
            _ => type.ToString()
        };
    }

    /// <summary>카탈로그의 설정 비율과 합계를 게임 화면과 같은 단위로 표시한다.</summary>
    private static string FormatEffect(ArtifactEffectType type, double value)
    {
        string amount = ArtifactText.FormatBonus(type, ArtifactEffect.ToBonus(type, value));
        return $"{ArtifactText.GetEffectName(type)} {amount}";
    }
}
