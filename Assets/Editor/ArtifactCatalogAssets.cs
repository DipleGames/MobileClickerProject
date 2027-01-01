using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

/// <summary>유물의 발급 번호와 설정·아이콘 경로를 에디터에서만 관리한다.</summary>
internal static class ArtifactCatalogAssets
{
    private const string Root = "Assets/GameDatas/Artifact"; // 설정과 아이콘이 공유하는 기능 폴더다.

    /// <summary>도감 등록 여부와 관계없이 프로젝트의 모든 유물 설정을 찾는다.</summary>
    internal static ArtifactConfig[] FindConfigs()
    {
        return AssetDatabase.FindAssets("t:ArtifactConfig", new[] { "Assets" })
            .Select(guid => AssetDatabase.LoadAssetAtPath<ArtifactConfig>(AssetDatabase.GUIDToAssetPath(guid)))
            .Where(config => config != null).ToArray();
    }

    /// <summary>진행 횟수를 세거나 최고값을 확인하는 기준으로 리소스 폴더를 결정한다.</summary>
    internal static string GetFolder(ArtifactConditionType type)
    {
        return type switch
        {
            ArtifactConditionType.TapCount or ArtifactConditionType.RageTap => "Taps",
            ArtifactConditionType.BossKillCount => "BossKills",
            ArtifactConditionType.AdWatchCount => "Ads",
            ArtifactConditionType.HighestStage => "Stages",
            ArtifactConditionType.SkillUseCount or ArtifactConditionType.SkillCast => "Skills",
            ArtifactConditionType.AttackHit => "Hits",
            ArtifactConditionType.CurseCombination or ArtifactConditionType.MarkTriggered => "Curses",
            ArtifactConditionType.RefinementLevel => "Refinement",
            ArtifactConditionType.AwakeningGrade => "Awakening",
            ArtifactConditionType.EssenceReceived => "EssenceMine",
            ArtifactConditionType.GoldDropped => "GoldDrops",
            _ => throw new ArgumentOutOfRangeException(nameof(type))
        };
    }

    /// <summary>삭제한 번호와 도감에 빠진 설정의 번호도 건너뛴다.</summary>
    internal static int GetNextId(ArtifactCatalog catalog, IEnumerable<ArtifactConfig> configs)
    {
        int last = Mathf.Max(10000, catalog.LastIssuedId);
        foreach (ArtifactConfig config in configs)
        {
            if (config != null)
            {
                last = Mathf.Max(last, config.artifactId);
            }
        }
        return checked(last + 1);
    }

    /// <summary>신규 설정의 영문 파일명이 한 경로 안에서만 쓰이도록 제한한다.</summary>
    internal static bool IsValidKey(string key)
    {
        return !string.IsNullOrEmpty(key) && Regex.IsMatch(key, "^[A-Z][A-Za-z0-9]{0,63}$");
    }

    /// <summary>기믹별 폴더가 처음 쓰이면 생성하고 실제 경로를 확인한다.</summary>
    private static string EnsureFolder(string category, string folder)
    {
        string parent = $"{Root}/{category}";
        string path = $"{parent}/{folder}";
        if (!AssetDatabase.IsValidFolder(path) && string.IsNullOrEmpty(AssetDatabase.CreateFolder(parent, folder)))
        {
            throw new IOException($"폴더를 만들 수 없습니다. {path}");
        }
        return path;
    }

    /// <summary>발급 번호를 먼저 보존하고 새 설정을 만든 뒤 일치하는 아이콘이 있으면 연결한다.</summary>
    internal static ArtifactConfig CreateConfig(ArtifactCatalog catalog, string title, string key, ArtifactConditionType type)
    {
        if (!IsValidKey(key) || string.IsNullOrWhiteSpace(title) || !AssetDatabase.IsOpenForEdit(catalog))
        {
            throw new InvalidOperationException("이름과 파일명, 카탈로그 편집 권한을 확인하세요.");
        }

        string folder = GetFolder(type);
        int id = GetNextId(catalog, FindConfigs());
        string stem = $"{id}_{key}";
        string path = $"{EnsureFolder("Configs", folder)}/{stem}.asset";
        string iconPath = $"{EnsureFolder("Sprites", folder)}/Artifact_{stem}.png";
        if (File.Exists(path) || File.Exists(path + ".meta") || !string.IsNullOrEmpty(AssetDatabase.AssetPathToGUID(path)))
        {
            throw new IOException($"기존 파일을 덮어쓸 수 없습니다. {path}");
        }

        // 도감에서 등록을 취소해도 이미 발급된 번호는 되돌리지 않는다.
        using SerializedObject state = new(catalog);
        state.FindProperty("_lastIssuedId").intValue = id;
        state.ApplyModifiedPropertiesWithoutUndo();
        AssetDatabase.SaveAssetIfDirty(catalog);

        ArtifactConfig config = ScriptableObject.CreateInstance<ArtifactConfig>();
        config.artifactId = id;
        config.artifactName = title.Trim();
        config.condition = new ArtifactUnlockCondition { conditionType = type };
        config.effects = new List<ArtifactEffect>();
        config.icon = AssetDatabase.LoadAssetAtPath<Sprite>(iconPath);
        AssetDatabase.CreateAsset(config, path);
        if (!AssetDatabase.Contains(config))
        {
            UnityEngine.Object.DestroyImmediate(config);
            throw new IOException($"유물 설정을 저장할 수 없습니다. {path}");
        }
        return config;
    }
}
