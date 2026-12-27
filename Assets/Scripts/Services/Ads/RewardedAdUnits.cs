using System;
using System.Text.RegularExpressions;
using UnityEngine;

internal enum RewardedPlacement
{
    Blessing,
    OfflineReward
}

/// <summary>Android 보상형 광고 두 개를 한 설정에서 관리하고 개발 중에는 테스트 광고만 선택한다.</summary>
[Serializable]
internal sealed class RewardedAdUnits
{
    public bool useProduction; // 출시용 광고를 명시적으로 켠 경우에만 운영 ID를 사용한다.
    public string androidBlessing; // 전투 축복 전체가 공유하는 Rewarded_Blessing이다.
    public string androidOfflineReward; // 로비의 Rewarded_OfflineReward다.

    /// <summary>Android 출시 빌드에서만 운영 설정을 읽고 설정 오류 시 테스트 ID를 유지한다.</summary>
    internal static string GetAndroidId(RewardedPlacement placement, string testId)
    {
        if (Application.platform != RuntimePlatform.Android || Debug.isDebugBuild)
        {
            return testId;
        }
        TextAsset config = Resources.Load<TextAsset>("RewardedAdUnits");
        try
        {
            RewardedAdUnits units = config == null ? null : JsonUtility.FromJson<RewardedAdUnits>(config.text);
            if (units != null && units.TryGetProductionId(placement, out string id))
            {
                return id;
            }
        }
        catch (ArgumentException)
        {
            Debug.LogWarning("보상형 광고 설정을 읽지 못했습니다.");
        }
        return testId;
    }

    /// <summary>같은 게시자의 서로 다른 두 광고 단위가 갖춰진 경우에만 요청 위치의 ID를 반환한다.</summary>
    internal bool TryGetProductionId(RewardedPlacement placement, out string id)
    {
        id = null;
        const string pattern = @"\Aca-app-pub-[0-9]{16}/[0-9]{10}\z";
        if (!useProduction || androidBlessing == androidOfflineReward ||
            !Regex.IsMatch(androidBlessing ?? "", pattern) || !Regex.IsMatch(androidOfflineReward ?? "", pattern) ||
            androidBlessing.Split('/')[0] != androidOfflineReward.Split('/')[0])
        {
            return false;
        }
        id = placement switch
        {
            RewardedPlacement.Blessing => androidBlessing,
            RewardedPlacement.OfflineReward => androidOfflineReward,
            _ => null
        };
        return id != null;
    }
}
