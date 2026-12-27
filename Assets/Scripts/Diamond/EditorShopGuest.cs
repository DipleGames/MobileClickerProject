#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>에디터에서만 별도 게스트 사본으로 모의 상점을 연다.</summary>
internal static class EditorShopGuest
{
    private const string _menu = "Tools/Diamond Shop/Editor Guest"; // 재생 전에 선택하는 로컬 상점 모드다.
    private const string _key = "SlashMonster.EditorShopGuestEnabled"; // 체크 해제는 에디터를 닫을 때까지만 유지한다.

    public static bool Enabled => !Application.isBatchMode && SessionState.GetBool(_key, true);

    /// <summary>다음 플레이에 사용할 상점 모드를 바꾼다.</summary>
    [MenuItem(_menu)]
    private static void ToggleGuest()
    {
        SessionState.SetBool(_key, !Enabled);
        Menu.SetChecked(_menu, Enabled);
        Debug.Log(Enabled ? "다이아 상점 테스트용 게스트 사본을 사용합니다." : "기존 게스트 저장을 사용합니다.");
    }

    /// <summary>재생 도중에는 활성 저장 경로를 바꿀 수 없게 한다.</summary>
    [MenuItem(_menu, true)]
    private static bool CanToggleGuest()
    {
        Menu.SetChecked(_menu, Enabled);
        return !EditorApplication.isPlayingOrWillChangePlaymode;
    }

    /// <summary>처음에만 게스트 저장 파일을 복사하고 이후에는 테스트 진행을 그대로 이어간다.</summary>
    internal static string PrepareSaveRoot(string root)
    {
        if (!Enabled)
        {
            return root;
        }

        string sandbox = Path.Combine(root, "EditorDiamondShop");
        string source = new SaveProfileService(root).Open(null).SavePath;
        string target = new SaveProfileService(sandbox).Open(null).SavePath;
        if (File.Exists(source) && !File.Exists(target) && !File.Exists(target + ".bak") && !File.Exists(target + ".tmp"))
        {
            Directory.CreateDirectory(Path.GetDirectoryName(target));
            File.Copy(source, target);
        }
        return sandbox;
    }
}
#endif
