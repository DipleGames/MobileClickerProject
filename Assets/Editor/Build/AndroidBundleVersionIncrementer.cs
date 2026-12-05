using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>
/// Android 빌드 시작 전에 Bundle Version Code를 1 증가시킨다.
/// </summary>
public sealed class AndroidBundleVersionIncrementer : IPreprocessBuildWithReport
{
    /// <summary>
    /// 다른 빌드 전처리 콜백과 실행 순서를 지정한다.
    /// </summary>
    public int callbackOrder => 0;

    /// <summary>
    /// Android 빌드에서 Bundle Version Code를 증가시키고 변경 사항을 저장한다.
    /// </summary>
    public void OnPreprocessBuild(BuildReport report)
    {
        if (report.summary.platform != BuildTarget.Android)
        {
            return;
        }

        int currentVersionCode = PlayerSettings.Android.bundleVersionCode;
        if (currentVersionCode == int.MaxValue)
        {
            throw new BuildFailedException("Android Bundle Version Code가 최대값에 도달했습니다.");
        }

        int nextVersionCode = currentVersionCode + 1;
        PlayerSettings.Android.bundleVersionCode = nextVersionCode;
        AssetDatabase.SaveAssets();
        Debug.Log($"Android Bundle Version Code 자동 증가: {currentVersionCode} → {nextVersionCode}");
    }
}
