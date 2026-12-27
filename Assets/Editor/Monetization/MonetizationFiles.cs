using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

/// <summary>입력창에서 확인한 네 파일만 갱신하고 원래의 JSON 필드와 Unity 에셋 참조를 보존한다.</summary>
internal sealed class MonetizationFiles
{
    internal readonly string Catalog; // 모의 서버 상품표와 배포 입력이다.
    internal readonly string Units; // Android 광고 단위 설정이다.
    internal readonly string Sdk; // Google Mobile Ads의 앱 설정 에셋이다.
    internal readonly string Prefab; // 기기 서버 주소를 소유한 프리팹이다.
    private const string _appField = "adMobAndroidAppId"; // Google 플러그인의 실제 직렬화 이름이다.
    private const string _urlField = "_serverAddress"; // DiamondShopView의 기기 주소 필드다.

    /// <summary>기존 경로를 기본으로 사용하고 검사에서는 네 파일 모두 사본으로 바꿀 수 있다.</summary>
    internal MonetizationFiles(string catalog = "Server/SlashMonster.Api/appsettings.Development.json",
        string units = "Assets/Resources/RewardedAdUnits.json",
        string sdk = "Assets/GoogleMobileAds/Resources/GoogleMobileAdsSettings.asset",
        string prefab = "Assets/GameDatas/UI/Resources/DiamondShop.prefab")
    {
        Catalog = catalog;
        Units = units;
        Sdk = sdk;
        Prefab = prefab;
    }

    /// <summary>프리팹과 SDK 설정에서 필요한 직렬화 필드만 읽는다.</summary>
    internal MonetizationSettings Read()
    {
        var data = new MonetizationSettings
        {
            Server = JObject.Parse(File.ReadAllText(Catalog)),
            Ads = JObject.Parse(File.ReadAllText(Units)),
            AppId = GetField(AssetDatabase.LoadMainAssetAtPath(Sdk), _appField).stringValue,
            Address = GetField(GetView(), _urlField).stringValue
        };
        data.CheckStructure();
        return data;
    }

    /// <summary>Unity 플러그인이나 프리팹 구조가 변경됐으면 저장을 중단한다.</summary>
    private static SerializedProperty GetField(Object target, string name)
    {
        if (target == null)
        {
            throw new InvalidOperationException($"설정 에셋을 찾지 못했습니다. {name}");
        }
        return new SerializedObject(target).FindProperty(name) ??
            throw new InvalidOperationException($"설정 필드를 찾지 못했습니다. {name}");
    }

    /// <summary>씬 인스턴스에 접근하지 않고 원본 프리팹의 상점 뷰를 찾는다.</summary>
    private DiamondShopView GetView()
    {
        return AssetDatabase.LoadAssetAtPath<GameObject>(Prefab)?.GetComponent<DiamondShopView>();
    }

    /// <summary>저장 전 외부 수정과 편집 중인 프리팹을 확인하고 실패 시 이번에 쓴 파일만 복구한다.</summary>
    internal void Save(MonetizationSettings original, MonetizationSettings next)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
        {
            throw new InvalidOperationException("재생 또는 컴파일이 끝난 뒤 저장하세요.");
        }
        next.CheckStructure();
        List<string> errors = next.GetErrors();
        if (errors.Count != 0)
        {
            throw new InvalidOperationException(errors[0]);
        }
        if (!original.Matches(Read()))
        {
            throw new InvalidOperationException("다른 곳에서 설정이 변경됐어요. 다시 불러온 뒤 수정하세요.");
        }
        if (original.Address != next.Address && PrefabStageUtility.GetCurrentPrefabStage()?.assetPath == Prefab)
        {
            throw new InvalidOperationException("상점 프리팹 편집을 마친 뒤 서버 주소를 저장하세요.");
        }

        var backups = new Dictionary<string, byte[]>();
        try
        {
            if (!JToken.DeepEquals(original.Server, next.Server))
            {
                WriteJson(Catalog, next.Server, backups);
            }
            if (!JToken.DeepEquals(original.Ads, next.Ads))
            {
                WriteJson(Units, next.Ads, backups);
            }
            if (original.AppId != next.AppId)
            {
                WriteField(Sdk, AssetDatabase.LoadMainAssetAtPath(Sdk), _appField, next.AppId, backups);
            }
            if (original.Address != next.Address)
            {
                WriteField(Prefab, GetView(), _urlField, next.Address, backups);
            }
            if (!next.Matches(Read()))
            {
                throw new IOException("저장된 값이 입력과 일치하지 않습니다.");
            }
        }
        catch
        {
            foreach (var entry in backups)
            {
                File.WriteAllBytes(entry.Key, entry.Value);
                if (entry.Key.StartsWith("Assets/", StringComparison.Ordinal))
                {
                    AssetDatabase.ImportAsset(entry.Key, ImportAssetOptions.ForceUpdate);
                }
            }
            throw;
        }
    }

    /// <summary>완성된 UTF-8 파일을 같은 폴더에서 교체하고 광고 설정만 Unity에 다시 읽힌다.</summary>
    private static void WriteJson(string path, JObject data, Dictionary<string, byte[]> backups)
    {
        byte[] previous = File.ReadAllBytes(path);
        string temp = path + "." + Guid.NewGuid().ToString("N") + "~";
        try
        {
            File.WriteAllText(temp, data + Environment.NewLine, new UTF8Encoding(false));
            File.Replace(temp, path, null);
            backups.Add(path, previous);
        }
        finally
        {
            File.Delete(temp);
        }
        if (path.StartsWith("Assets/", StringComparison.Ordinal))
        {
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        }
    }

    /// <summary>다른 변경 사항이 없는 에셋만 개별 저장하고 전체 프로젝트 저장은 수행하지 않는다.</summary>
    private static void WriteField(string path, Object target, string fieldName, string value, Dictionary<string, byte[]> backups)
    {
        if (EditorUtility.IsDirty(target) || EditorUtility.IsDirty(AssetDatabase.LoadMainAssetAtPath(path)) ||
            !AssetDatabase.IsOpenForEdit(path) || new FileInfo(path).IsReadOnly)
        {
            throw new IOException($"다른 변경 사항 또는 파일의 쓰기 권한을 확인하세요. {path}");
        }
        backups.Add(path, File.ReadAllBytes(path));
        SerializedProperty property = GetField(target, fieldName);
        property.stringValue = value;
        property.serializedObject.ApplyModifiedPropertiesWithoutUndo();
        if (target is DiamondShopView view)
        {
            PrefabUtility.SavePrefabAsset(view.gameObject, out bool saved);
            if (!saved)
            {
                throw new IOException("상점 프리팹 저장에 실패했습니다.");
            }
        }
        else
        {
            AssetDatabase.SaveAssetIfDirty(target);
        }
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
    }
}
